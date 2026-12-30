using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace HollowGuide.Sim
{
    /// <summary>A save that exists only in memory.</summary>
    class FakeSave : ISave
    {
        readonly Dictionary<string, int> _values = new Dictionary<string, int>();
        readonly HashSet<string> _lists = new HashSet<string>();
        readonly HashSet<string> _sceneFlags = new HashSet<string>();
        readonly HashSet<string> _doors = new HashSet<string>();
        int _statueTier;

        public FakeSave() { }

        /// <summary>A save where all these fields are 1.</summary>
        public FakeSave(params string[] fields)
        {
            Set(1, fields);
        }

        public FakeSave Copy()
        {
            var copy = new FakeSave();
            foreach (var value in _values)
                copy[value.Key] = value.Value;
            return copy;
        }

        /// <summary>A field of PlayerData.</summary>
        public int this[string field]
        {
            get { return _values.TryGetValue(field, out int value) ? value : 0; }
            set { _values[field] = value; }
        }

        public void Set(int value, params string[] fields)
        {
            foreach (string field in fields)
                this[field] = value;
        }

        public void SetRelics(int journals, int seals, int idols, int eggs)
        {
            this["trinket1"] = journals;
            this["trinket2"] = seals;
            this["trinket3"] = idols;
            this["trinket4"] = eggs;
        }

        public void AddToList(string field, string scene)
        {
            _lists.Add(field + "|" + scene);
        }

        /// <summary>Rest at the bench in this room.</summary>
        public void RestAt(string scene)
        {
            _lists.RemoveWhere(x => x.StartsWith("@respawn|"));
            AddToList("@respawn", scene);
        }

        public void SetSceneFlag(string scene, string id, bool on = true)
        {
            if (on)
                _sceneFlags.Add(scene + "|" + id);
            else
                _sceneFlags.Remove(scene + "|" + id);
        }

        public void OpenPantheonDoor(int number, string field)
        {
            _doors.Add(number + field);
        }

        /// <summary>How many charms the player has.</summary>
        public int CountCharms()
        {
            int count = 0;
            foreach (var value in _values)
                if (value.Key.StartsWith("gotCharm_") && value.Value > 0)
                    count++;
            return count;
        }

        /// <summary>
        /// Makes a condition true. False when only the player can say so ("manual"), which no save can show.
        /// </summary>
        public bool Fulfil(JArray condition)
        {
            Func<int, string> text = i => (string)condition[i];
            switch (text(0))
            {
                case "pd":
                    this[text(1)] = Math.Max(this[text(1)], (int)condition[2]);
                    return true;
                case "off":
                    this[text(1)] = 0;
                    return true;
                case "in":
                    AddToList(text(1), text(2));
                    return true;
                case "sd":
                    SetSceneFlag(text(1), text(2));
                    return true;
                case "loc":
                    return Fulfil((JArray)condition[2]);
                case "any":
                    return Fulfil((JArray)condition[1][0]);
                case "all":
                    bool all = true;
                    foreach (JArray part in condition[1])
                        all &= Fulfil(part);
                    return all;
                case "door":
                    OpenPantheonDoor((int)condition[1], text(2));
                    return true;
                case "statues":
                    _statueTier = Math.Max(_statueTier, (int)condition[1]);
                    return true;
                default:
                    return false;
            }
        }

        // ---------- ISave ----------
        public int Value(string field)
        {
            return this[field];
        }

        public bool ListHas(string field, string scene)
        {
            return _lists.Contains(field + "|" + scene);
        }

        public bool SceneFlag(string scene, string id)
        {
            return _sceneFlags.Contains(scene + "|" + id);
        }

        public bool? Tracked(string location)
        {
            return null;
        }

        public bool PantheonDoor(int number, string field)
        {
            return _doors.Contains(number + field);
        }

        public bool StatuesBeaten(int tier)
        {
            return _statueTier >= tier;
        }
    }
}
