using System;
using System.Collections.Generic;
using System.Linq;

namespace HollowGuide
{
    // Where the geo for a purchase comes from. Only when the player cannot pay does the guide send them to sell relics,
    // or to a room where geo is quick to earn.
    public partial class Guide
    {
        // Seconds of extra walking and fighting a purchase is worth when even the relics do not cover it. With 0 it
        // waits until the geo has come in by itself.
        const float NailEarnLimit = 420f;
        const float MainEarnLimit = 240f;
        const float SmallEarnLimit = 120f;

        /// <summary>For getting back what Divine keeps.</summary>
        const float HeldEarnLimit = 1800f;

        /// <summary>
        /// Divine's prices are the highest in the game. They come last, when nothing else brings geo any more.
        /// </summary>
        const float NoEarnLimit = 1e6f;

        /// <summary>A room whose enemies are worth a visit when geo is short.</summary>
        class Farm
        {
            const float SecondsToRestAndReturn = 60f;
            const float SecondsToLeaveAndReturn = 8f;

            public Step Step;

            /// <summary>What a full round brings, with every enemy there.</summary>
            public int Geo;

            /// <summary>The part of it that is back as soon as the player leaves the room and returns.</summary>
            public int GeoOnReturn;
            public float Seconds;

            /// <summary>What to do, for the spots players recommend. Null for the others.</summary>
            public string Advice;

            /// <summary>Seconds to earn this much.</summary>
            public float SecondsFor(int need)
            {
                if (need <= Geo)
                    return Seconds;
                return Seconds + Math.Min(SecondsResting(need - Geo), SecondsReturning(need - Geo));
            }

            public int RoundsFor(int need)
            {
                if (need <= Geo)
                    return 1;
                int rest = need - Geo;
                bool returning = SecondsReturning(rest) <= SecondsResting(rest);
                return 1 + (int)Rounds(rest, returning ? GeoOnReturn : Geo);
            }

            /// <summary>Resting at a bench between rounds, which brings everything back.</summary>
            float SecondsResting(int need)
            {
                return Rounds(need, Geo) * (Seconds + SecondsToRestAndReturn);
            }

            /// <summary>Only leaving the room between rounds.</summary>
            float SecondsReturning(int need)
            {
                if (GeoOnReturn == 0)
                    return float.MaxValue;
                return Rounds(need, GeoOnReturn) * (Seconds * GeoOnReturn / Geo + SecondsToLeaveAndReturn);
            }

            static float Rounds(int need, int geoPerRound)
            {
                return (float)Math.Ceiling(need / (double)geoPerRound);
            }
        }

        static float EarnLimit(Step step, bool leftover)
        {
            if (step.Held != null)
                return NoEarnLimit;
            if (step.IsNailUpgrade)
                return NailEarnLimit;
            if (leftover || step.Side)
                return 0;
            return step.Milestone ? MainEarnLimit : SmallEarnLimit;
        }

        /// <summary>
        /// The same step, but by way of the geo it costs: Lemm when the relics in the bag cover it, else a room with
        /// well-paying enemies when that takes no longer than <paramref name="earnLimit"/> seconds. Returns the leg
        /// unchanged with enough geo, and null when the purchase has to wait.
        /// </summary>
        Leg Pay(Situation now, Leg leg, float earnLimit)
        {
            if (leg == null || now.CanAfford(leg.Step))
                return leg;
            if (now.Save.CarriesFlower())
                return null;
            bool hasRelics = now.Save.GeoWithRelics() > now.Save.Geo();
            var toLemm = hasRelics ? Route(_lemm, now.Reach, now.Scene, now.Save) : null;
            if (toLemm != null && now.Save.GeoWithRelics() >= leg.Step.Price)
                return SellFirst(now, leg, toLemm);
            return earnLimit > 0 ? EarnFirst(now, leg, earnLimit, toLemm != null) : null;
        }

        Leg SellFirst(Situation now, Leg leg, Leg toLemm)
        {
            var onward = Route(leg.Step, SearchFromEnd(now.Save, toLemm), SceneOf(toLemm.LastNode));
            if (onward == null)
                return null;
            int geo = now.Save.Geo();
            toLemm.CostWithStop = toLemm.Cost + onward.Cost;
            toLemm.StopText =
                $"First sell your relics to Lemm: this costs {leg.Step.Price} geo and you have {geo}. "
                + $"The relics bring {now.Save.GeoWithRelics() - geo}.";
            return toLemm.AsStopFor(leg, StopKind.SellRelics);
        }

        Leg EarnFirst(Situation now, Leg leg, float earnLimit, bool canSell)
        {
            int need = leg.Step.Price - (canSell ? now.Save.GeoWithRelics() : now.Save.Geo());
            var fromGoal = SearchFromEnd(now.Save, leg);
            Leg best = null;
            Farm bestFarm = null;
            float bestRank = 0;
            foreach (var farm in _farms)
            {
                float work = farm.SecondsFor(need);
                if (work > earnLimit)
                    continue;
                var toFarm = Route(farm.Step, now.Reach, now.Scene, now.Save);
                if (toFarm == null || toFarm.Foes.Count > leg.Foes.Count)
                    continue;
                var onward = Route(farm.Step, fromGoal, SceneOf(leg.LastNode));
                if (onward == null)
                    continue;
                float total = toFarm.Cost + work + onward.Cost;
                if (total - leg.Cost > earnLimit)
                    continue;
                // A recommended spot has to be a good deal further away to lose.
                float rank = total + (farm.Advice != null ? 0 : 45f + work / 2);
                if (best != null && rank >= bestRank)
                    continue;
                best = toFarm;
                best.CostWithStop = total;
                bestFarm = farm;
                bestRank = rank;
            }
            if (best == null)
                return null;
            best.StopText = EarnText(now.Save, bestFarm, leg.Step.Price, need, canSell);
            return best.AsStopFor(leg, StopKind.EarnGeo);
        }

        string EarnText(ISave save, Farm farm, int price, int need, bool canSell)
        {
            int geo = save.Geo();
            string text = $"First earn {need} more geo: this costs {price} and you have {geo}";
            if (canSell)
                text += $", plus relics worth {save.GeoWithRelics() - geo}";
            text += ". ";

            string perRound = $" about {farm.Geo} geo a round";
            perRound += need > farm.Geo ? $", so that takes about {farm.RoundsFor(need)} rounds." : ".";
            if (farm.Advice != null)
                text += farm.Advice + ". That is" + perRound;
            else
                text += $"The enemies in this part of {AreaOf(farm.Step.Scene)} drop{perRound}" + ComeBackText(farm);

            if (Charms.Usable(save, Charms.FragileGreed) && !Charms.Worn(save, Charms.FragileGreed))
                text += $" {Charms.Name(save, Charms.FragileGreed)} makes them drop more.";
            if (need >= 1500 && save.Has("colosseumSilverCompleted"))
                text += " The Trial of the Conqueror pays well too: 2000 geo for 450, as often as you like.";
            return text;
        }

        static string ComeBackText(Farm farm)
        {
            float part = (float)farm.GeoOnReturn / farm.Geo;
            if (part >= 0.7f)
                return " Leave the room and come back, and most of them are back.";
            if (part >= 0.25f)
                return " Some are back when you leave the room and return, all of them after resting at a bench.";
            return " They are back after you rest at a bench.";
        }

        // Searches from places other than the player's, kept for the length of one decision.
        readonly Dictionary<string, Reach> _searches = new Dictionary<string, Reach>();

        Reach SearchFromEnd(ISave save, Leg leg)
        {
            Reach reach;
            if (!_searches.TryGetValue(leg.LastNode, out reach))
                reach = _searches[leg.LastNode] = Search(save, Place.EndOf(leg), true);
            return reach;
        }

        /// <summary>The nail upgrade that only waits for geo, or null.</summary>
        public Step SavingFor(ISave save, HashSet<string> skipped, HashSet<string> marked)
        {
            return Steps.FirstOrDefault(x =>
                x.IsNailUpgrade
                && x.Price > save.GeoWithRelics()
                && !skipped.Contains(x.Id)
                && !IsDone(x, save, marked)
                && IsMet(x.When, save)
            );
        }
    }
}
