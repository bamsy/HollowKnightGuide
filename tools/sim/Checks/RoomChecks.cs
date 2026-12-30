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

        public static void Run()
        {
            EveryRoom();
            KingsPass();
            Gates();
        }

        static void EveryRoom()
        {
            var guide = Program.LoadGuide();
            var save = new FakeSave();
            save.Set(
                2,
                "hasWalljump",
                "hasDash",
                "hasDoubleJump",
                "hasSuperDash",
                "hasLantern",
                "hasAcidArmour",
                "hasShadowDash",
                "hasDreamNail",
                "quakeLevel",
                "screamLevel",
                "fireballLevel"
            );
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
                    bool known = map.SetGoal(goal.Value[0], goal.Value[1], true, true);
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
                        else if (GuideSendsYou(guide, save, scene, from.Key, goal.Key))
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
        static bool GuideSendsYou(Guide guide, FakeSave save, string scene, string from, string goal)
        {
            if (goal[0] != '#')
                return guide.ConnectedInRoom(from, goal, save);
            var step = guide.Steps.First(x => x.Id == goal.Substring(1));
            var leg = guide.Route(step, guide.Search(save, Place.AtNode(from), true), scene, save);
            return leg != null && leg.ExitNode == null;
        }

        /// <summary>King's Pass has the most winding way of all.</summary>
        static void KingsPass()
        {
            var map = Program.LoadGuide().MapOf("Tutorial_01");
            map.UpdateGates((x1, y1, x2, y2) => false);
            map.SetGoal(11, 80.5f, true, true);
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
            map.UpdateGates((x1, y1, x2, y2) => false);
            bool sameAgain = map.UpdateGates((x1, y1, x2, y2) => false),
                shutAgain = map.UpdateGates((x1, y1, x2, y2) => true);
            Check.That("a wall that breaks or a gate that shuts is noticed", !sameAgain && shutAgain);
        }
    }
}
