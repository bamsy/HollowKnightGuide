using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowGuide
{
    /// <summary>The way through the current room from the knight to the target.</summary>
    class RoomPath
    {
        const float FindEvery = 0.1f;
        const float LookAtOpeningsEvery = 1f;
        const float PauseAfterError = 30f;
        const int TerrainLayer = 1 << 8;

        static readonly RaycastHit2D[] Hits = new RaycastHit2D[8];

        readonly Navigator _navigator;
        List<RoomMap.Point> _path;
        float _nextFind;
        float _nextLook;
        string _scene;

        public RoomPath(Navigator navigator)
        {
            _navigator = navigator;
        }

        /// <summary>
        /// Whether the way leads through something that does not open from the knight's side, because there is no other.
        /// </summary>
        public bool IsShutOff { get; private set; }

        /// <summary>The turning points, starting at the knight. Null when no way is known.</summary>
        public List<RoomMap.Point> Find()
        {
            float now = Time.unscaledTime;
            if (now < _nextFind)
                return _path;
            _nextFind = now + FindEvery;
            _path = null;
            IsShutOff = false;
            try
            {
                _path = Search(now);
            }
            catch (Exception e)
            {
                _nextFind = now + PauseAfterError;
                HollowGuideMod.Instance.LogError(e);
            }
            return _path;
        }

        /// <summary>The same, without waiting for the next regular search.</summary>
        public List<RoomMap.Point> FindNow()
        {
            _nextFind = 0;
            return Find();
        }

        List<RoomMap.Point> Search(float now)
        {
            if (_navigator.Leg == null || !_navigator.Target.HasValue || _navigator.Scene == null)
                return null;
            var map = HollowGuideMod.Guide.MapOf(_navigator.Scene);
            if (map == null)
                return null;
            if (_scene != _navigator.Scene || now > _nextLook)
            {
                _scene = _navigator.Scene;
                _nextLook = now + LookAtOpeningsEvery;
                map.UpdateOpenings(IsBlocked);
            }
            var player = PlayerData.instance;
            var target = _navigator.Target.Value;
            var moves = new Moves
            {
                Climb = player.hasWalljump || player.hasDoubleJump,
                Swim = player.hasAcidArmour,
                Dive = player.quakeLevel > 0,
            };
            if (!map.SetGoal(target.x, target.y, moves))
                return null;
            var hero = HeroController.instance.transform.position;
            IsShutOff = map.IsShutOff(hero.x, hero.y);
            return map.PathFrom(hero.x, hero.y);
        }

        static bool IsBlocked(float x1, float y1, float x2, float y2)
        {
            int count = Physics2D.LinecastNonAlloc(new Vector2(x1, y1), new Vector2(x2, y2), Hits, TerrainLayer);
            for (int i = 0; i < count; i++)
                if (Hits[i].collider != null && !Hits[i].collider.isTrigger)
                    return true;
            return false;
        }
    }
}
