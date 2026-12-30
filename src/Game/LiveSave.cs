using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace HollowGuide
{
    /// <summary>Reads the player's progress from the running game. It never writes to the game's own save.</summary>
    class LiveSave : ISave
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

        // Statues that the pantheon doors and the Hall of Gods do not count.
        static readonly string[] ExtraStatues =
        {
            "statueStateZote",
            "statueStateNoskHornet",
            "statueStateMantisLordsExtra",
        };
        static readonly FieldInfo[] Statues = typeof(PlayerData)
            .GetFields()
            .Where(x => x.FieldType == typeof(BossStatue.Completion) && !ExtraStatues.Contains(x.Name))
            .ToArray();

        readonly Dictionary<string, FieldInfo> _fields = new Dictionary<string, FieldInfo>();
        readonly HashSet<string> _sceneFlags = new HashSet<string>();
        readonly RoomObjects _room = new RoomObjects();

        /// <summary>Reads what may have changed. Everything else is read when it is asked for.</summary>
        public void Refresh()
        {
            _sceneFlags.Clear();
            var saved = GameManager.instance.sceneData;
            foreach (var item in saved.persistentBoolItems)
                if (item.activated)
                    _sceneFlags.Add(Key(item.sceneName, item.id));
            foreach (var rock in saved.geoRocks)
                if (rock.hitsLeft <= 0)
                    _sceneFlags.Add(Key(rock.sceneName, rock.id));
            _sceneFlags.UnionWith(_room.UsedUp());
            RememberBench();
        }

        /// <summary>Call this shortly after entering a room, once its objects are there.</summary>
        public void EnterRoom()
        {
            _room.Scan();
        }

        static void RememberBench()
        {
            var player = PlayerData.instance;
            var benches = HollowGuideMod.Slot.Benches;
            string scene = player.respawnScene;
            if (player.atBench && !string.IsNullOrEmpty(scene) && !benches.Contains(scene))
                benches.Add(scene);
        }

        static string Key(string scene, string id)
        {
            return scene + "|" + id;
        }

        // ---------- ISave ----------
        public int Value(string field)
        {
            object value = Read(field);
            if (value is bool yes)
                return yes ? 1 : 0;
            return value is int number ? number : 0;
        }

        public bool ListHas(string field, string scene)
        {
            if (field == "@benches")
                return HollowGuideMod.Slot.Benches.Contains(scene);
            if (field == "@respawn")
                return PlayerData.instance.respawnScene == scene;
            return Read(field) is List<string> list && list.Contains(scene);
        }

        public bool SceneFlag(string scene, string id)
        {
            return _sceneFlags.Contains(Key(scene, id));
        }

        public bool? Tracked(string location)
        {
            return MapMod.HasCollected(location);
        }

        public bool PantheonDoor(int number, string field)
        {
            object door = Read("bossDoorStateTier" + number);
            return door != null && door.GetType().GetField(field)?.GetValue(door) is bool yes && yes;
        }

        public bool StatuesBeaten(int tier)
        {
            return Statues.All(field =>
            {
                var statue = (BossStatue.Completion)field.GetValue(PlayerData.instance);
                return tier == 1 ? statue.completedTier1
                    : tier == 2 ? statue.completedTier2
                    : statue.completedTier3;
            });
        }

        object Read(string field)
        {
            FieldInfo info;
            if (!_fields.TryGetValue(field, out info))
                _fields[field] = info = typeof(PlayerData).GetField(field);
            return info == null ? null : info.GetValue(PlayerData.instance);
        }

        /// <summary>
        /// The save only learns about levers, chests and beaten enemies when the player leaves the room. This asks the
        /// objects in the room directly, so a step is ticked off at once.
        /// </summary>
        class RoomObjects
        {
            class Item
            {
                public PersistentBoolItem Object;
                public string Key;
                public bool IsEnemy;
            }

            // The two ways these objects tell the game about themselves when it saves the room.
            static readonly FieldInfo GetSaveState = typeof(PersistentBoolItem).GetField("OnGetSaveState", Hidden);
            static readonly MethodInfo UpdateFromFsm = typeof(PersistentBoolItem).GetMethod(
                "UpdateActivatedFromFSM",
                Hidden
            );

            List<Item> _items = new List<Item>();
            readonly HashSet<string> _usedUp = new HashSet<string>();

            public void Scan()
            {
                _usedUp.Clear();
                _items = Resources
                    .FindObjectsOfTypeAll<PersistentBoolItem>()
                    .Where(x => x.gameObject.scene.IsValid() && !string.IsNullOrEmpty(x.persistentBoolData?.id))
                    .Select(x => new Item
                    {
                        Object = x,
                        Key = Key(x.persistentBoolData.sceneName, x.persistentBoolData.id),
                        IsEnemy = x.GetComponent<HealthManager>() != null,
                    })
                    .ToList();
            }

            /// <summary>The keys of everything in this room that is used up or beaten.</summary>
            public HashSet<string> UsedUp()
            {
                foreach (var item in _items)
                    if (!_usedUp.Contains(item.Key) && IsUsedUp(item))
                        _usedUp.Add(item.Key);
                return _usedUp;
            }

            static bool IsUsedUp(Item item)
            {
                if (item.Object == null)
                    return item.IsEnemy; // a beaten enemy is removed from the room
                try
                {
                    var getState = GetSaveState?.GetValue(item.Object) as Delegate;
                    if (getState == null)
                    {
                        UpdateFromFsm?.Invoke(item.Object, null);
                        return item.Object.persistentBoolData.activated;
                    }
                    var state = new object[] { false };
                    getState.DynamicInvoke(state);
                    return (bool)state[0];
                }
                catch (Exception)
                {
                    return false; // not ready yet: the save still tells us later
                }
            }
        }
    }
}
