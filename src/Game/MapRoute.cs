using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HollowGuide
{
    /// <summary>The numbered stops on the map and the trails between them.</summary>
    class MapRoute
    {
        const float DrawnAbove = -2.2f; // in front of the rooms
        static readonly Color CurrentStop = new Color(0.4f, 1f, 0.7f);
        static readonly Color LaterStop = new Color(0.62f, 0.8f, 1f);
        static readonly Color NumberColor = new Color(0.05f, 0.06f, 0.12f);

        readonly Navigator _navigator;
        readonly Sprite _dot = Textures.ToSprite(Textures.Dot(32));
        readonly Sprite _arrow = Textures.ToSprite(Textures.Arrow(96));

        readonly List<GameObject> _marks = new List<GameObject>();
        string _drawnFor;

        // The open map: its object, its rooms by name, and the game's own compass to copy the layer from. Without that
        // the marks end up behind the rooms.
        GameObject _map;
        Dictionary<string, Transform> _rooms;
        Renderer _compass;
        readonly List<Vector3> _stops = new List<Vector3>();

        public MapRoute(Navigator navigator)
        {
            _navigator = navigator;
        }

        static Guide Guide
        {
            get { return HollowGuideMod.Guide; }
        }

        /// <summary>Call this every frame while the player is in a room.</summary>
        public void Update()
        {
            try
            {
                int areas = InGame.VisibleMapAreas();
                var leg = _navigator.Leg;
                if (areas == 0 || leg == null)
                {
                    _drawnFor = null;
                    Clear();
                    return;
                }
                string key = leg.Step.Id + leg.StopAt?.Id + _navigator.Scene + areas;
                if (key != _drawnFor)
                {
                    _drawnFor = key;
                    Clear();
                    Draw(leg);
                }
                PulseCurrentStop();
            }
            catch (Exception e)
            {
                HollowGuideMod.Instance.LogError(e);
            }
        }

        void Clear()
        {
            foreach (var mark in _marks)
                if (mark != null)
                    UnityEngine.Object.Destroy(mark);
            _marks.Clear();
            _stops.Clear();
        }

        /// <summary>The current stop is drawn last, so it is the last mark.</summary>
        void PulseCurrentStop()
        {
            var mark = _marks.LastOrDefault();
            if (mark != null)
                mark.transform.localScale = Vector3.one * 0.9f * (1f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f));
        }

        void Draw(Leg current)
        {
            _map = GameManager.instance.gameMap;
            _rooms = VisibleRooms(_map);
            var compass = _map.GetComponent<GameMap>().compassIcon;
            _compass = compass == null ? null : compass.GetComponentInChildren<Renderer>(true);

            int more = Mathf.Clamp(HollowGuideMod.Settings.MapStops - 1, 0, 30);
            var later = _navigator.Upcoming(more);
            for (int i = later.Count - 1; i >= 0; i--)
                DrawLeg(later[i], i + 2);
            DrawLeg(current, 1);
        }

        static Dictionary<string, Transform> VisibleRooms(GameObject map)
        {
            var rooms = new Dictionary<string, Transform>();
            foreach (Transform area in map.transform)
            {
                if (!area.gameObject.activeSelf)
                    continue;
                foreach (Transform room in area)
                    if (!rooms.ContainsKey(room.name))
                        rooms[room.name] = room;
            }
            return rooms;
        }

        void DrawLeg(Leg leg, int number)
        {
            bool isCurrent = number == 1;
            var stop = OnMap(leg.Destination.Scene, leg.Destination.Position);
            DrawTrail(leg, stop, isCurrent, number);
            if (stop.HasValue)
                DrawStop(stop.Value, number, isCurrent);
        }

        // ---------- trails ----------
        void DrawTrail(Leg leg, Vector3? stop, bool isCurrent, int number)
        {
            var points = new List<Vector3>();
            foreach (string node in leg.Path)
            {
                float[] position;
                Guide.Positions.TryGetValue(node, out position);
                var point = OnMap(Guide.SceneOf(node), position);
                if (point.HasValue && (points.Count == 0 || (points.Last() - point.Value).magnitude > 0.08f))
                    points.Add(point.Value);
            }
            if (stop.HasValue && leg.Path.Count > 0)
                points.Add(stop.Value);

            var color = LaterStop;
            color.a = Mathf.Lerp(0.75f, 0.35f, number / 12f);
            if (isCurrent)
                color = Textures.Gold;
            float gap = isCurrent ? 0.28f : 0.36f;
            float size = isCurrent ? 1f : 0.75f;
            int count = 0;
            for (int i = 1; i < points.Count; i++)
            {
                var way = points[i] - points[i - 1];
                if (way.magnitude < 0.01f || way.magnitude > 12f)
                    continue; // very long hops are stags and trams
                for (float at = 0; at < way.magnitude; at += gap, count++)
                {
                    var spot = points[i - 1] + way * (at / way.magnitude);
                    if (count % 4 != 3)
                    {
                        AddMark(_dot, spot, color, 0.35f * size);
                        continue;
                    }
                    var arrow = AddMark(_arrow, spot, color, 0.32f * size);
                    float angle = Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90f;
                    arrow.transform.localEulerAngles = new Vector3(0, 0, angle);
                }
            }
        }

        // ---------- stops ----------
        void DrawStop(Vector3 spot, int number, bool isCurrent)
        {
            while (_stops.Any(x => ((Vector2)(x - spot)).magnitude < 0.22f))
                spot += new Vector3(0.26f, 0, 0); // same spot: sit side by side
            _stops.Add(spot);
            spot.z -= 0.05f;
            AddNumber(spot + new Vector3(0, 0, -0.05f), number);
            AddMark(_dot, spot, isCurrent ? CurrentStop : LaterStop, isCurrent ? 0.9f : 0.75f);
        }

        void AddNumber(Vector3 spot, int number)
        {
            var font = Textures.GameFont();
            if (font == null)
                return;
            var mark = NewMark("HollowGuide number", spot, 0.05f);
            var text = mark.AddComponent<TextMesh>();
            text.font = font;
            text.fontSize = 48;
            text.characterSize = 0.7f;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.color = NumberColor;
            text.text = number.ToString();
            var renderer = mark.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = font.material;
            CopyLayer(renderer, 7);
        }

        GameObject AddMark(Sprite sprite, Vector3 spot, Color color, float size)
        {
            var mark = NewMark("HollowGuide mark", spot, size);
            var renderer = mark.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            CopyLayer(renderer, 5);
            return mark;
        }

        GameObject NewMark(string name, Vector3 spot, float size)
        {
            var mark = new GameObject(name) { layer = _compass != null ? _compass.gameObject.layer : _map.layer };
            mark.transform.SetParent(_map.transform, false);
            mark.transform.localPosition = spot;
            mark.transform.localScale = Vector3.one * size;
            _marks.Add(mark);
            return mark;
        }

        void CopyLayer(Renderer renderer, int above)
        {
            if (_compass == null)
                return;
            renderer.sortingLayerID = _compass.sortingLayerID;
            renderer.sortingOrder = _compass.sortingOrder + above;
        }

        // ---------- from the world to the map ----------
        /// <summary>Where a spot in a room is on the map, or null when that room is not on it.</summary>
        Vector3? OnMap(string scene, float[] position)
        {
            if (scene == null)
                return null;
            Transform room;
            var inRoom = Vector3.zero;
            if (_rooms.TryGetValue(scene, out room))
                inRoom = InRoomSprite(room, scene, position);
            else
            {
                // Houses and the like are not drawn: use the middle of the room that stands in for them.
                string drawnAs;
                if (!Guide.DrawnAs.TryGetValue(scene, out drawnAs) || !_rooms.TryGetValue(drawnAs, out room))
                    return null;
            }
            var spot = _map.transform.InverseTransformPoint(room.TransformPoint(inRoom));
            spot.z = DrawnAbove;
            return spot;
        }

        static Vector3 InRoomSprite(Transform room, string scene, float[] position)
        {
            float[] size;
            var renderer = room.GetComponent<SpriteRenderer>();
            if (position == null || renderer == null || renderer.sprite == null)
                return Vector3.zero;
            if (!Guide.RoomSizes.TryGetValue(scene, out size))
                return Vector3.zero;
            var bounds = renderer.sprite.bounds;
            float x = position[0] / size[0] - 0.5f,
                y = position[1] / size[1] - 0.5f;
            return bounds.center + new Vector3(x * bounds.size.x, y * bounds.size.y, 0);
        }
    }
}
