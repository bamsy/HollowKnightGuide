using System.Linq;
using System.Reflection;
using GlobalEnums;
using UnityEngine;

namespace HollowGuide
{
    /// <summary>Questions about what the player sees right now.</summary>
    static class InGame
    {
        /// <summary>In control of the knight in a normal room, as opposed to menus, cutscenes and loading.</summary>
        public static bool IsPlaying()
        {
            var game = GameManager.instance;
            return game != null
                && HeroController.instance != null
                && PlayerData.instance != null
                && game.gameState == GameState.PLAYING
                && !game.IsNonGameplayScene();
        }

        public static bool LastUsedController()
        {
            return InputHandler.Instance != null
                && InputHandler.Instance.lastActiveController == InControl.BindingSourceType.DeviceBindingSource;
        }

        // ---------- the map ----------
        static GameMap _map;

        public static bool MapIsOpen()
        {
            return VisibleMapAreas() != 0;
        }

        /// <summary>
        /// One bit for each area the open map shows, 0 while it is closed. The game never switches the map object
        /// itself off, only the areas inside it.
        /// </summary>
        public static int VisibleMapAreas()
        {
            var mapObject = GameManager.instance.gameMap;
            if (mapObject == null || !mapObject.activeInHierarchy)
                return 0;
            if (_map == null || _map.gameObject != mapObject)
                _map = mapObject.GetComponent<GameMap>();
            if (_map == null)
                return 0;
            var areas = new[]
            {
                _map.areaAncientBasin,
                _map.areaCity,
                _map.areaCliffs,
                _map.areaCrossroads,
                _map.areaCrystalPeak,
                _map.areaDeepnest,
                _map.areaFogCanyon,
                _map.areaFungalWastes,
                _map.areaGreenpath,
                _map.areaKingdomsEdge,
                _map.areaQueensGardens,
                _map.areaRestingGrounds,
                _map.areaDirtmouth,
                _map.areaWaterways,
            };
            int bits = 0;
            for (int i = 0; i < areas.Length; i++)
                if (areas[i] != null && areas[i].activeInHierarchy)
                    bits |= 1 << i;
            return bits;
        }
    }

    /// <summary>
    /// Notices when somebody is talking, or a shop or question is open, so the guide can stay out of the way.
    /// </summary>
    class ConversationWatch
    {
        /// <summary>Losing control for longer than this means a shop or a question.</summary>
        const float ShopAfterSeconds = 1.2f;

        static readonly FieldInfo BoxHidden = typeof(DialogueBox).GetField(
            "hidden",
            BindingFlags.NonPublic | BindingFlags.Instance
        );

        DialogueBox[] _boxes;
        float _controlLostAt;

        /// <summary>Call this every frame while the player is in a room.</summary>
        public bool IsBusy()
        {
            var hero = HeroController.instance;
            if (!hero.controlReqlinquished)
            {
                _controlLostAt = 0;
                return false;
            }
            if (_controlLostAt == 0)
                _controlLostAt = Time.unscaledTime;
            if (DialogueIsOpen())
                return true;
            // Not everything that takes control away is a conversation: resting, healing and Crystal Heart do too.
            return Time.unscaledTime - _controlLostAt > ShopAfterSeconds
                && !PlayerData.instance.atBench
                && !hero.cState.focusing
                && !hero.cState.superDashing
                && !InGame.MapIsOpen();
        }

        bool DialogueIsOpen()
        {
            if (_boxes == null || _boxes.Length == 0 || _boxes.Any(x => x == null))
                _boxes = Resources
                    .FindObjectsOfTypeAll<DialogueBox>()
                    .Where(x => x.gameObject.scene.IsValid())
                    .ToArray();
            return BoxHidden != null && _boxes.Any(x => x.isActiveAndEnabled && !(bool)BoxHidden.GetValue(x));
        }
    }

    /// <summary>
    /// The doors of an arena stand open and shut when the fight starts. Doors that were shut all along do not count.
    /// </summary>
    class ArenaDoors
    {
        Collider2D[] _doors = new Collider2D[0];
        bool _seenOpen;

        public void LeaveRoom()
        {
            _doors = new Collider2D[0];
            _seenOpen = false;
        }

        /// <summary>Call this shortly after entering a room, once its objects are there.</summary>
        public void EnterRoom()
        {
            _doors = Resources
                .FindObjectsOfTypeAll<BoxCollider2D>()
                .Where(x => x.gameObject.scene.IsValid() && !x.isTrigger && x.name.StartsWith("Battle Gate"))
                .ToArray();
        }

        /// <summary>
        /// Whether a fight has shut the doors. Call this regularly, or it misses that they were open.
        /// </summary>
        public bool AreShut()
        {
            if (_doors.Length == 0)
                return false;
            bool anyShut = _doors.Any(x => x != null && x.enabled && x.gameObject.activeInHierarchy);
            if (!anyShut)
                _seenOpen = true;
            return _seenOpen && anyShut;
        }
    }
}
