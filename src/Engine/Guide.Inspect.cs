using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace HollowGuide
{
    // Looking at the data and at intermediate results. Only the tests in tools/sim use this.
    public partial class Guide
    {
        /// <summary>Every room that has a walkable map.</summary>
        public IEnumerable<string> MappedRooms
        {
            get { return _roomMaps.Properties().Select(x => x.Name); }
        }

        /// <summary>What one round brings in the room of an EarnGeo stop.</summary>
        public int GeoPerRound(string scene)
        {
            return _farms.Where(x => x.Step.Scene == scene).Select(x => x.Geo).FirstOrDefault();
        }

        /// <summary>Whether this approach needs a boss or arena that has to be beaten first.</summary>
        public static bool NeedsFight(Approach approach)
        {
            return approach.Needs.Any(x => x.StartsWith("WP:Defeated_"));
        }

        /// <summary>The ways that lead out of the reachable area, and what each of them needs.</summary>
        public IEnumerable<string> WaysOut(Reach reach)
        {
            return _edges
                .Where(x => reach.Seconds[x.From] < Unreachable && reach.Seconds[x.To] == Unreachable)
                .Select(x =>
                {
                    var missing = x.Needs.Where(need => !Has(need, reach.Abilities, reach.Open));
                    return $"{Nodes[x.From]} -> {Nodes[x.To]} needs {string.Join(",", missing.ToArray())}";
                });
        }

        /// <summary>
        /// Whether the player can get from one node to another as things stand, without leaving the room.
        /// </summary>
        public bool ConnectedInRoom(string from, string to, ISave save)
        {
            var reach = Search(save, Place.AtNode(from), false);
            var seen = new HashSet<int> { _nodeIndex[from] };
            var todo = new Queue<int>(seen);
            while (todo.Count > 0)
                foreach (var edge in _edgesFrom[todo.Dequeue()].Select(i => _edges[i]))
                {
                    bool stays = !edge.BetweenRooms && _sceneOfNode[edge.To] == SceneOf(from);
                    if (stays && HasAll(edge.Needs, reach) && seen.Add(edge.To))
                        todo.Enqueue(edge.To);
                }
            return seen.Contains(_nodeIndex[to]);
        }

        /// <summary>What the game remembers about the arenas in a room once they are beaten.</summary>
        public IEnumerable<JArray> ArenaFlags(string scene)
        {
            return _barrierOpen
                .Where(x => x.Key.StartsWith("RMC-Defeated_"))
                .Select(x => x.Value)
                .Where(x => (string)x[0] == "sd" && (string)x[1] == scene);
        }
    }
}
