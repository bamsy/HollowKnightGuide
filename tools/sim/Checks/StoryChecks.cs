using System;
using System.Collections.Generic;
using System.Linq;

namespace HollowGuide.Sim
{
    /// <summary>Boss fights and quests that need more than walking to a place.</summary>
    static class StoryChecks
    {
        public static void Run()
        {
            BenchBeforeMantisLords();
            NightmareKingGrimm();
            StepsAreInTheirOwnRoom();
            BlackEgg();
            foreach (var (id, goal) in new[] { ("flower_elder", "Town"), ("flower_god", "GG_Waterways") })
                DelicateFlower(id, goal);
        }

        static void BenchBeforeMantisLords()
        {
            var now = new Situation("hasWalljump", "hasDash", "quakeLevel", "openedCityGate");
            Func<string, Leg> rest = from =>
                now.Guide.RestFirst(now.Save, now.Route("mantis_lords", from), Place.AtNode(from));
            Func<string, string> bench = from => rest(from)?.StopAt.Id ?? "none";

            now.Save["simpleKeys"] = 1;
            var fromCity = rest("Ruins1_31[left1]");
            Check.That(
                "a key in the pocket does not lead to the bench through the Waterways: "
                    + (fromCity == null ? "no bench" : fromCity.StopAt.Id),
                fromCity == null || !fromCity.Path.Any(x => x.StartsWith("Waterways"))
            );
            now.Save["simpleKeys"] = 0;

            string near = bench("Fungus2_14[right1]"),
                city = bench("Fungus2_21[right1]"),
                arena = bench("Fungus2_15[top3]");
            now.Save.RestAt("Fungus2_13");
            string rested = bench("Fungus2_14[right1]");
            Check.That(
                $"bench before the Mantis Lords: next to it {near}, from the city {city}, in the arena {arena}, "
                    + $"after resting {rested}",
                near == "Bench-Bretta"
                    && city == "Bench-Bretta"
                    && arena == "none"
                    && rested == "none"
                    && bench("Fungus2_14[top1]") == "none"
            );
        }

        static void NightmareKingGrimm()
        {
            var guide = Program.LoadGuide();
            var grimm = guide.Steps.First(x => x.Id == "nkg");
            var tent = guide.MapOf("Grimm_Main_Tent");
            tent.SetGoal(grimm.Position[0], grimm.Position[1], true, true);
            Check.That(
                $"  Nightmare King Grimm is asked for in the back room ({grimm.Position[0]:F0}), "
                    + "and there is a way to him",
                Math.Abs(grimm.Position[0] - 167.4) < 2
                    && grimm.Hint.Contains("Dream Nail")
                    && grimm.Hint.Contains("Wear Grimmchild")
                    && tent.PathFrom(5, 8) != null
            );

            var before = new[] { "seer_1500", "grubs_all", "king_fragment", "salubra_all" };
            var order = before
                .Concat(new[] { "nkg", "ending1" })
                .Select(id => guide.Steps.FindIndex(x => x.Id == id))
                .ToList();
            int fight = order[4],
                ending = order[5],
                lastUpgrade = guide.Steps.FindLastIndex(x => x.Gear);
            Check.That(
                $"  and only when every upgrade is there: {string.Join(" < ", order)}, last upgrade {lastUpgrade}",
                order.All(x => x > 0) && order.Take(4).All(x => x < fight) && fight < ending && lastUpgrade < fight
            );
        }

        /// <summary>
        /// A step whose way ends in another room than the one it is in sends people back and forth between the two.
        /// </summary>
        static void StepsAreInTheirOwnRoom()
        {
            var guide = Program.LoadGuide();
            Func<Step, bool> endsElsewhere = step =>
                step.Approaches.SelectMany(x => x.Nodes)
                    .Select(x => guide.Nodes[x])
                    .Any(x => Guide.GateOf(x) != null && Guide.SceneOf(x) != step.Scene);
            var wrong = guide
                .Steps.SelectMany(x => new[] { x, x.Alternative })
                .Where(x => x != null && endsElsewhere(x))
                .Select(x => x.Id ?? x.Text)
                .ToList();
            Check.That($"every step is reached in its own room ({string.Join(", ", wrong)})", wrong.Count == 0);
        }

        static void BlackEgg()
        {
            var now = new Situation(
                "hasWalljump",
                "hasDash",
                "openedTown",
                "openedCrossroads",
                "openedBlackEggDoor",
                "lurienDefeated",
                "hegemolDefeated",
                "monomonDefeated"
            );
            now.Save["guardiansDefeated"] = 3;
            now.Save["royalCharmState"] = 4;
            foreach (
                var (id, x) in new[]
                {
                    ("World_Sense", 202.2),
                    ("ending1", 246.0),
                    ("ending2", 246.0),
                    ("ending3", 246.0),
                }
            )
            {
                Func<Place, string> exit = place =>
                {
                    var leg = now.Route(id, place);
                    return leg == null ? "none" : leg.ExitNode ?? "here";
                };
                const string Hallway = "Room_Final_Boss_Atrium";
                var exits = new[]
                {
                    new Place("Crossroads_02", "left1"),
                    new Place("Room_temple", "left1"),
                    new Place("Room_temple", "door1"),
                    new Place(Hallway, "left1"),
                    new Place(Hallway, null, new[] { 100f, 6f }),
                    new Place(Hallway, null, new[] { 196f, 6f }),
                }
                    .Select(exit)
                    .ToArray();
                var want = new[]
                {
                    "Crossroads_02[door1]",
                    "Room_temple[door1]",
                    "Room_temple[door1]",
                    "here",
                    "here",
                    "here",
                };
                Check.That(
                    $"{id}: in through the egg door and then stay in ({string.Join(", ", exits)})",
                    exits.SequenceEqual(want) && Math.Abs(now.Step(id).Position[0] - x) < 1
                );
            }
        }

        static void DelicateFlower(string id, string goal)
        {
            var now = new Situation(
                "hasWalljump",
                "hasDash",
                "hasDoubleJump",
                "hasSuperDash",
                "hasShadowDash",
                "hasAcidArmour",
                "hasDreamNail",
                "hasLantern",
                "openedTown",
                "openedTownBuilding",
                "openedRestingGrounds",
                "openedRoyalGardens",
                "openedGardensStagStation",
                "openedWaterwaysManhole",
                "openedCityGate",
                "quakeLevel",
                "extraFlowerAppear"
            );
            const string Mansion = "RestingGrounds_12[bot1]";
            const string Grave = "Fungus3_49[right1]";
            const string Station = "Fungus3_40[right1]";
            Func<string, string> next = from =>
            {
                var leg = now.Next(from, marked: now.AllBut(id));
                return leg == null ? "none" : leg.Step.Scene + " " + leg.ExitNode;
            };

            string beforeQuest = next(Mansion);
            now.Save.SetSceneFlag("Room_Mansion", "Heart Piece");
            now.Save["extraFlowerAppear"] = 0;
            string beforeRest = next(Mansion);
            now.Save["extraFlowerAppear"] = 1;
            string pick = next(Mansion),
                atGrave = next(Grave);
            now.Save["hasXunFlower"] = 1;
            string carry = next(Grave),
                pastStation = next(Station);
            now.Save["xunFlowerBroken"] = 1;
            string broken = next(Station);
            Check.That(
                $"{id}: not before the quest is over ({beforeQuest}) or before a rest ({beforeRest}), then at the grave "
                    + $"({pick}; {atGrave}), to {carry}, not by stag ({pastStation}), and after breaking it back to the "
                    + $"grave ({broken})",
                beforeQuest == "none"
                    && beforeRest == "none"
                    && pick.StartsWith("Fungus3_49")
                    && atGrave == "Fungus3_49 "
                    && carry == goal + " Fungus3_49[right1]"
                    && pastStation.StartsWith(goal)
                    && !pastStation.Contains("Stag")
                    && broken.StartsWith("Fungus3_49")
            );
        }
    }
}
