using System;
using System.Collections.Generic;
using System.Linq;

namespace HollowGuide
{
    // Which step comes next.
    public partial class Guide
    {
        // Leftovers must not drag the player away from the story. These are the seconds of extra walking a leftover may
        // cost; everything else is swept up before the endings.
        const float Detour = 12f;
        const float DetourPerStep = 0.4f; // for each step done since it was due
        const float DetourMaxExtra = 10f;
        const float BenchDetour = 8f;
        const float MapDetour = 90f; // for steps that open up the map
        const float GearDetour = 180f;
        const float NailDetour = 600f;

        /// <summary>In a shop, or this close to one, also buy what is planned for later.</summary>
        const float NearShop = 25f;

        /// <summary>From this many grubs on, the last ones are worth as much as gear.</summary>
        const int NearlyAllGrubs = 43;

        static readonly HashSet<string> Shops = new HashSet<string>
        {
            "Room_shop", // Sly
            "Room_mapper", // Iselda
            "Room_Charm_Shop", // Salubra
            "Fungus2_26", // Leg Eater
            "Grimm_Divine",
        };

        /// <summary>Everything one decision is based on.</summary>
        class Situation
        {
            public ISave Save;
            public Place Place;
            public Reach Reach;

            /// <summary>Barriers that can be opened on the way count as open.</summary>
            public bool Lenient;

            /// <summary>
            /// For each step: whether it is finished, and whether it can be done as far as its conditions go.
            /// </summary>
            public bool[] Done;
            public bool[] Open;
            public HashSet<string> Skipped;

            /// <summary>Steps the player skipped a second time, after the guide brought them back.</summary>
            public HashSet<string> SkippedAgain;

            /// <summary>The number of the step the story has got to.</summary>
            public int Frontier;

            public string Scene
            {
                get { return Place.Scene; }
            }

            public bool CanAfford(Step step)
            {
                return step.Price <= Save.Geo();
            }
        }

        /// <summary>
        /// What to do now. The step in hand comes first, then the list. Three rules keep that from causing needless
        /// walking: anything collectable in the room comes before leaving it; old unfinished business (a purchase the
        /// player could not afford, a pickup they missed) waits until the way passes near it; and a fight that shuts
        /// the way is named.
        /// </summary>
        /// <param name="save">The player's progress.</param>
        /// <param name="place">Where the player is.</param>
        /// <param name="skipped">Steps the player does not want for now.</param>
        /// <param name="marked">Steps the player marked as done.</param>
        /// <param name="current">The step shown until now, or null.</param>
        /// <param name="skippedAgain">Steps they skipped a second time, after the guide brought them back.</param>
        public Leg Next(
            ISave save,
            Place place,
            HashSet<string> skipped,
            HashSet<string> marked,
            string current,
            HashSet<string> skippedAgain = null
        )
        {
            _searches.Clear();
            foreach (var step in Steps)
                if (step.Alternative != null && IsMet(step.AlternativeIf, save) != step.UsesAlternative)
                    step.SwapAlternative();

            var now = new Situation
            {
                Save = save,
                Place = place,
                Skipped = skipped,
                SkippedAgain = skippedAgain,
                Done = Steps.Select(x => IsDone(x, save, marked)).ToArray(),
            };
            now.Open = Steps.Select((x, i) => !now.Done[i] && !skipped.Contains(x.Id) && IsMet(x.When, save)).ToArray();
            now.Frontier = FindFrontier(now.Done);

            // First only with what is open already, then with barriers the player can open on the way.
            foreach (bool lenient in new[] { false, true })
            {
                now.Lenient = lenient;
                now.Reach = Search(save, place, lenient);
                var leg = CarryFlower(now) ?? PayDivine(now) ?? Continue(now, current) ?? ChooseFromList(now);
                if (leg == null)
                    continue;
                bool leavesRoom = leg.ExitNode != null;
                var here = leavesRoom && !save.CarriesFlower() ? CollectHere(now, leg) : null;
                return here ?? LifebloodFirst(now, leg) ?? leg;
            }
            return null;
        }

        /// <summary>
        /// How far the main steps have got. Two later ones have to be done, so one lucky early find does not move it.
        /// </summary>
        int FindFrontier(bool[] done)
        {
            int seen = 0;
            for (int i = Steps.Count - 1; i >= 0; i--)
                if (Steps[i].Milestone && !Steps[i].Side && done[i] && ++seen == 2)
                    return i;
            return -1;
        }

        // ---------- what comes before the list ----------
        /// <summary>With the Delicate Flower in hand, take it where it has to go.</summary>
        Leg CarryFlower(Situation now)
        {
            if (!now.Save.CarriesFlower())
                return null;
            return OpenSteps(now)
                .Where(x => x.UsesAlternative && (string)x.AlternativeIf[0] == "flower")
                .Select(x => Route(x, now.Reach, now.Scene, now.Save))
                .FirstOrDefault(x => x != null);
        }

        /// <summary>
        /// Divine keeps the charm until she is paid, so that comes first when the geo is there or not too far away.
        /// </summary>
        Leg PayDivine(Situation now)
        {
            return OpenSteps(now)
                .Where(x => x.Held != null && IsMet(x.Held, now.Save))
                .Select(x => Pay(now, Route(x, now.Reach, now.Scene, now.Save), HeldEarnLimit))
                .FirstOrDefault(x => x != null);
        }

        /// <summary>Stay with the step shown until now, so the guide does not change its mind along the way.</summary>
        Leg Continue(Situation now, string current)
        {
            var step = OpenSteps(now).FirstOrDefault(x => x.Id == current);
            if (step == null)
                return null;
            return Pay(now, Route(step, now.Reach, now.Scene, now.Save), EarnLimit(step, false) * 1.5f);
        }

        IEnumerable<Step> OpenSteps(Situation now)
        {
            return Steps.Where((_, i) => now.Open[i]);
        }

        /// <summary>Something to collect in this very room before leaving it for another step.</summary>
        Leg CollectHere(Situation now, Leg leaving)
        {
            // An item further on that needs its own boss or arena first keeps its place in the order.
            int fightsUpTo = Math.Max(now.Frontier, Steps.IndexOf(leaving.Step)) + 3;
            for (int i = 0; i < Steps.Count; i++)
            {
                var step = Steps[i];
                if (!now.Open[i] || step.Milestone || step.Scene != now.Scene || !now.CanAfford(step))
                    continue;
                if (step.Id.StartsWith("Boss_") && i > fightsUpTo)
                    continue;
                var leg = Route(step, now.Reach, now.Scene, now.Save);
                if (leg != null && leg.ExitNode == null && (leg.Fight == null || i <= fightsUpTo))
                    return leg;
            }
            return null;
        }

        // ---------- the list ----------
        class Leftover
        {
            public int Index;
            public Leg Leg;
        }

        Leg ChooseFromList(Situation now)
        {
            var leftovers = new List<Leftover>();
            Leg next = null,
                trap = null;
            int lastStoryDone = LastStoryStepDone(now.Done);
            for (int i = 0; i < Steps.Count; i++)
            {
                if (!now.Open[i])
                    continue;
                var step = Steps[i];
                bool leftover = IsLeftover(step, i, now.Frontier, lastStoryDone);
                var leg = Route(step, now.Reach, now.Scene, now.Save);
                if (leg != null && !now.CanAfford(step))
                {
                    leg = Pay(now, leg, EarnLimit(step, leftover));
                    if (leg == null)
                        continue; // not affordable yet: come back later
                }
                if (leg == null)
                {
                    if (!step.Milestone || step.Side || leftover)
                        continue;
                    if (!now.Lenient)
                        break; // try openable barriers before jumping ahead of a main step
                    // The main line is blocked. If a skipped step is the reason, bring that back instead of leaping
                    // ahead.
                    next = BringBackSkipped(now, i, now.SkippedAgain);
                    if (next != null)
                        break;
                    continue;
                }
                if (IsTrap(now, leg))
                {
                    trap = trap ?? leg;
                    continue;
                }
                if (!leftover)
                {
                    next = leg;
                    break;
                }
                if (leg.Rooms == 0)
                    return leg;
                leftovers.Add(new Leftover { Index = i, Leg = leg });
            }

            if (next != null)
            {
                var purchase = BuyNearby(now, next);
                if (purchase != null)
                    return purchase;
            }
            if (next == null && now.Lenient)
                next = BringBackSkipped(now, Steps.Count, null);
            if (leftovers.Count == 0)
                return next ?? (now.Lenient ? trap : null);

            var nearest = leftovers.OrderBy(x => x.Leg.Cost).First().Leg;
            if (next == null)
                return now.Lenient ? nearest : null;
            bool sweepUp = _firstEnding >= 0 && Steps.IndexOf(next.Step) >= _firstEnding;
            return sweepUp ? nearest : BestDetour(now, next, leftovers) ?? next;
        }

        int LastStoryStepDone(bool[] done)
        {
            for (int i = Steps.Count - 1; i >= 0; i--)
                if (Steps[i].Milestone && !Steps[i].Side && !Steps[i].Gear && done[i])
                    return i;
            return -1;
        }

        /// <summary>
        /// Something the route has gone past already. Story beats never become leftovers: they are always what comes
        /// next.
        /// </summary>
        static bool IsLeftover(Step step, int index, int frontier, int lastStoryDone)
        {
            if (step.IsStoryBeat)
                return false;
            // An upgrade that waits for geo is due as soon as the story moves past it by one step.
            int passed = step.Gear && step.HasConditions ? lastStoryDone : frontier;
            return step.UsesAlternative || index < passed;
        }

        /// <summary>
        /// In a shop or next door to one: buy what is planned for later too, unless that would take the geo that open
        /// upgrades need.
        /// </summary>
        Leg BuyNearby(Situation now, Leg next)
        {
            int upgradeCosts = OpenSteps(now).Where(x => x.Gear).Sum(x => x.Price);
            for (int i = Steps.IndexOf(next.Step) + 1; i < Steps.Count; i++)
            {
                var step = Steps[i];
                if (!now.Open[i] || step.IsNailUpgrade || step.Price <= 0 || !Shops.Contains(step.Scene))
                    continue;
                int stillNeeded = upgradeCosts - (step.Gear ? step.Price : 0);
                if (!now.CanAfford(step) || now.Save.GeoWithRelics() - step.Price < stillNeeded)
                    continue;
                var leg = Route(step, now.Reach, now.Scene, now.Save);
                if (leg != null && leg.Cost <= NearShop && leg.Cost < next.Cost)
                    return leg;
            }
            return null;
        }

        /// <summary>The leftover that adds the least walking on the way to the next step, if any is worth it.</summary>
        Leg BestDetour(Situation now, Leg next, List<Leftover> leftovers)
        {
            var end = Place.EndOf(next);
            var fromNext = Search(now.Save, end, now.Lenient);
            Leg best = null;
            float leastExtra = Unreachable;
            foreach (var leftover in leftovers)
            {
                // Ways are about as long in both directions, so this stands for going from the leftover to the next
                // step.
                var onward = Route(leftover.Leg.Step, fromNext, end.Scene);
                if (onward == null)
                    continue;
                float extra = leftover.Leg.FullCost + onward.Cost - next.FullCost;
                if (extra > DetourLimit(now, leftover) || extra >= leastExtra)
                    continue;
                if (extra > MapDetour && leftover.Leg.Step.IsNailUpgrade && OreForTwoUpgradesIsNear(now, next))
                    continue;
                leastExtra = extra;
                best = leftover.Leg;
            }
            return best;
        }

        float DetourLimit(Situation now, Leftover leftover)
        {
            var step = leftover.Leg.Step;
            if (step.IsBench)
                return BenchDetour;
            if (step.IsNailUpgrade)
                return NailDetour;
            bool lastGrubs = step.Id.StartsWith("Grub-") && now.Save.Value("grubsCollected") >= NearlyAllGrubs;
            if (step.Gear || lastGrubs)
                return GearDetour;
            if (step.OpensMap)
                return MapDetour;
            int doneSince = now.Done.Skip(leftover.Index + 1).Count(x => x);
            return Detour + Math.Min(DetourMaxExtra, DetourPerStep * doneSince);
        }

        /// <summary>Pale Ore that is just ahead comes first when it makes one trip do for two nail upgrades.</summary>
        bool OreForTwoUpgradesIsNear(Situation now, Leg next)
        {
            int[] nailPrices = { 250, 800, 2000, 4000 };
            int upgrades = now.Save.Value("nailSmithUpgrades"),
                ore = now.Save.Value("ore");
            if (upgrades < 1 || upgrades > 2)
                return false;
            int oreForTwo = 2 * upgrades + 1; // the second upgrade takes 1 Pale Ore, the third 2, the fourth 3
            int first = Steps.IndexOf(next.Step);
            int oreAhead = Steps
                .Where((_, i) => i >= first && now.Open[i])
                .Take(3)
                .Count(x => x.Text.Contains("Pale Ore"));
            return ore < oreForTwo
                && ore + oreAhead >= oreForTwo
                && now.Save.GeoWithRelics() >= nailPrices[upgrades] + nailPrices[upgrades + 1];
        }

        /// <summary>
        /// The first skipped step before number <paramref name="upTo"/> that later ones depend on. Skipping it a second
        /// time is respected for as long as there is anything else to do.
        /// </summary>
        Leg BringBackSkipped(Situation now, int upTo, HashSet<string> skippedAgain)
        {
            for (int i = 0; i < upTo; i++)
            {
                var step = Steps[i];
                if (!step.Unlock || now.Done[i] || !now.Skipped.Contains(step.Id) || !IsMet(step.When, now.Save))
                    continue;
                if (IsOptional(step, now.Save))
                    continue;
                if (skippedAgain != null && skippedAgain.Contains(step.Id))
                    continue;
                var leg = Pay(now, Route(step, now.Reach, now.Scene, now.Save), 0);
                if (leg == null)
                    continue;
                leg.Needed = true;
                return leg;
            }
            return null;
        }

        // ---------- traps ----------
        // Kept until the reachable area changes, because each answer takes a search.
        readonly Dictionary<string, bool> _isTrap = new Dictionary<string, bool>();
        int _isTrapReach;

        /// <summary>
        /// Whether the player would be stuck there afterwards: a drop they can only leave with an ability they do not
        /// have yet.
        /// </summary>
        bool IsTrap(Situation now, Leg leg)
        {
            const int SomewhereOpen = 400; // reachable nodes
            const int Stuck = 100;
            if (leg.Step.Milestone || leg.Rooms == 0)
                return false;
            int reachable = now.Reach.Count();
            if (reachable < SomewhereOpen)
                return false; // already somewhere closed in, or at the very start
            if (_isTrapReach != reachable)
            {
                _isTrap.Clear();
                _isTrapReach = reachable;
            }
            bool known;
            if (_isTrap.TryGetValue(leg.Step.Id, out known))
                return known;
            var open = new HashSet<string>(now.Reach.Open);
            if (leg.Path.Any(x => x.StartsWith("Crossroads_49")))
                open.Add("RMC-Activated_Left_Elevator"); // riding the lift switches it on
            int afterwards = Search(now.Save, Place.EndOf(leg), now.Lenient, open).Count();
            return _isTrap[leg.Step.Id] = afterwards < Stuck;
        }

        // ---------- further ahead ----------
        /// <summary>
        /// The stops after the current one, in the order of the list, each with the path from the stop before it. The
        /// path is empty when the way there still needs something collected earlier in the list.
        /// </summary>
        public List<Leg> Upcoming(ISave save, Leg current, HashSet<string> skipped, HashSet<string> marked, int count)
        {
            var stops = new List<Leg>();
            if (current == null)
                return stops;
            int first = Steps.IndexOf(current.Step);
            string node = current.LastNode;
            float[] position = current.Destination.Position;
            for (int k = 1; k < Steps.Count && stops.Count < count; k++)
            {
                bool wrapped = first + k >= Steps.Count;
                var step = Steps[(first + k) % Steps.Count];
                if (skipped.Contains(step.Id) || IsDone(step, save, marked))
                    continue;
                if (step.Side && (wrapped || !IsMet(step.When, save) || step.Price > save.GeoWithRelics()))
                    continue;
                var place = Place.AtNode(node, position);
                var leg = Route(step, Search(save, place, true), place.Scene);
                stops.Add(leg ?? new Leg { Step = step });
                if (leg != null)
                    node = leg.LastNode;
                else if (step.Approaches.Count > 0 && step.Approaches[0].Nodes.Length > 0)
                    node = Nodes[step.Approaches[0].Nodes[0]];
                position = step.Position;
            }
            return stops;
        }
    }
}
