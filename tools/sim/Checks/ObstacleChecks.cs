using System;
using System.Linq;

namespace HollowGuide.Sim
{
    /// <summary>
    /// Gates, walls and floors: which way the guide takes while they are shut, and what it says about them.
    /// </summary>
    static class ObstacleChecks
    {
        public static void Run()
        {
            LemmsGate();
            FloorOverCityGate();
            CatacombsWall();
            InfectedCrossroads();
            QueensGardensAndDeepnest();
            NoskWalls();
            HiveWall();
            TollGates();
            OtherWaysIn();
            WhitePalace();
            PathOfPain();
            OneWayBarriers();
            CrystalPeakLift();
        }

        static void LemmsGate()
        {
            var now = new Situation("hasWalljump", "hasDash");
            var shut = now.Route("lemm1", "Ruins1_05b[left1]");
            var above = now.Route("lemm1", "Ruins1_05b[top1]");
            now.Save.SetSceneFlag("Ruins1_05b", "Ruins Lever 1");
            var opened = now.Route("lemm1", "Ruins1_05b[left1]");
            bool goesRound =
                shut != null && shut.Path.Contains("Ruins1_05c[bot1]") && shut.ExitNode == "Ruins1_05b[left1]";
            Check.That(
                "Lemm is reached from above until the gate lever is hit: "
                    + (shut == null ? "no way" : string.Join(" > ", shut.Path)),
                goesRound && IsHere(above) && IsHere(opened)
            );
        }

        static void FloorOverCityGate()
        {
            var now = new Situation("hasWalljump", "hasDash", "quakeLevel", "openedCityGate");
            var leg = now.Route("mantis_lords", "Fungus2_21[right1]");
            var floor = now.Guide.NextObstacle(leg, now.Save);
            now.Save.SetSceneFlag("Fungus2_21", "Quake Floor");
            var broken = now.Guide.NextObstacle(leg, now.Save);
            var fromOtherSide = now.Route("mantis_lords", "Fungus2_21[left1]");
            Check.That(
                "the floor over the city gate is named until it is broken: "
                    + (floor == null ? "none" : floor.Text + " at " + string.Join(",", floor.Position)),
                floor?.Position != null
                    && floor.Text.Contains("Desolate Dive")
                    && broken == null
                    && fromOtherSide?.Obstacles.Count == 0
            );
        }

        static void CatacombsWall()
        {
            var now = new Situation(
                "hasWalljump",
                "hasDash",
                "hasSuperDash",
                "hasDreamNail",
                "killedBigFly",
                "openedRestingGrounds",
                "openedTown"
            );
            now.Save["quakeLevel"] = 2;
            Func<bool, string> exit = lenient =>
                now.Route("Soul_Eater", "Ruins2_10[left1]", lenient)?.ExitNode ?? "none";
            string shut = exit(false) + "," + exit(true);
            now.Save["restingGroundsCryptWall"] = 1;
            string open = exit(false);
            Check.That(
                $"the catacombs wall by the lift: closed {shut}, broken {open}",
                shut == "Ruins2_10[left1],Ruins2_10[left1]" && open == "Ruins2_10[right1]"
            );
        }

        static void InfectedCrossroads()
        {
            var now = new Situation(
                "hasWalljump",
                "hasDash",
                "hasDreamNail",
                "falseKnightDefeated",
                "killedBigFly",
                "shamanPillar"
            );
            Func<string> way = () =>
            {
                var leg = now.Route("Bench-Ancestral_Mound", "Crossroads_10[left1]");
                return leg == null ? "none" : leg.ExitNode + " " + leg.Rooms;
            };
            string before = way();
            now.Save["crossroadsInfected"] = 1;
            string after = way();
            Check.That(
                $"False Knight's room to the Ancestral Mound: before the infection {before}, after {after}",
                before == "Crossroads_10[left1] 2" && after.StartsWith("Crossroads_10[right1]")
            );
        }

        static void QueensGardensAndDeepnest()
        {
            var now = new Situation(
                "hasWalljump",
                "hasDash",
                "hasDoubleJump",
                "hasSuperDash",
                "hasDreamNail",
                "openedCityGate",
                "quakeLevel"
            );
            Func<string, string, string> see = (id, from) =>
            {
                var leg = now.Route(id, from);
                if (leg == null)
                    return "no way";
                var obstacle = now.Guide.NextObstacle(leg, now.Save);
                string after = obstacle == null ? "" : " after " + string.Join(",", obstacle.Position);
                return (leg.ExitNode ?? "here") + after;
            };

            Check.Same(
                "the shut gate behind the Queen's Gardens arena leads to its switch",
                see("Whispering_Root-Queens_Gardens", "Fungus3_05[right1]"),
                "Fungus3_05[right2] after 49.5,9.4"
            );
            now.Save.SetSceneFlag("Fungus3_05", "Gate Switch");
            Check.Same(
                "and to the exit once it is hit",
                see("Whispering_Root-Queens_Gardens", "Fungus3_05[right1]"),
                "Fungus3_05[right2]"
            );

            Check.Same(
                "the wall below the Love Key breaks",
                see("Grub-Deepnest_Mimic", "Fungus3_39[left1]"),
                "Fungus3_39[right1] after 42.3,9"
            );
            now.Save.SetSceneFlag("Fungus3_39", "One Way Wall");
            Check.Same("and is not named again", see("Grub-Deepnest_Mimic", "Fungus3_39[left1]"), "Fungus3_39[right1]");

            string shut = see("Bench-Waterways", "Waterways_02[bot1]");
            now.Save.SetSceneFlag("Waterways_02", "Quake Floor");
            string open = see("Bench-Waterways", "Waterways_02[bot1]");
            bool through = shut == "here" || shut.StartsWith("Waterways_02[t");
            Check.Same(
                "a Dive floor is no way up until it is broken",
                (through ? "goes through" : "goes round") + ", then " + open,
                "goes round, then here"
            );
        }

        static Situation LateGame()
        {
            return new Situation(
                "hasWalljump",
                "hasDash",
                "hasDoubleJump",
                "hasSuperDash",
                "hasLantern",
                "hasAcidArmour",
                "quakeLevel"
            );
        }

        static void NoskWalls()
        {
            var now = LateGame();
            Func<Leg> toNosk = () => now.Route("nosk", "Deepnest_31[right1]");
            var leg = toNosk();
            var wall = now.Guide.NextObstacle(leg, now.Save);
            Check.That(
                "to Nosk by the wall that breaks from this side",
                IsAt(wall, 95.2) && !leg.Obstacles.Any(x => IsAt(x, 109.5))
            );
            now.Save.SetSceneFlag("Deepnest_31", "Breakable Wall");
            Check.That("then the second one", IsAt(now.Guide.NextObstacle(toNosk(), now.Save), 44.4));
        }

        static void HiveWall()
        {
            var now = LateGame();
            foreach (string gate in new[] { "left1", "right1" })
            {
                Func<Obstacle> next = () =>
                    now.Guide.NextObstacle(now.Route("Mask_Shard-Hive", $"Hive_04[{gate}]"), now.Save);
                now.Save.SetSceneFlag("Hive_04", "Hive Break Wall", false);
                var wall = next();
                now.Save.SetSceneFlag("Hive_04", "Hive Break Wall");
                Check.That(
                    $"the Hive mask shard from {gate}: a big bee has to smash the wall",
                    IsAt(wall, 136.9) && wall.Text.Contains("big bee") && next() == null
                );
            }
        }

        static void TollGates()
        {
            var now = LateGame();
            foreach (
                var (from, to, machine) in new[]
                {
                    ("Fungus1_31[top1]", "Bench-Greenpath_Toll", 22.3),
                    ("Fungus1_31[bot1]", "Bench-Greenpath_Toll", 10.5),
                }
            )
            {
                now.Save.SetSceneFlag("Fungus1_31", "Toll Gate Machine", false);
                Func<Obstacle> next = () => now.Guide.NextObstacle(now.Route(to, from), now.Save);
                var toll = next();
                now.Save.SetSceneFlag("Fungus1_31", "Toll Gate Machine");
                Check.That(
                    $"the toll bench from {from}: pay at the machine on this side",
                    IsAt(toll, machine) && toll.Text.Contains("Pay") && next() == null
                );
            }
        }

        /// <summary>Things nobody would take for a way in.</summary>
        static void OtherWaysIn()
        {
            var now = LateGame();
            Func<string, string, Obstacle> next = (id, from) => now.Guide.NextObstacle(now.Route(id, from), now.Save);
            string shell = now.Guide.Steps.First(x => x.Scene == "Fungus1_28" && x.Id.Contains("Baldur")).Id;
            Check.That(
                "Baldur Shell: open the chest that plugs the shaft",
                IsAt(next(shell, "Fungus1_28[left1]"), 77.9)
            );

            var trap = next("Rancid_Egg-Beast's_Den", "Deepnest_Spider_Town[left1]");
            now.Save["spiderCapture"] = 1;
            Check.That(
                "Beast's Den: sit on the bench that is a trap",
                IsAt(trap, 47) && next("Rancid_Egg-Beast's_Den", "Deepnest_Spider_Town[left1]") == null
            );
        }

        /// <summary>
        /// The orbs on both sides of the atrium. Each side shuts for good once its orb is lit, and one of the exits is
        /// behind a gate with its lever on the far side.
        /// </summary>
        static void WhitePalace()
        {
            const string Atrium = "White_Palace_03_hub";
            var now = LateGame();
            now.Save.Set(3, "dreamNailUpgraded", "hasDreamNail");
            now.Save.Set(1, "whitePalaceOrb_1");
            now.Save.RestAt(Atrium);
            var bench = new Place(Atrium, null, new[] { 53.2f, 46.5f });
            Func<string, Place, string> exit = (id, from) =>
            {
                var leg = now.Route(id, from);
                return leg == null ? "no way" : leg.ExitNode ?? "here";
            };
            Check.Same("left orb from the atrium bench: not by the gate", exit("orb2", bench), Atrium + "[left2]");
            Check.Same("right orb from there", exit("orb3", bench), Atrium + "[right1]");
            Check.Same(
                "  first the long way round",
                exit("orb3", At("White_Palace_15[left1]")),
                "White_Palace_15[right2]"
            );
            var lever = now.Guide.NextObstacle(now.Route("orb3", "White_Palace_15[right1]"), now.Save);
            Check.That("  to the lever above it", IsAt(lever, 28.8));

            var left = now.Guide.IsDone(now.Step("orb2"), now.Save, Situation.None);
            now.Save["whitePalaceOrb_3"] = 1;
            Check.That(
                "the lever on the left lights the left orb, and that side shuts",
                !left
                    && now.Guide.IsDone(now.Step("orb2"), now.Save, Situation.None)
                    && !now.Guide.IsDone(now.Step("orb3"), now.Save, Situation.None)
                    && !now.Guide.ConnectedInRoom(Atrium, Atrium + "[left2]", now.Save)
                    && exit("orb3", bench) == Atrium + "[right1]"
            );
            now.Save["whitePalace05_lever"] = 1;
            Check.Same("the right orb once its lever is hit", exit("orb3", At("White_Palace_15[left1]")), "here");
            now.Save["whitePalaceOrb_2"] = 1;
            Check.Same("both orbs: up", exit("king_fragment", bench), Atrium + "[top1]");
            string wayOut = exit("nailsmith", bench);
            Check.That(
                "the way out is a warp the arrow can point at: " + wayOut,
                now.Guide.TravelSpots.TryGetValue(wayOut, out var spots) && spots.ContainsKey(Atrium)
            );
        }

        static void PathOfPain()
        {
            const string Entrance = "White_Palace_17[bot1]";
            var now = LateGame();
            now.Save.Set(3, "dreamNailUpgraded", "hasDreamNail");
            var shut = now.Route("path_of_pain", Entrance);
            var lever = now.Guide.NextObstacle(shut, now.Save);
            now.Save.SetSceneFlag("White_Palace_17", "WP Lever");
            var opened = now.Route("path_of_pain", Entrance);
            Check.That(
                "in the Path of Pain first to the lever, then through its gate",
                IsAt(lever, 82.1)
                    && opened?.ExitNode == "White_Palace_17[right1]"
                    && now.Guide.NextObstacle(opened, now.Save) == null
            );
        }

        static Place At(string entrance)
        {
            return Place.AtNode(entrance);
        }

        static void OneWayBarriers()
        {
            foreach (
                var (gate, inside, field) in new[]
                {
                    ("Crossroads_09[right1]", "Crossroads_09[left1]", "crossroadsMawlekWall"),
                    ("Deepnest_East_02[right1]", "Deepnest_East_02[bot1]", "outskirtsWall"),
                    ("Fungus3_47[left1]", "Fungus3_47[door1]", "oneWayArchive"),
                    ("RestingGrounds_10[left1]", "RestingGrounds_10[top2]", "restingGroundsCryptWall"),
                    ("Waterways_05[right1]", "Waterways_05[bot2]", "dungDefenderWallBroken"),
                    ("Fungus3_40[right1]", "Fungus3_40[top1]", "openedGardensStagStation"),
                    ("Waterways_09[left1]", "Waterways_09[right1]", "waterwaysGate"),
                }
            )
            {
                var now = LateGame();
                now.Save.Set(1, "killedMawlek", "defeatedDungDefender");
                bool before = now.Guide.ConnectedInRoom(gate, inside, now.Save);
                now.Save[field] = 1;
                bool after = now.Guide.ConnectedInRoom(gate, inside, now.Save);
                Check.That(
                    $"wall or gate behind {gate} keeps you out until it is broken from inside",
                    !before && after
                );
            }
        }

        static void CrystalPeakLift()
        {
            var now = new Situation(
                "hasWalljump",
                "hasDash",
                "hasDoubleJump",
                "hasSuperDash",
                "hasLantern",
                "quakeLevel",
                "killedBigFly",
                "openedTown",
                "openedTownBuilding",
                "openedCrossroads"
            );
            Func<Leg> toPeak = () => now.Route("Grub-Crystal_Peak_Mimic", "Town[left1]", false);
            var leg = toPeak();
            string path = leg == null ? "no way" : string.Join(" > ", leg.Path.Take(9));
            Check.That(
                $"Crystal Peak from Dirtmouth: not by the lift while it is up ({path})",
                leg != null && !leg.Path.Contains("Town[right1]")
            );
            now.Save["mineLiftOpened"] = 1;
            Check.That("  and by the lift once it is open", toPeak()?.Path.Contains("Town[right1]") == true);
        }

        /// <summary>The leg ends in the room it starts in.</summary>
        static bool IsHere(Leg leg)
        {
            return leg != null && leg.ExitNode == null;
        }

        static bool IsAt(Obstacle obstacle, double x)
        {
            return obstacle != null && Math.Abs(obstacle.Position[0] - x) < 1;
        }
    }
}
