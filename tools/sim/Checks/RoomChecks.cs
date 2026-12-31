using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace HollowGuide.Sim
{
    /// <summary>
    /// The way through every room: from each entrance to everything the guide could send the player to.
    /// </summary>
    static class RoomChecks
    {
        /// <summary>
        /// One grub sits behind leaves that do not count as an opening. The arrow points straight at it.
        /// </summary>
        const string KnownGap = "Fungus3_22";
        const int KnownGapWays = 3;

        static readonly string[] Abilities =
        {
            "hasWalljump",
            "hasDash",
            "hasDoubleJump",
            "hasSuperDash",
            "hasLantern",
            "hasAcidArmour",
            "hasShadowDash",
            "hasDreamNail",
            "screamLevel",
            "fireballLevel",
        };

        /// <summary>
        /// Entrances under a floor or behind a wall that has to be broken to get to them at all, so it is never shut
        /// when the player comes from there.
        /// </summary>
        static readonly HashSet<string> OnlyOnceOpened = new HashSet<string>
        {
            "Crossroads_09[right1]",
            "Deepnest_East_16[bot1]",
            "RestingGrounds_05[bot1]",
            "Ruins1_30[bot1]",
            "Waterways_05[bot2]",
        };

        /// <summary>
        /// Exits near a bench whose gate is open whenever the guide leads there: it shuts only for a fight, it opens with
        /// something the way needs anyway, or it has to be paid to get to the bench.
        /// </summary>
        static readonly HashSet<string> OpenInTime = new HashSet<string>
        {
            "Fungus1_31[bot1]",
            "Fungus1_31[right1]",
            "Fungus1_31[top1]",
            "Fungus2_31[left1]",
            "Fungus3_40[top1]",
            "Mines_18[left1]",
            "Mines_18[right1]",
            "Mines_18[top1]",
            "White_Palace_01[top1]",
            "White_Palace_03_hub[left2]",
            "White_Palace_03_hub[right1]",
            "White_Palace_03_hub[top1]",
        };

        public static void Run()
        {
            EveryRoom();
            FromTheRightSide(Moves.All);
            FromTheRightSide(new Moves { Climb = true, Swim = true });
            FromEveryBench();
            JonisCave();
            PathOfPain();
            KingsPass();
            Gates();
        }

        static void EveryRoom()
        {
            var guide = Program.LoadGuide();
            var save = new FakeSave();
            save.Set(2, Abilities);
            save.Set(2, "quakeLevel");
            int ways = 0,
                separate = 0,
                odd = 0;
            double slowest = 0;
            string slowestRoom = "";
            var missing = new List<string>();
            foreach (string scene in guide.MappedRooms)
            {
                var map = guide.MapOf(scene);
                var entrances = guide.Positions.Where(x => Guide.SceneOf(x.Key) == scene).ToList();
                foreach (var goal in GoalsIn(guide, scene, entrances))
                {
                    var clock = Stopwatch.StartNew();
                    bool known = map.SetGoal(goal.Value[0], goal.Value[1], Moves.All);
                    if (clock.Elapsed.TotalMilliseconds > slowest && ways > 50)
                    {
                        slowest = clock.Elapsed.TotalMilliseconds;
                        slowestRoom = scene;
                    }
                    foreach (var from in entrances.Where(x => x.Key != goal.Key))
                    {
                        ways++;
                        var path = known ? map.PathFrom(from.Value[0], from.Value[1]) : null;
                        if (path != null)
                            odd += float.IsNaN(RoomMap.Length(path)) || path.Count > 200 ? 1 : 0;
                        else if (GuideSendsYou(guide, save, scene, from.Key, goal.Key, out _))
                            missing.Add(from.Key + " -> " + goal.Key);
                        else
                            separate++;
                    }
                }
            }
            Console.WriteLine(
                $"{ways} ways in {guide.MappedRooms.Count()} rooms, {separate} between parts of a room that do not "
                    + $"connect, {missing.Count} missing, {odd} odd; slowest map {slowest:F1} ms ({slowestRoom})"
            );
            bool onlyKnownGap = missing.Count == KnownGapWays && missing.All(x => x.StartsWith(KnownGap));
            Check.That(
                "there is a way through every room the guide sends you to"
                    + (
                        onlyKnownGap
                            ? $", except to one grub behind a leaf wall ({KnownGap}), where the arrow stays straight"
                            : ""
                    ),
                missing.Count == 0 || onlyKnownGap
            );
            foreach (string way in missing.Take(40))
                Check.Note("no way " + way);
        }

        /// <summary>Entrances, steps ("#" and their name) and stag bells, lifts and trams in a room.</summary>
        static Dictionary<string, float[]> GoalsIn(
            Guide guide,
            string scene,
            List<KeyValuePair<string, float[]>> entrances
        )
        {
            var goals = new Dictionary<string, float[]>(entrances);
            foreach (var step in guide.Steps.Where(x => x.Scene == scene && x.Position != null))
                goals["#" + step.Id] = step.Position;
            foreach (var spot in guide.TravelSpots)
                if (spot.Value.TryGetValue(scene, out var position))
                    goals[spot.Key] = position;
            return goals;
        }

        /// <summary>
        /// Whether the guide would ever send the player from this entrance to that goal inside the room.
        /// </summary>
        /// <param name="obstacle">What the arrow points at before the goal itself, if anything.</param>
        static bool GuideSendsYou(
            Guide guide,
            FakeSave save,
            string scene,
            string from,
            string goal,
            out Obstacle obstacle
        )
        {
            obstacle = null;
            if (goal[0] != '#')
                return guide.ConnectedInRoom(from, goal, save);
            var step = guide.Steps.First(x => x.Id == goal.Substring(1));
            var leg = guide.Route(step, guide.Search(save, Place.AtNode(from), true), scene, save);
            obstacle = guide.NextObstacle(leg, save);
            return leg != null && leg.ExitNode == null;
        }

        /// <summary>
        /// With every wall and floor still whole, no way may need one that does not open from the player's side. Gates
        /// that open elsewhere count as open: ObstacleChecks is about those.
        /// </summary>
        static void FromTheRightSide(Moves moves)
        {
            var guide = Program.LoadGuide();
            var save = new FakeSave();
            save.Set(2, Abilities);
            if (moves.Dive)
                save.Set(2, "quakeLevel");
            int ways = 0;
            var wrong = new List<string>();
            foreach (string scene in guide.MappedRooms)
            {
                var map = guide.MapOf(scene);
                foreach (var opening in map.Openings)
                    opening.IsShut = opening.From != OpensFrom.Elsewhere;
                var entrances = guide.Positions.Where(x => Guide.SceneOf(x.Key) == scene).ToList();
                foreach (var goal in GoalsIn(guide, scene, entrances))
                foreach (var from in entrances.Where(x => x.Key != goal.Key && !OnlyOnceOpened.Contains(x.Key)))
                {
                    if (!GuideSendsYou(guide, save, scene, from.Key, goal.Key, out var obstacle))
                        continue;
                    var target = obstacle?.Position ?? goal.Value;
                    if (!map.SetGoal(target[0], target[1], moves))
                        continue;
                    ways++;
                    if (map.IsShutOff(from.Value[0], from.Value[1]))
                        wrong.Add(from.Key + " -> " + goal.Key);
                }
            }
            Check.That(
                $"{ways} ways open walls and floors from the right side"
                    + (moves.Dive ? "" : ", also without the dive"),
                wrong.Count == 0
            );
            foreach (string way in wrong)
                Check.Note("wrong side: " + way);
        }

        /// <summary>
        /// Whoever wakes up at a bench came in by no entrance. With everything in the room still shut, the guide may only
        /// pick exits that can be walked to, or has to say what to open.
        /// </summary>
        static void FromEveryBench()
        {
            var guide = Program.LoadGuide();
            var wrong = new SortedSet<string>();
            var benches = guide.Steps.Where(x => x.IsBench && guide.MappedRooms.Contains(x.Scene)).ToList();
            foreach (var bench in benches)
            {
                var save = new FakeSave();
                save.Set(2, Abilities);
                save.Set(2, "quakeLevel");
                save.RestAt(bench.Scene);
                var map = guide.MapOf(bench.Scene);
                var reach = guide.Search(save, new Place(bench.Scene, null, bench.Position), true);
                foreach (var step in guide.Steps)
                {
                    var leg = guide.Route(step, reach, bench.Scene, save);
                    if (leg?.ExitNode == null || leg.Fight != null || guide.NextObstacle(leg, save) != null)
                        continue;
                    if (OpenInTime.Contains(leg.ExitNode) || !guide.Positions.TryGetValue(leg.ExitNode, out var exit))
                        continue;
                    if (map.SetGoal(exit[0], exit[1], Moves.All) && map.IsShutOff(bench.Position[0], bench.Position[1]))
                        wrong.Add($"{bench.Id} -> {leg.ExitNode}");
                }
            }
            Check.That($"from {benches.Count} benches, no exit behind a gate that is still shut", wrong.Count == 0);
            foreach (string way in wrong)
                Check.Note("behind a gate: " + way);
        }

        /// <summary>
        /// The floor in the dark cave before Joni's Blessing only breaks from above. From below, the way is all around
        /// the cave.
        /// </summary>
        static void JonisCave()
        {
            var guide = Program.LoadGuide();
            var map = guide.MapOf("Cliffs_04");
            var charm = guide.Positions["Cliffs_04[right1]"];
            Func<List<RoomMap.Point>> fromBelow = () =>
            {
                map.SetGoal(charm[0], charm[1], Moves.All);
                return map.PathFrom(50, 47);
            };
            Func<bool> goesRound = () => fromBelow().Any(p => p.Y < 15) && !map.IsShutOff(50, 47);
            bool shut = goesRound();
            map.UpdateOpenings((x1, y1, x2, y2) => false);
            bool broken = !goesRound() && RoomMap.Length(fromBelow()) < 60;
            Check.That("Joni's Blessing: all around the cave, or straight up once the floor is broken", shut && broken);
        }

        /// <summary>
        /// The lever for the gate in the second room of the Path of Pain is at the top. The shaft next to it is only a way
        /// down, so the way up is through everything on the left.
        /// </summary>
        static void PathOfPain()
        {
            var map = Program.LoadGuide().MapOf("White_Palace_17");
            map.SetGoal(82.1f, 104.2f, Moves.All);
            var up = map.PathFrom(80, 5);
            Check.That(
                "the Path of Pain: up on the left to the lever"
                    + $" ({(up == null ? "no way" : string.Join(" > ", up.Select(p => $"{p.X:0},{p.Y:0}")))})",
                !map.IsShutOff(80, 5) && up.Any(p => p.X < 40) && !up.Any(p => p.X > 70 && p.Y > 45 && p.Y < 90)
            );
        }

        /// <summary>King's Pass has the most winding way of all.</summary>
        static void KingsPass()
        {
            var map = Program.LoadGuide().MapOf("Tutorial_01");
            map.UpdateOpenings((x1, y1, x2, y2) => false);
            map.SetGoal(11, 80.5f, Moves.All);
            var path = map.PathFrom(190, 65);
            Check.That(
                "King's Pass: down, right, down, left along the bottom, up the shaft "
                    + $"({(path == null ? 0 : path.Count - 2)} turns)",
                path != null
                    && path.Any(p => p.X < 62 && p.X > 5 && p.Y < 15)
                    && path.Any(p => p.Y > 20 && p.Y < 45 && p.X > 90)
                    && path.Count < 20
            );
        }

        static void Gates()
        {
            var map = Program.LoadGuide().MapOf("Deepnest_31");
            map.UpdateOpenings((x1, y1, x2, y2) => false);
            bool sameAgain = map.UpdateOpenings((x1, y1, x2, y2) => false),
                shutAgain = map.UpdateOpenings((x1, y1, x2, y2) => true);
            Check.That("a wall that breaks or a gate that shuts is noticed", !sameAgain && shutAgain);
        }
    }
}
