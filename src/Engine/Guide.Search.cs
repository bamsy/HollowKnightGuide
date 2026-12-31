using System;
using System.Collections.Generic;
using System.Linq;

namespace HollowGuide
{
    // How far everything is from a place, with what the player can do now.
    public partial class Guide
    {
        /// <summary>The result of a search: how far each node is, and the way back from it.</summary>
        public class Reach
        {
            /// <summary>Seconds to each node, or float.MaxValue when it cannot be reached.</summary>
            public float[] Seconds;

            /// <summary>The edge by which the shortest way arrives at each node, -1 at the start.</summary>
            public int[] ArrivesBy;

            public Dictionary<string, int> Abilities;

            /// <summary>Waypoints and barriers that count as reached or open.</summary>
            public HashSet<string> Open;

            /// <summary>Barriers that are still shut, but can be opened from somewhere within reach.</summary>
            public HashSet<string> Openable = new HashSet<string>();

            /// <summary>The player came in by a known entrance. If not, they woke up here or were dropped here.</summary>
            public bool FromGate;

            /// <summary>The same search with one of the openable barriers kept shut.</summary>
            public Func<string, Reach> Without;

            public int Count()
            {
                return Seconds.Count(x => x < Unreachable);
            }
        }

        // Every distinct need gets a number, so a search checks each one once instead of once per edge.
        readonly List<string> _needs = new List<string>();
        readonly Dictionary<string, int> _needIds = new Dictionary<string, int>();

        int NeedId(string need)
        {
            int id;
            if (!_needIds.TryGetValue(need, out id))
            {
                id = _needIds[need] = _needs.Count;
                _needs.Add(need);
            }
            return id;
        }

        /// <summary>
        /// Needs come in four forms: "WP:name" for a waypoint or barrier, "ability", "ability>2" for more than two of
        /// it, and "REACH:node". The last one is always taken as met.
        /// </summary>
        static bool Has(string need, Dictionary<string, int> abilities, HashSet<string> open)
        {
            if (need.StartsWith("WP:"))
                return open.Contains(need.Substring(3));
            if (need.StartsWith("REACH:"))
                return true;
            int count;
            int more = need.IndexOf('>');
            if (more > 0)
                return abilities.TryGetValue(need.Substring(0, more), out count)
                    && count > int.Parse(need.Substring(more + 1));
            return abilities.TryGetValue(need, out count) && count > 0;
        }

        static bool HasAll(IEnumerable<string> needs, Reach reach)
        {
            return needs.All(x => Has(x, reach.Abilities, reach.Open));
        }

        /// <summary>Distances from a place to everywhere the player can get to.</summary>
        /// <param name="save">The player's progress.</param>
        /// <param name="from">Where to start.</param>
        /// <param name="lenient">Count barriers that can be opened on the way as open.</param>
        /// <param name="assumeOpen">Barriers to take as open, whatever the save says.</param>
        /// <param name="keepKeys">Do not spend a Simple Key on the way.</param>
        /// <param name="keepShut">Barriers that stay shut in a lenient search.</param>
        public Reach Search(
            ISave save,
            Place from,
            bool lenient,
            IEnumerable<string> assumeOpen = null,
            bool keepKeys = false,
            HashSet<string> keepShut = null
        )
        {
            var reach = new Reach
            {
                Abilities = Abilities.Of(save, keepKeys),
                Open = OpenInSave(save),
                Seconds = new float[Nodes.Length],
                ArrivesBy = new int[Nodes.Length],
            };
            reach.Open.UnionWith(assumeOpen ?? new string[0]);
            foreach (var pair in _waypointOfBarrier)
                if (reach.Open.Contains(pair.Key))
                    reach.Open.Add(pair.Value);

            reach.FromGate = !from.Anywhere && _nodeIndex.ContainsKey(from.GateNode);
            var start = StartsAt(save, from);

            // Reaching one place can open the way to another, so repeat until nothing new opens.
            do Spread(start, reach);
            while (OpenMore(reach, lenient, keepShut));

            // The start turned out to be a dead end (fell past a one-way drop, warped, ...): use every spot in the room.
            if (!from.Anywhere && reach.Count() < 6 && from.Position != null)
                return Search(
                    save,
                    Place.AnywhereIn(from.Scene, from.Position),
                    lenient,
                    assumeOpen,
                    keepKeys,
                    keepShut
                );

            var kept = new Dictionary<string, Reach>();
            reach.Without = barrier =>
            {
                Reach known;
                if (kept.TryGetValue(barrier, out known))
                    return known;
                var shut = new HashSet<string>(keepShut ?? new HashSet<string>()) { barrier };
                return kept[barrier] = Search(save, from, lenient, assumeOpen, keepKeys, shut);
            };
            return reach;
        }

        /// <summary>
        /// The nodes to start from and the seconds to get there: the entrance used, else the bench the player woke up
        /// at. Failing both, every node in the room, though some of them may be behind a gate.
        /// </summary>
        Dictionary<int, float> StartsAt(ISave save, Place from)
        {
            int node;
            if (!from.Anywhere && _nodeIndex.TryGetValue(from.GateNode, out node))
                return new Dictionary<int, float> { { node, 0f } };
            if (!from.Anywhere && _benchIn.TryGetValue(from.Scene ?? "", out node) && save.RestedAt(from.Scene))
                return new Dictionary<int, float> { { node, 0f } };
            return Enumerable
                .Range(0, Nodes.Length)
                .Where(i => _sceneOfNode[i] == from.Scene)
                .ToDictionary(i => i, i => WalkSeconds(from.Position, PositionOf(i)));
        }

        HashSet<string> OpenInSave(ISave save)
        {
            var open = new HashSet<string>();
            foreach (var barrier in _barrierOpen)
                if (IsMet(barrier.Value, save))
                    open.Add(barrier.Key);
            foreach (var waypoint in _waypointDone)
                if (IsMet(waypoint.Value, save))
                    open.Add(waypoint.Key);
            return open;
        }

        /// <summary>Adds what can be done within reach. True when that opened something new.</summary>
        bool OpenMore(Reach reach, bool lenient, HashSet<string> keepShut)
        {
            bool changed = false;
            foreach (var waypoint in _waypoints)
            {
                string name = waypoint.Key;
                if (reach.Open.Contains(name) || _barrierOpen.ContainsKey(name))
                    continue;
                if (!lenient && _onlyFromSave.Contains(name))
                    continue;
                if (waypoint.Value.Any(x => x.Nodes.All(n => reach.Seconds[n] < Unreachable) && HasAll(x.Needs, reach)))
                    changed |= reach.Open.Add(name);
            }
            if (!lenient)
                return changed;
            foreach (var pair in _waypointOfBarrier)
            {
                bool stayShut = keepShut != null && keepShut.Contains(pair.Key);
                if (!reach.Open.Contains(pair.Value) || stayShut || !reach.Open.Add(pair.Key))
                    continue;
                reach.Openable.Add(pair.Key);
                changed = true;
            }
            return changed;
        }

        /// <summary>Dijkstra's algorithm over all edges whose needs are met.</summary>
        void Spread(Dictionary<int, float> start, Reach reach)
        {
            float[] seconds = reach.Seconds;
            for (int i = 0; i < seconds.Length; i++)
            {
                seconds[i] = Unreachable;
                reach.ArrivesBy[i] = -1;
            }
            var met = _needs.Select(x => Has(x, reach.Abilities, reach.Open)).ToArray();
            int noStag = reach.Abilities["CARRY"] > 0 ? _nodeIndex[StagNode] : -1; // the flower breaks on a stag

            var queue = new SortedSet<KeyValuePair<float, int>>(ByDistance.Instance);
            foreach (var node in start)
            {
                seconds[node.Key] = node.Value;
                queue.Add(new KeyValuePair<float, int>(node.Value, node.Key));
            }
            while (queue.Count > 0)
            {
                var nearest = queue.Min;
                queue.Remove(nearest);
                if (nearest.Key > seconds[nearest.Value])
                    continue;
                foreach (int index in _edgesFrom[nearest.Value])
                {
                    var edge = _edges[index];
                    float total = nearest.Key + edge.Seconds;
                    if (total >= seconds[edge.To] || edge.To == noStag || !AllMet(edge.NeedIds, met))
                        continue;
                    seconds[edge.To] = total;
                    reach.ArrivesBy[edge.To] = index;
                    queue.Add(new KeyValuePair<float, int>(total, edge.To));
                }
            }
        }

        static bool AllMet(int[] needIds, bool[] met)
        {
            foreach (int id in needIds)
                if (!met[id])
                    return false;
            return true;
        }

        class ByDistance : IComparer<KeyValuePair<float, int>>
        {
            public static readonly ByDistance Instance = new ByDistance();

            public int Compare(KeyValuePair<float, int> x, KeyValuePair<float, int> y)
            {
                int order = x.Key.CompareTo(y.Key);
                return order != 0 ? order : x.Value.CompareTo(y.Value);
            }
        }
    }
}
