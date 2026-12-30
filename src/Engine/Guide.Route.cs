using System.Collections.Generic;
using System.Linq;

namespace HollowGuide
{
    // The way to one step, and what the player has to be told about it.
    public partial class Guide
    {
        /// <summary>The way to a step, or null when it cannot be reached yet.</summary>
        /// <param name="step">Where to go.</param>
        /// <param name="reach">A search from where the player is.</param>
        /// <param name="scene">The room the player is in.</param>
        /// <param name="save">Needed to name fights and obstacles. Without it only the path is worked out.</param>
        public Leg Route(Step step, Reach reach, string scene, ISave save = null)
        {
            float cost;
            var approach = BestApproach(step, reach, save, out cost);
            if (approach == null)
                return null;

            int start;
            var edges = EdgesTo(approach.Nodes[0], reach, out start);
            var leg = new Leg { Step = step, Cost = cost };
            leg.Path.Add(Nodes[start]);
            foreach (var edge in edges)
            {
                leg.Path.Add(Nodes[edge.To]);
                if (_sceneOfNode[edge.To] != _sceneOfNode[edge.From] && Nodes[edge.To] != StagNode)
                    leg.Rooms++;
            }

            var detour = AroundOneWayWalls(leg, edges, reach, scene, save);
            if (detour != null)
                return detour;

            FindExit(leg, edges, reach, scene, save);
            if (leg.ExitNode == null)
            {
                AddDiveFloors(leg, approach.Needs, scene);
                if (leg.CrystalHeart == null && !CanDoWithoutCrystalHeart(step, approach, reach))
                    leg.CrystalHeart = CrystalHeartIn(approach.Needs);
            }
            if (save == null)
                return leg;

            string entrance = reach.FromGate ? Nodes[start] : "bench";
            AddRoomObstacles(leg, entrance, leg.ExitNode ?? "#" + step.Id, scene, save);
            FindFights(leg, edges, approach, scene, save);
            return leg;
        }

        Approach BestApproach(Step step, Reach reach, ISave save, out float cost)
        {
            Approach best = null;
            cost = Unreachable;
            foreach (var approach in step.Approaches)
            {
                if (approach.Nodes.Length == 0 || !HasAll(approach.Needs, reach))
                    continue;
                int node = approach.Nodes[0];
                float seconds = reach.Seconds[node];
                if (seconds == Unreachable)
                    continue;
                seconds += WalkSeconds(PositionOf(node), _sceneOfNode[node] == step.Scene ? step.Position : null);
                // between equal ways prefer one that needs no fight
                bool sparesFight =
                    seconds == cost
                    && save != null
                    && FoeIn(best.Needs, save) != null
                    && FoeIn(approach.Needs, save) == null;
                if (seconds < cost || sparesFight)
                {
                    cost = seconds;
                    best = approach;
                }
            }
            return best;
        }

        List<Edge> EdgesTo(int node, Reach reach, out int start)
        {
            var edges = new List<Edge>();
            for (start = node; reach.ArrivesBy[start] >= 0; start = edges[edges.Count - 1].From)
                edges.Add(_edges[reach.ArrivesBy[start]]);
            edges.Reverse();
            return edges;
        }

        /// <summary>
        /// A wall that only breaks from its far side is no way through unless the path comes from there. Returns
        /// another way when the path needs such a wall and there is one, else null.
        /// </summary>
        Leg AroundOneWayWalls(Leg leg, List<Edge> edges, Reach reach, string scene, ISave save)
        {
            if (reach.Openable.Count == 0)
                return null;
            for (int i = 0; i < edges.Count; i++)
                foreach (string need in edges[i].Needs.Where(x => x.StartsWith("WP:")))
                {
                    string barrier = need.Substring(3);
                    if (!reach.Openable.Contains(barrier) || OpenedBefore(barrier, leg.Path, i))
                        continue;
                    var other = Route(leg.Step, reach.Without(barrier), scene, save);
                    if (other != null)
                        return other;
                }
            return null;
        }

        /// <summary>Whether the path passes the place this is opened from before it needs it.</summary>
        bool OpenedBefore(string barrier, List<string> path, int upTo)
        {
            List<WaypointWay> ways;
            if (!_waypoints.TryGetValue(_waypointOfBarrier[barrier], out ways))
                return true;
            return ways.Any(way =>
                way.Nodes.All(n =>
                {
                    int at = path.IndexOf(Nodes[n]);
                    return at >= 0 && at <= upTo;
                })
            );
        }

        /// <summary>
        /// Finds the first place where the path leaves this room, and what is in the way up to there.
        /// </summary>
        void FindExit(Leg leg, List<Edge> edges, Reach reach, string scene, ISave save)
        {
            for (int i = 0; i < edges.Count; i++)
            {
                var edge = edges[i];
                string from = Nodes[edge.From],
                    to = Nodes[edge.To];
                string after = i + 1 < edges.Count ? Nodes[edges[i + 1].To] : null;

                AddDiveFloors(leg, edge.Needs, scene);
                if (leg.CrystalHeart == null && NeedsCrystalHeart(edge, reach, scene))
                    leg.CrystalHeart = CrystalHeartIn(edge.Needs);
                if (save != null && leg.Fight == null)
                    leg.Fight = FoeIn(edge.Needs, save);

                if (SceneOf(to) == scene || IsSpotInRoom(SceneOf(to)))
                    continue;
                // The station it would take you to is this room: nothing to ride.
                if (to == StagNode && (after == null ? leg.Step.Scene : SceneOf(after)) == scene)
                    continue;

                // A stag bell, lift or tram in this room is the place to go itself.
                Dictionary<string, float[]> rooms;
                bool rideHere = TravelSpots.TryGetValue(to, out rooms) && rooms.ContainsKey(scene);
                leg.ExitNode = rideHere ? to : from;
                leg.NextNode = rideHere && after != null ? after : to;
                return;
            }
        }

        /// <summary>
        /// Named spots without a room of their own, such as "Uumuu_Arena", belong to the room the player is in.
        /// </summary>
        bool IsSpotInRoom(string name)
        {
            return !Areas.ContainsKey(name)
                && !RoomSizes.ContainsKey(name)
                && !name.Contains("_Tram")
                && !name.Contains("Elevator")
                && !name.StartsWith("Warp-")
                && !name.StartsWith("RMC-")
                && name != StagNode;
        }

        // ---------- Crystal Heart ----------
        static string CrystalHeartIn(IEnumerable<string> needs)
        {
            string need = needs.FirstOrDefault(x => x.EndsWith("SUPERDASH"));
            return need == null ? null
                : need.StartsWith("RIGHT") ? "right"
                : "left";
        }

        /// <summary>
        /// Whether crossing this room takes Crystal Heart, with no other way between the same two places.
        /// </summary>
        bool NeedsCrystalHeart(Edge edge, Reach reach, string scene)
        {
            if (
                _sceneOfNode[edge.From] != scene
                || _sceneOfNode[edge.To] != scene
                || CrystalHeartIn(edge.Needs) == null
            )
                return false;
            return !_edgesFrom[edge.From]
                .Select(i => _edges[i])
                .Any(x => x.To == edge.To && CrystalHeartIn(x.Needs) == null && HasAll(x.Needs, reach));
        }

        static bool CanDoWithoutCrystalHeart(Step step, Approach approach, Reach reach)
        {
            return CrystalHeartIn(approach.Needs) == null
                || step.Approaches.Any(x =>
                    x.Nodes.Length > 0
                    && x.Nodes[0] == approach.Nodes[0]
                    && CrystalHeartIn(x.Needs) == null
                    && HasAll(x.Needs, reach)
                );
        }

        // ---------- fights ----------
        string FoeIn(IEnumerable<string> needs, ISave save)
        {
            foreach (string need in needs)
            {
                Foe foe;
                if (_foes.TryGetValue(need, out foe) && !IsMet(foe.Done, save))
                    return foe.Name;
            }
            return null;
        }

        void FindFights(Leg leg, List<Edge> edges, Approach approach, string scene, ISave save)
        {
            leg.Foes.UnionWith(edges.Select(x => FoeIn(x.Needs, save)).Where(x => x != null));
            string atGoal = FoeIn(approach.Needs, save);
            if (atGoal != null)
                leg.Foes.Add(atGoal);

            if (leg.ExitNode == null)
                leg.Fight = leg.Fight ?? atGoal;
            else
                foreach (var foe in _foes.Values.Where(x => x.TrapsAfter != null && x.Scene == scene))
                    if (save.Has(foe.TrapsAfter) && !IsMet(foe.Done, save))
                        leg.Fight = foe.Name;

            bool stepSaysIt = leg.Fight != null && leg.Step.Text != null && leg.Step.Text.Contains(leg.Fight);
            if (stepSaysIt)
                leg.Fight = null;
        }

        /// <summary>Drops the note about a fight as soon as that enemy is beaten.</summary>
        public void UpdateFight(Leg leg, ISave save)
        {
            if (leg.Fight != null && _foes.Values.Any(x => x.Name == leg.Fight && IsMet(x.Done, save)))
                leg.Fight = null;
        }

        // ---------- floors, walls and gates ----------
        void AddDiveFloors(Leg leg, IEnumerable<string> needs, string scene)
        {
            foreach (string need in needs)
            {
                Obstacle floor;
                if (_diveFloors.TryGetValue(need, out floor) && floor.Scene == scene && !leg.Obstacles.Contains(floor))
                    leg.Obstacles.Add(floor);
            }
        }

        /// <summary>
        /// Adds the shut gates and breakable walls between the way in and the way on. Nothing to add once one of the
        /// choices is open.
        /// </summary>
        void AddRoomObstacles(Leg leg, string from, string to, string scene, ISave save)
        {
            RoomObstacles room;
            Dictionary<string, int[][]> fromHere;
            int[][] choices;
            if (
                !_roomObstacles.TryGetValue(scene, out room)
                || !room.Between.TryGetValue(from, out fromHere)
                || !fromHere.TryGetValue(to, out choices)
            )
                return;
            var leftToOpen = choices.Select(x => x.Count(i => !IsMet(room.Items[i].Done, save))).ToList();
            int fewest = leftToOpen.Min();
            if (fewest == 0)
                return;
            var items = choices[leftToOpen.IndexOf(fewest)].Select(i => room.Items[i]);
            leg.Obstacles.InsertRange(0, items.Where(x => !leg.Obstacles.Contains(x)).ToList());
        }

        /// <summary>The floor, wall or switch in this room that has to be dealt with next, or null.</summary>
        public Obstacle NextObstacle(Leg leg, ISave save)
        {
            return leg == null ? null : leg.Obstacles.FirstOrDefault(x => !IsMet(x.Done, save));
        }

        // ---------- words ----------
        /// <summary>
        /// What to do in this room that the arrow alone does not show. Empty when there is nothing to say.
        /// </summary>
        public string Trick(Leg leg)
        {
            string hint;
            if (leg.ExitNode != null && _exitHints.TryGetValue(leg.ExitNode, out hint))
                return hint;
            return leg.CrystalHeart != null ? "Use Crystal Heart to the " + leg.CrystalHeart + " to get across." : "";
        }
    }
}
