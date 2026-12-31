using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace HollowGuide
{
    // Reading guide.json. tools/route/write_guide.py writes it, and docs/how-it-works.md describes each part.
    public partial class Guide
    {
        const float SecondsToBell = 3f;
        const float SecondsOnStag = 10f;
        const float SecondsBetweenRooms = 2.5f;

        public Guide(string json)
        {
            var data = JObject.Parse(json);
            LoadMap(data);
            LoadWaypoints(data);
            LoadObstacles(data);
            LoadRooms(data);
            foreach (JObject step in data["steps"])
                Steps.Add(ReadStep(step));
            foreach (var bench in Steps.Where(x => x.IsBench && _nodeIndex.ContainsKey(x.Id)))
                _benchIn[bench.Scene] = _nodeIndex[bench.Id];
            foreach (JObject farm in data["farms"])
                _farms.Add(ReadFarm(farm));
            _lemm = Steps.FirstOrDefault(x => x.Id == "lemm1");
            _firstEnding = Steps.FindIndex(x => x.Id == "ending1");
        }

        void LoadMap(JObject data)
        {
            Nodes = data["nodes"].ToObject<string[]>();
            for (int i = 0; i < Nodes.Length; i++)
                _nodeIndex[Nodes[i]] = i;
            _sceneOfNode = Nodes.Select(SceneOf).ToArray();
            foreach (var node in Entries(data, "pos"))
                Positions[node.Name] = node.Value.ToObject<float[]>();
            foreach (var spot in Entries(data, "special"))
                TravelSpots[spot.Name] = spot.Value.ToObject<Dictionary<string, float[]>>();

            foreach (JArray edge in data["edges"])
            {
                int from = _nodeIndex[(string)edge[0]],
                    to = _nodeIndex[(string)edge[1]];
                float seconds =
                    Nodes[from] == StagNode ? SecondsOnStag
                    : Nodes[to] == StagNode ? SecondsToBell
                    : WalkSeconds(PositionOf(from), PositionOf(to));
                AddEdge(from, to, seconds, edge[2].ToObject<string[]>(), false);
            }
            foreach (JArray edge in data["cross"])
            {
                var needs = edge.Count > 2 ? edge[2].ToObject<string[]>() : new string[0];
                AddEdge(_nodeIndex[(string)edge[0]], _nodeIndex[(string)edge[1]], SecondsBetweenRooms, needs, true);
            }

            _edgesFrom = Nodes.Select(_ => new List<int>()).ToArray();
            for (int i = 0; i < _edges.Count; i++)
                _edgesFrom[_edges[i].From].Add(i);
        }

        void AddEdge(int from, int to, float seconds, string[] needs, bool betweenRooms)
        {
            _edges.Add(
                new Edge
                {
                    From = from,
                    To = to,
                    Seconds = seconds,
                    Needs = needs,
                    NeedIds = needs.Select(NeedId).ToArray(),
                    BetweenRooms = betweenRooms,
                }
            );
        }

        void LoadWaypoints(JObject data)
        {
            foreach (var waypoint in Entries(data, "wps"))
                _waypoints[waypoint.Name] = waypoint
                    .Value.Select(way => new WaypointWay
                    {
                        Nodes = NodeIndexes(way[0]),
                        Needs = way[1].ToObject<string[]>(),
                    })
                    .ToList();
            foreach (var barrier in Entries(data, "alias"))
                _waypointOfBarrier[barrier.Name] = (string)barrier.Value;
            foreach (var waypoint in Entries(data, "known"))
                _waypointDone[waypoint.Name] = (JArray)waypoint.Value;
            foreach (var barrier in Entries(data, "rmc"))
                _barrierOpen[barrier.Name] = (JArray)barrier.Value;
            _onlyFromSave.UnionWith(data["strict"].ToObject<string[]>());
        }

        void LoadObstacles(JObject data)
        {
            foreach (var foe in Entries(data, "foes"))
                _foes["WP:" + foe.Name] = new Foe
                {
                    Name = (string)foe.Value["name"],
                    Scene = (string)foe.Value["scene"],
                    Done = (JArray)foe.Value["done"],
                    TrapsAfter = (string)foe.Value["exitAfter"],
                };
            foreach (var floor in Entries(data, "floors"))
                _diveFloors[floor.Name] = ReadObstacle(floor.Value, (string)floor.Value["scene"]);
            foreach (var room in Entries(data, "blocks"))
                _roomObstacles[room.Name] = new RoomObstacles
                {
                    Items = room.Value["items"].Select(x => ReadObstacle(x, room.Name)).ToArray(),
                    Between = room.Value["ways"].ToObject<Dictionary<string, Dictionary<string, int[][]>>>(),
                };
            _exitHints = data["how"].ToObject<Dictionary<string, string>>();
        }

        void LoadRooms(JObject data)
        {
            Areas = data["area"].ToObject<Dictionary<string, string>>();
            DrawnAs = data["mapped"].ToObject<Dictionary<string, string>>();
            RoomSizes = data["tile"].ToObject<Dictionary<string, float[]>>();
            foreach (var room in Entries(data, "rocks"))
                GeoRocks[room.Name] = room
                    .Value.Select(x => new KeyValuePair<string, JArray>((string)x[0], (JArray)x[1]))
                    .ToList();
            _roomMaps = data["ways"] as JObject;
        }

        Step ReadStep(JObject data)
        {
            var step = ReadWayToDoStep(data);
            step.Id = (string)data["id"];
            step.Chapter = (string)data["ch"];
            step.Done = data["done"] as JArray;
            step.Held = data["held"] as JArray;
            step.Milestone = data["ms"] != null;
            step.Side = data["side"] != null;
            step.OptionalIf = data["optional"] as JArray;
            step.OpensMap = data["key"] != null;
            step.Gear = data["gear"] != null;
            step.Boss = data["boss"] != null;
            step.Unlock = data["unlock"] != null;
            var alternative = data["alt"] as JObject;
            if (alternative != null)
            {
                step.AlternativeIf = (JArray)alternative["if_"];
                step.Alternative = ReadWayToDoStep(alternative);
            }
            return step;
        }

        /// <summary>The part of a step that its alternative replaces.</summary>
        Step ReadWayToDoStep(JObject data)
        {
            return new Step
            {
                Text = (string)data["text"],
                Hint = (string)data["hint"],
                Scene = (string)data["scene"],
                Position = ReadPosition(data["pos"]),
                When = data["when"] as JArray,
                Price = (int?)data["price"] ?? 0,
                Approaches = data["at"]
                    .Select(x => new Approach { Nodes = NodeIndexes(x[0]), Needs = x[1].ToObject<string[]>() })
                    .ToList(),
            };
        }

        Farm ReadFarm(JObject data)
        {
            string scene = (string)data["scene"];
            var anywhereInRoom = Enumerable
                .Range(0, Nodes.Length)
                .Where(i => _sceneOfNode[i] == scene && Positions.ContainsKey(Nodes[i]))
                .Select(i => new Approach { Nodes = new[] { i }, Needs = new string[0] });
            return new Farm
            {
                Step = new Step
                {
                    Id = "earn " + scene,
                    Scene = scene,
                    Text = "Earn geo",
                    Approaches = anywhereInRoom.ToList(),
                },
                Geo = (int)data["geo"],
                GeoOnReturn = (int)data["again"],
                Seconds = (float)data["secs"],
                Advice = (string)data["how"],
            };
        }

        static Obstacle ReadObstacle(JToken data, string scene)
        {
            return new Obstacle
            {
                Scene = scene,
                Text = (string)data["text"],
                Position = ReadPosition(data["pos"]),
                Done = (JArray)data["done"],
            };
        }

        static RoomMap ReadRoomMap(JArray data)
        {
            var openings = data[3]
                .Select(x => new Opening
                {
                    From = (OpensFrom)Enum.Parse(typeof(OpensFrom), (string)x[0], true),
                    Probe = x[1].ToObject<float[]>(),
                    Passages = x[2].ToObject<int[]>(),
                });
            return new RoomMap((int)data[0], (int)data[1], (string)data[2], openings.ToList());
        }

        static float[] ReadPosition(JToken data)
        {
            return data is JArray ? data.ToObject<float[]>() : null;
        }

        static IEnumerable<JProperty> Entries(JObject data, string name)
        {
            return ((JObject)data[name]).Properties();
        }

        int[] NodeIndexes(JToken names)
        {
            return names.Select(x => _nodeIndex[(string)x]).ToArray();
        }

        /// <summary>A rough walking time between two spots in a room. Without positions, an average one.</summary>
        static float WalkSeconds(float[] a, float[] b)
        {
            return a == null || b == null ? 4f : 0.4f + (Math.Abs(a[0] - b[0]) + Math.Abs(a[1] - b[1])) / 8.3f;
        }
    }
}
