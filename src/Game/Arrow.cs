using System.Collections.Generic;
using UnityEngine;

namespace HollowGuide
{
    /// <summary>The arrow next to the knight, and the dots along the way through the room.</summary>
    class Arrow
    {
        // Distances in the room, in the game's units (the knight is about 1.3 tall)
        const float DotGap = 1.6f;
        const float DotSpeed = 2.5f;
        const float FirstDotAt = 1.4f;
        const float LastDotAt = 90f;
        const float TurnReached = 2.5f;
        const float CloseToTarget = 9f;

        static readonly Color GoalInRoom = new Color(0.5f, 1f, 0.75f, 0.95f);
        static readonly Color ToExit = Faded(Textures.Gold, 0.95f);
        static readonly Color DotShadow = new Color(0, 0, 0, 0.55f);

        readonly Navigator _navigator;
        readonly RoomPath _path;
        readonly Texture2D _arrow = Textures.Arrow(96);
        readonly Texture2D _dot = Textures.Dot(32);

        public Arrow(Navigator navigator, RoomPath path)
        {
            _navigator = navigator;
            _path = path;
        }

        static Color Faded(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        /// <summary>Call this from OnGUI.</summary>
        public void Draw()
        {
            var camera = Camera.main;
            if (camera == null || _navigator.Leg == null || !_navigator.Target.HasValue)
                return;
            float scale = Screen.height / 1080f;
            var hero = HeroController.instance.transform.position;
            var target = _navigator.Target.Value;
            target.z = hero.z;

            Vector3? turn = null;
            var path = HollowGuideMod.Settings.ShowWay ? _path.Find() : null;
            if (path != null)
            {
                DrawDots(path, camera, hero.z, scale);
                turn = NextTurn(path, hero);
            }
            DrawArrow(camera, hero, turn ?? target, turn.HasValue, scale);
        }

        void DrawArrow(Camera camera, Vector3 hero, Vector3 target, bool isTurn, float scale)
        {
            float bob = Mathf.Sin(Time.unscaledTime * 4f) * 7f * scale;
            Vector2 way = target - hero;
            var targetOnScreen = camera.WorldToScreenPoint(target);
            Vector2 center;
            float angle;
            if (!isTurn && way.magnitude < CloseToTarget && IsVisible(targetOnScreen, 40 * scale))
            {
                // Close: hover above the spot and point down at it.
                center = new Vector2(targetOnScreen.x, Screen.height - targetOnScreen.y - 70 * scale + bob);
                angle = 180f;
            }
            else
            {
                var heroOnScreen = camera.WorldToScreenPoint(hero);
                var direction = way.normalized;
                center =
                    new Vector2(heroOnScreen.x, Screen.height - heroOnScreen.y)
                    + new Vector2(direction.x, -direction.y) * (150 * scale + bob);
                // Next to the edge of the screen, the arrow comes closer to the knight.
                float margin = 45 * scale;
                center.x = Mathf.Clamp(center.x, margin, Screen.width - margin);
                center.y = Mathf.Clamp(center.y, margin, Screen.height - margin);
                angle = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
            }

            var oldColor = GUI.color;
            var oldMatrix = GUI.matrix;
            GUI.color = _navigator.Leg.ExitNode == null ? GoalInRoom : ToExit;
            GUIUtility.RotateAroundPivot(angle, center);
            GUI.DrawTexture(Centered(center, 64 * scale), _arrow);
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
        }

        /// <summary>Dots that run along the way, as far as the screen shows it.</summary>
        void DrawDots(List<RoomMap.Point> path, Camera camera, float z, float scale)
        {
            var oldColor = GUI.color;
            float size = 13 * scale;
            float walked = 0;
            float next = FirstDotAt + Time.unscaledTime * DotSpeed % DotGap;
            for (int i = 1; i < path.Count && walked < LastDotAt; i++)
            {
                RoomMap.Point from = path[i - 1],
                    to = path[i];
                float length = from.DistanceTo(to);
                for (; next < walked + length; next += DotGap)
                {
                    float part = (next - walked) / length;
                    var spot = new Vector3(from.X + (to.X - from.X) * part, from.Y + (to.Y - from.Y) * part, z);
                    var onScreen = camera.WorldToScreenPoint(spot);
                    if (!IsVisible(onScreen, 0))
                        continue;
                    var center = new Vector2(onScreen.x, Screen.height - onScreen.y);
                    GUI.color = DotShadow;
                    GUI.DrawTexture(Centered(center, size * 1.4f), _dot);
                    GUI.color = ToExit;
                    GUI.DrawTexture(Centered(center, size), _dot);
                }
                walked += length;
            }
            GUI.color = oldColor;
        }

        /// <summary>The next turn to head for, or null on the last stretch.</summary>
        static Vector3? NextTurn(List<RoomMap.Point> path, Vector3 hero)
        {
            for (int i = 1; i < path.Count - 1; i++)
                if (new Vector2(path[i].X - hero.x, path[i].Y - hero.y).magnitude > TurnReached)
                    return new Vector3(path[i].X, path[i].Y, hero.z);
            return null;
        }

        static bool IsVisible(Vector3 onScreen, float margin)
        {
            return onScreen.x >= margin
                && onScreen.y >= margin
                && onScreen.x <= Screen.width - margin
                && onScreen.y <= Screen.height - margin;
        }

        static Rect Centered(Vector2 center, float size)
        {
            return new Rect(center.x - size / 2, center.y - size / 2, size, size);
        }
    }
}
