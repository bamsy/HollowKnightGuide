using System;
using System.Collections.Generic;
using System.Linq;

namespace HollowGuide
{
    // Stops on the way to a step: the bench before a boss, and the bench to change charms at for the blue door.
    public partial class Guide
    {
        /// <summary>The most extra walking a bench before a boss may cost.</summary>
        const float RestDetour = 45f;

        /// <summary>How much better another bench has to be than the one the player comes back at.</summary>
        const float RestGain = 10f;

        class BenchNearFight
        {
            public Step Bench;
            public float ToFight;
        }

        // The benches nearest to each fight. Kept, because the search is slow and the answer rarely changes.
        readonly Dictionary<string, List<BenchNearFight>> _benchesNearFight =
            new Dictionary<string, List<BenchNearFight>>();

        /// <summary>Whether the reason for a stop is gone, so the step itself can go on.</summary>
        public static bool StopIsOver(Leg leg, ISave save)
        {
            switch (leg.Stop)
            {
                case StopKind.Bench:
                    return save.RestedAt(leg.StopAt.Scene);
                case StopKind.Lifeblood:
                    return Lifeblood.DoorOpens(save);
                case StopKind.SellRelics:
                    return save.Geo() >= leg.Step.Price;
                case StopKind.EarnGeo:
                    return save.GeoWithRelics() >= leg.Step.Price;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Before a fight: the same step, but by way of the bench closest to it. Null when the player would already
        /// come back at the closest one, when it is out of the way or leads through an area the fight itself does not,
        /// or when they are in the room of the fight.
        /// </summary>
        public Leg RestFirst(ISave save, Leg leg, Place place)
        {
            if (
                leg == null
                || !leg.Step.Boss
                || leg.Stop != StopKind.None
                || leg.ExitNode == null
                || save.CarriesFlower()
            )
                return null;
            var reach = Search(save, place, true, null, true);
            var benches = BenchesNear(save, leg, place, reach);

            // The detour counts once, the walk from the bench twice: most fights take more than one try.
            var current = benches.LastOrDefault(x => save.RestedAt(x.Bench.Scene));
            float bestScore = current == null ? Unreachable : 2 * current.ToFight - RestGain;
            var areasOnTheWay = new HashSet<string>(leg.Path.Select(x => AreaOf(SceneOf(x)))) { AreaOf(place.Scene) };
            Leg best = null;
            foreach (var near in benches)
            {
                string benchScene = near.Bench.Scene;
                var toBench = Route(near.Bench, reach, place.Scene, save);
                if (toBench == null || !toBench.Foes.IsSubsetOf(leg.Foes) || save.RestedAt(benchScene))
                    continue;
                bool throughOtherArea = toBench
                    .Path.Select(x => AreaOf(SceneOf(x)))
                    .Any(x => x != null && x != AreaOf(benchScene) && !areasOnTheWay.Contains(x));
                if (throughOtherArea)
                    continue;
                float extra = Math.Max(0, toBench.Cost + near.ToFight - leg.Cost);
                float score = extra + 2 * near.ToFight;
                if (extra > RestDetour || score >= bestScore)
                    continue;
                best = toBench;
                bestScore = score;
            }
            if (best == null)
                return null;
            best.StopText = $"First: {Words.LowerFirst(best.Step.Text)}. It is the closest one to this fight.";
            return best.AsStopFor(leg, StopKind.Bench);
        }

        List<BenchNearFight> BenchesNear(ISave save, Leg leg, Place place, Reach reach)
        {
            string key = leg.Step.Id + reach.Count();
            List<BenchNearFight> near;
            if (_benchesNearFight.TryGetValue(key, out near))
                return near;
            if (_benchesNearFight.Count > 60)
                _benchesNearFight.Clear();

            var fight = Place.EndOf(leg);
            var fromFight = Search(save, fight, true, null, true);
            var candidates = Steps
                .Where(x => x.IsBench)
                .Select(x => Route(x, fromFight, fight.Scene, save))
                .Where(x => x != null && MeetsNoOtherFoes(Route(x.Step, reach, place.Scene, save), leg))
                .OrderBy(x => x.Cost)
                .Take(4);
            near = new List<BenchNearFight>();
            foreach (var bench in candidates)
            {
                var atBench = Place.EndOf(bench);
                var toFight = Route(leg.Step, Search(save, atBench, true, null, true), atBench.Scene);
                if (toFight != null)
                    near.Add(new BenchNearFight { Bench = bench.Step, ToFight = toFight.Cost });
            }
            return _benchesNearFight[key] = near;
        }

        static bool MeetsNoOtherFoes(Leg toBench, Leg toFight)
        {
            return toBench != null && toBench.Foes.IsSubsetOf(toFight.Foes);
        }

        /// <summary>Upgrades listed before this fight that are still open and can be reached now.</summary>
        public List<Step> UpgradesBefore(
            ISave save,
            Step boss,
            Place place,
            HashSet<string> skipped,
            HashSet<string> marked
        )
        {
            var reach = Search(save, place, true);
            return Steps
                .Take(Steps.IndexOf(boss))
                .Where(x =>
                    x.Gear
                    && !skipped.Contains(x.Id)
                    && !IsDone(x, save, marked)
                    && IsMet(x.When, save)
                    && x.Price <= save.GeoWithRelics()
                    && Route(x, reach, place.Scene, save) != null
                )
                .ToList();
        }

        /// <summary>
        /// On the way through the blue door without enough lifeblood: the same step, but by way of the bench where the
        /// charms can be changed. Null when that is not needed or not possible.
        /// </summary>
        Leg LifebloodFirst(Situation now, Leg leg)
        {
            bool throughDoor =
                leg.Path.Contains(Lifeblood.DoorNode) && leg.Path.Any(x => SceneOf(x) == Lifeblood.RoomBehindDoor);
            if (leg.Stop != StopKind.None || !throughDoor || now.Scene == Lifeblood.RoomBehindDoor)
                return null;
            if (Lifeblood.DoorOpens(now.Save))
                return null;

            var door = Place.AtNode(Lifeblood.DoorNode);
            var fromDoor = Search(now.Save, door, true, null, true);
            Leg best = null;
            float bestCost = Unreachable;
            foreach (var bench in Steps.Where(x => x.IsBench))
            {
                var toBench = Route(bench, now.Reach, now.Scene, now.Save);
                var onward = toBench == null ? null : Route(bench, fromDoor, door.Scene, now.Save);
                if (onward == null || toBench.Path.Contains(Lifeblood.DoorNode))
                    continue;
                float cost = toBench.Cost + 2 * onward.Cost; // every room after the bench can cost lifeblood
                if (cost >= bestCost)
                    continue;
                best = toBench;
                bestCost = cost;
            }
            if (best == null)
                return null;
            best.StopText = LifebloodText(now.Save, best.Step);
            return best.AsStopFor(leg, StopKind.Lifeblood);
        }

        static string LifebloodText(ISave save, Step bench)
        {
            var wear = Lifeblood.BestCharms(save);
            int spare = wear.Masks - Lifeblood.MasksNeeded;
            string charms = Words.List(wear.Charms.Select(x => Charms.Name(save, x)).ToList());
            return $"First {Words.LowerFirst(bench.Text)} and wear {charms}. "
                + $"The blue door needs {Lifeblood.MasksNeeded} lifeblood masks and you have {save.Value("healthBlue")}. "
                + $"This gives you {wear.Masks}"
                + (spare > 0 ? $", so you can lose {spare} on the way." : ", so do not get hit on the way.");
        }
    }
}
