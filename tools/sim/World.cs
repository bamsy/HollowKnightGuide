using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace HollowGuide.Sim
{
    /// <summary>
    /// Does to the fake save what the game would do: what else changes when a step is done, a room is entered, a
    /// bench is used or something is paid for.
    /// </summary>
    class World
    {
        const int PlentyOfGeo = 99999;

        static readonly string[] CorniferAreas =
        {
            "crossroads",
            "greenpath",
            "fogCanyon",
            "fungalWastes",
            "city",
            "waterways",
            "mines",
            "cliffs",
            "deepnest",
            "outskirts",
            "royalGardens",
            "abyss",
        };

        /// <summary>Relics by the start of the step's name. The save calls them trinket1 to trinket4.</summary>
        static readonly string[] Relics = { "Wanderer", "Hallownest_Seal", "King's_Idol", "Arcane_Egg" };

        static readonly HashSet<string> OtherMaskShards = new HashSet<string>
        {
            "sly_1",
            "sly_2",
            "sly_3",
            "sly_4",
            "grubs_5",
            "mawlek",
            "enraged",
            "seer_1500",
        };
        static readonly HashSet<string> OtherVesselFragments = new HashSet<string> { "sly_a", "sly_v2", "seer2" };
        static readonly HashSet<string> OtherNotches = new HashSet<string>
        {
            "colo1",
            "grimm",
            "salubra_1",
            "salubra_a",
            "salubra_3",
            "salubra_4",
        };
        static readonly HashSet<string> OtherPaleOres = new HashSet<string> { "grubs_31", "seer_300", "colo2", "nosk" };
        static readonly HashSet<string> OtherSimpleKeys = new HashSet<string> { "lurker", "sly_a" };
        static readonly HashSet<string> SimpleKeyDoors = new HashSet<string>
        {
            "waterways",
            "pleasure_house",
            "godtuner",
            "jiji",
        };

        /// <summary>The Pale Ore each nail upgrade takes.</summary>
        static readonly Dictionary<string, int> OreFor = new Dictionary<string, int>
        {
            { "nail2", 1 },
            { "soul_nail3", 2 },
            { "nail4", 3 },
        };

        /// <summary>Fields that the game sets besides the one the step looks at.</summary>
        static readonly Dictionary<string, string[]> AlsoSets = new Dictionary<string, string[]>
        {
            { "false_knight", new[] { "hasCityKey", "killedFalseKnight" } },
            { "hornet1", new[] { "hornet1Defeated" } },
            { "mawlek", new[] { "killedMawlek" } },
            { "mantis_lords", new[] { "defeatedMantisLords", "killedMantisLord" } },
            { "soul_master", new[] { "killedMageLord" } },
            { "shopkey", new[] { "hasSlykey" } },
            { "dream_nail", new[] { "hasDreamNail" } },
            { "Tram_Pass", new[] { "hasTramPass" } },
            { "broken_vessel", new[] { "killedInfectedKnight", "crossroadsInfected" } },
            { "Lurien", new[] { "crossroadsInfected" } },
            { "Monomon", new[] { "crossroadsInfected", "monomonDefeated" } },
            { "Herrah", new[] { "crossroadsInfected" } },
            { "dung", new[] { "defeatedDungDefender", "killedDungDefender" } },
            { "nosk", new[] { "killedMimicSpider" } },
            { "hive_knight", new[] { "killedHiveKnight" } },
            { "colo1", new[] { "colosseumBronzeCompleted" } },
            { "colo2", new[] { "colosseumSilverCompleted" } },
            { "collector", new[] { "killedJarCollector" } },
            { "uumuu", new[] { "killedMegaJellyfish" } },
            { "nkg", new[] { "killedNightmareGrimm" } },
            { "flukemarm", new[] { "flukeMotherDefeated" } },
            { "hornet2", new[] { "hornetOutskirtsDefeated" } },
            { "love_key", new[] { "hasLoveKey" } },
            { "awoken", new[] { "gotCharm_30" } },
            { "grubs_all", new[] { "gotCharm_3", "gotCharm_35" } },
            { "Grimmchild", new[] { "divineInTown" } },
        };

        readonly JObject _essence = JObject.Parse(File.ReadAllText(Program.Repository + "/tools/sim/essence.json"));
        readonly HashSet<string> _delivered = new HashSet<string>();
        readonly Guide _guide;
        readonly PlayOptions _options;
        readonly PlayReport _report;
        bool _collectorBeaten;
        int _stepsDone;

        public World(Guide guide, PlayOptions options, PlayReport report)
        {
            _guide = guide;
            _options = options;
            _report = report;
            Save["geo"] = options.Poor ? 0 : PlentyOfGeo;
            if (options.NoCornifer)
                Save.Set(1, CorniferAreas.Select(x => "corn_" + x + "Left").ToArray());
        }

        public FakeSave Save { get; } = new FakeSave();

        /// <summary>Steps the player has to tick off, because the save does not show them.</summary>
        public HashSet<string> Marked { get; } = new HashSet<string>();
        public int MaskShards { get; private set; }
        public int VesselFragments { get; private set; }
        public int Notches { get; private set; } = 3;

        public int Masks
        {
            get { return 5 + MaskShards / 4; }
        }

        // ---------- on the way ----------
        public void Enter(string scene)
        {
            if (scene.StartsWith("RestingGrounds"))
                Save["visitedRestingGrounds"] = 1;
            if (scene == "Crossroads_49b")
                Save["cityLift1"] = 1;
        }

        public void RestAt(string scene)
        {
            Save.RestAt(scene);
            Save.AddToList("@benches", scene);
        }

        public void UpdateHealthAndCharms()
        {
            Save["maxHealthBase"] = Masks;
            Save["charmSlots"] = Notches;
            Save.Set(2, "charmCost_8", "charmCost_23");
            Save["charmCost_27"] = 4;
            Save["MPReserveMax"] = 33 * (VesselFragments / 3);
        }

        public void WearLifebloodCharms()
        {
            Save["healthBlue"] = Lifeblood.BestCharms(Save).Masks;
        }

        public void SellRelics()
        {
            Save["geo"] = Save.GeoWithRelics();
            Save.SetRelics(0, 0, 0, 0);
        }

        public void FarmOnce(string scene)
        {
            Save["geo"] += _guide.GeoPerRound(scene);
        }

        // ---------- flowers ----------
        /// <summary>
        /// A flower is picked up in one place and brought to another. Returns whether that is over, or the step goes
        /// on.
        /// </summary>
        public bool CarryFlower(Step step)
        {
            const string Grave = "Fungus3_49";
            bool isMainQuest = step.Id == "Mask_Shard-Grey_Mourner";
            if (!isMainQuest && step.Id != "flower_elder" && step.Id != "flower_god" || _delivered.Contains(step.Id))
                return true;

            if (!Save.CarriesFlower())
            {
                if (step.Scene != (isMainQuest ? "Room_Mansion" : Grave))
                    _report.Problem($"{step.Id}: no flower grows in {step.Scene}");
                Save["hasXunFlower"] = 1;
                return false;
            }

            string goal =
                isMainQuest ? Grave
                : step.Id == "flower_elder" ? "Town"
                : "GG_Waterways";
            if (step.Scene != goal)
                _report.Problem($"{step.Id}: nobody wants the flower in {step.Scene}");
            Save["hasXunFlower"] = 0;
            _delivered.Add(step.Id);
            _report.FlowersDelivered++;
            if (!isMainQuest)
                return true;
            Save["extraFlowerAppear"] = 1;
            return false; // back to the Grey Mourner for the reward
        }

        // ---------- when a step is done ----------
        public void Complete(Step step)
        {
            if (step.IsBench)
                Save.RestAt(step.Scene);
            _stepsDone++;
            if (!Save.Fulfil(step.Done))
                Marked.Add(step.Id);
            if (!_guide.IsDone(step, Save, Marked))
            {
                _report.Problem($"{step.Id} is not done after doing it");
                Marked.Add(step.Id);
            }

            string[] fields;
            if (AlsoSets.TryGetValue(step.Id, out fields))
                Save.Set(1, fields);
            if (step.Id is "Lurien" or "Monomon" or "Herrah")
                Save["guardiansDefeated"]++;
            if (step.Id == "king_fragment")
                Save["royalCharmState"] = 3;
            if (step.Id == "pantheon4")
                Save.OpenPantheonDoor(5, "unlocked");
            if (step.Id == "nkg")
                Save["divineInTown"] = 0;
            if (!_options.NoLevers)
                OpenArenaGates(step.Scene);

            CountCollectables(step.Id);
            SpendKeysAndOre(step.Id);
            CheckMapSeller(step);
            Save["charmsOwned"] = Save.CountCharms() + (Save["royalCharmState"] >= 3 ? 1 : 0);
            EarnAndPay(step);
        }

        void OpenArenaGates(string scene)
        {
            foreach (var flag in _guide.ArenaFlags(scene))
                Save.Fulfil(flag);
        }

        void CountCollectables(string id)
        {
            if (id.StartsWith("Grub-"))
                Save["grubsCollected"]++;
            if (id.StartsWith("Grub-Collector") && !_collectorBeaten)
            {
                _collectorBeaten = true;
                Save["grubsCollected"] += 2; // he has three, and the guide counts them as one
            }
            if (_essence[id] != null)
                Save["dreamOrbs"] += (int)_essence[id];
            if (id.StartsWith("Pale_Ore") || OtherPaleOres.Contains(id))
                Save["ore"]++;
            if (id.StartsWith("Mask_Shard") || OtherMaskShards.Contains(id))
                MaskShards++;
            if (id.StartsWith("Vessel_Fragment") || OtherVesselFragments.Contains(id))
                VesselFragments++;
            if (id.StartsWith("Charm_Notch") || OtherNotches.Contains(id))
                Notches++;
            if (id.StartsWith("Simple_Key") || OtherSimpleKeys.Contains(id))
                Save["simpleKeys"]++;
            if (id.StartsWith("Grimmkin"))
                Save["flamesCollected"]++;
            if (id.StartsWith("grimm_up"))
                Save["flamesCollected"] = 0;
        }

        void SpendKeysAndOre(string id)
        {
            if (OreFor.TryGetValue(id, out int ore))
            {
                Save["ore"] -= ore;
                if (Save["ore"] < 0)
                    _report.Problem("not enough Pale Ore for " + id);
            }
            if (SimpleKeyDoors.Contains(id))
            {
                if (Save["simpleKeys"] < 1)
                    _report.Problem("no Simple Key for " + id);
                Save["simpleKeys"]--;
            }
        }

        /// <summary>
        /// Maps come from Cornifer, or from Iselda when he has left. Only Iselda has the Resting Grounds.
        /// </summary>
        void CheckMapSeller(Step step)
        {
            bool isMap = step.Id.EndsWith("_Map") || step.Id.Contains("_Map-");
            if (!isMap || step.Id == "Collector's_Map")
                return;
            bool fromIselda = _options.NoCornifer || step.Id == "Resting_Grounds_Map";
            if (fromIselda != (step.Scene == "Room_mapper"))
                _report.Problem($"{step.Id} has the wrong seller: {step.Text} in {step.Scene}");
        }

        void EarnAndPay(Step step)
        {
            if (_options.Late)
                Save["geo"] = _stepsDone % 25 == 0 ? 3000 : Math.Max(0, Save["geo"] - step.Price);
            if (!_options.Poor)
                return;
            if (_stepsDone % 6 == 0)
                Save["geo"] += _options.Broke ? 60 : 400;
            Save["geo"] = Math.Max(0, Save["geo"] - step.Price);
            int relic = Array.FindIndex(Relics, step.Id.StartsWith);
            if (relic >= 0)
                Save["trinket" + (relic + 1)]++;
        }
    }
}
