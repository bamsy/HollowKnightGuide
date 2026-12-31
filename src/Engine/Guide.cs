using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace HollowGuide
{
    /// <summary>
    /// The route and the map of the kingdom, loaded from guide.json. Given a save and a place, it says what to do next
    /// and how to get there. docs/how-it-works.md explains the data and the rules.
    ///
    /// The class is spread over several files:
    ///   Guide.cs            the data, and conditions
    ///   Guide.Load.cs       reading guide.json
    ///   Guide.Search.cs     how far everything is from a place
    ///   Guide.Route.cs      the way to one step
    ///   Guide.Choose.cs     which step comes next
    ///   Guide.Geo.cs        selling and earning when a purchase is too dear
    ///   Guide.Stops.cs      benches before bosses, and lifeblood for the blue door
    ///   Guide.Inspect.cs    what the tests look at
    /// </summary>
    public partial class Guide
    {
        /// <summary>The node all stag stations are connected to.</summary>
        public const string StagNode = "Can_Stag";

        const float Unreachable = float.MaxValue;

        /// <summary>A connection between two nodes: what it needs, and the seconds it takes.</summary>
        class Edge
        {
            public int From;
            public int To;
            public float Seconds;
            public string[] Needs;
            public int[] NeedIds; // the same, as numbers, see NeedId
            public bool BetweenRooms;
        }

        /// <summary>One way to get a waypoint: be able to reach all these nodes and have all these needs.</summary>
        class WaypointWay
        {
            public int[] Nodes;
            public string[] Needs;
        }

        /// <summary>What stands between the entrances of a room while it is still shut.</summary>
        class RoomObstacles
        {
            public Obstacle[] Items;

            /// <summary>From node, to node: the obstacles to open, as one or more choices.</summary>
            public Dictionary<string, Dictionary<string, int[][]>> Between;
        }

        /// <summary>A fight that shuts a way.</summary>
        class Foe
        {
            public string Name;
            public string Scene;
            public JArray Done;

            /// <summary>
            /// Set for a place you can drop into freely, but only leave by winning once you have this.
            /// </summary>
            public string TrapsAfter;
        }

        // ---------- the route ----------
        public readonly List<Step> Steps = new List<Step>();
        readonly List<Farm> _farms = new List<Farm>();
        Step _lemm;
        int _firstEnding;

        // ---------- the map: entrances ("Town[left1]") and named spots, and the ways between them ----------
        public string[] Nodes { get; private set; }
        string[] _sceneOfNode;

        /// <summary>Room -> the node of its bench.</summary>
        readonly Dictionary<string, int> _benchIn = new Dictionary<string, int>();
        readonly Dictionary<string, int> _nodeIndex = new Dictionary<string, int>();
        readonly List<Edge> _edges = new List<Edge>();
        List<int>[] _edgesFrom;

        /// <summary>Where a node is in its room.</summary>
        public readonly Dictionary<string, float[]> Positions = new Dictionary<string, float[]>();

        /// <summary>Stag bells, lifts and trams: node, then room, then where the player uses it.</summary>
        public readonly Dictionary<string, Dictionary<string, float[]>> TravelSpots =
            new Dictionary<string, Dictionary<string, float[]>>();

        // ---------- waypoints: things that are true once and for all, such as "Defeated_Gruz_Mother" ----------
        readonly Dictionary<string, List<WaypointWay>> _waypoints = new Dictionary<string, List<WaypointWay>>();

        /// <summary>How the save shows that a waypoint has been reached.</summary>
        readonly Dictionary<string, JArray> _waypointDone = new Dictionary<string, JArray>();

        /// <summary>The same for single levers, walls and gates (their names start with "RMC-").</summary>
        readonly Dictionary<string, JArray> _barrierOpen = new Dictionary<string, JArray>();

        /// <summary>Barrier to the waypoint that stands for the same thing.</summary>
        readonly Dictionary<string, string> _waypointOfBarrier = new Dictionary<string, string>();

        /// <summary>Opened from another room: only trust the save, not "the player could do it".</summary>
        readonly HashSet<string> _onlyFromSave = new HashSet<string>();

        // ---------- what the player has to be told on the way ----------
        readonly Dictionary<string, Foe> _foes = new Dictionary<string, Foe>();
        readonly Dictionary<string, Obstacle> _diveFloors = new Dictionary<string, Obstacle>();
        readonly Dictionary<string, RoomObstacles> _roomObstacles = new Dictionary<string, RoomObstacles>();
        Dictionary<string, string> _exitHints;

        // ---------- rooms ----------
        /// <summary>Room to the area it belongs to, such as "Greenpath".</summary>
        Dictionary<string, string> Areas { get; set; }

        /// <summary>Rooms without a place on the map, to the room that stands in for them.</summary>
        public Dictionary<string, string> DrawnAs { get; private set; }

        /// <summary>Width and height of each room.</summary>
        public Dictionary<string, float[]> RoomSizes { get; private set; }

        /// <summary>Geo rocks in each room: the location's name and when it is used up.</summary>
        public readonly Dictionary<string, List<KeyValuePair<string, JArray>>> GeoRocks =
            new Dictionary<string, List<KeyValuePair<string, JArray>>>();
        JObject _roomMaps;
        RoomMap _lastRoomMap;
        string _lastRoomMapScene;

        // ---------- names ----------
        /// <summary>The room of a node: "Town" for "Town[left1]".</summary>
        public static string SceneOf(string node)
        {
            int bracket = node.IndexOf('[');
            return bracket < 0 ? node : node.Substring(0, bracket);
        }

        /// <summary>The entrance of a node: "left1" for "Town[left1]", null for a spot without one.</summary>
        public static string GateOf(string node)
        {
            int bracket = node.IndexOf('[');
            return bracket < 0 ? null : node.Substring(bracket + 1).TrimEnd(']');
        }

        /// <summary>The area a room belongs to, or null.</summary>
        public string AreaOf(string scene)
        {
            string area;
            return Areas.TryGetValue(scene ?? "", out area) ? area : null;
        }

        float[] PositionOf(int node)
        {
            float[] position;
            return Positions.TryGetValue(Nodes[node], out position) ? position : null;
        }

        // ---------- conditions ----------
        /// <summary>Conditions are lists that start with their kind, such as ["pd", "hasDash", 1].</summary>
        public bool IsMet(JArray condition, ISave save)
        {
            if (condition == null)
                return true;
            Func<int, string> text = i => (string)condition[i];
            switch (text(0))
            {
                case "pd":
                    return save.Value(text(1)) >= (int)condition[2];
                case "off":
                    return save.Value(text(1)) == 0;
                case "in":
                    return save.ListHas(text(1), text(2));
                case "sd":
                    return save.SceneFlag(text(1), text(2));
                case "loc":
                    return save.Tracked(text(1)) == true || IsMet((JArray)condition[2], save);
                case "any":
                    return condition[1].Any(x => IsMet((JArray)x, save));
                case "all":
                    return condition[1].All(x => IsMet((JArray)x, save));
                case "door":
                    return save.PantheonDoor((int)condition[1], text(2));
                case "flower":
                    return save.CarriesFlower();
                case "statues":
                    return save.StatuesBeaten((int)condition[1]);
                default:
                    return false; // "manual": only the mark-done key completes it
            }
        }

        public bool IsDone(Step step, ISave save, HashSet<string> marked)
        {
            return marked.Contains(step.Id) || IsMet(step.Done, save);
        }

        /// <summary>Whether the player can leave this step out and still get 112%.</summary>
        public bool IsOptional(Step step, ISave save)
        {
            return step.OptionalIf != null && IsMet(step.OptionalIf, save);
        }

        public int DoneCount(ISave save, HashSet<string> marked)
        {
            return Steps.Count(x => IsDone(x, save, marked));
        }

        /// <summary>The walkable map of a room, or null when there is none.</summary>
        public RoomMap MapOf(string scene)
        {
            if (scene == _lastRoomMapScene)
                return _lastRoomMap;
            var data = _roomMaps == null ? null : _roomMaps[scene] as JArray;
            _lastRoomMapScene = scene;
            _lastRoomMap = data == null ? null : ReadRoomMap(data);
            return _lastRoomMap;
        }
    }
}
