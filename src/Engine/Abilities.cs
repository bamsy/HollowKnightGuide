using System;
using System.Collections.Generic;
using System.Linq;

namespace HollowGuide
{
    /// <summary>
    /// Translates the save into the terms the room connections use for what they need. The names come from the
    /// randomizer's logic, the values count how often the player has something.
    /// </summary>
    public static class Abilities
    {
        /// <summary>Terms that carry over one to one from a PlayerData field.</summary>
        static readonly Dictionary<string, string> FieldOf = new Dictionary<string, string>
        {
            { "LEFTCLAW", "hasWalljump" },
            { "RIGHTCLAW", "hasWalljump" },
            { "LEFTSUPERDASH", "hasSuperDash" },
            { "RIGHTSUPERDASH", "hasSuperDash" },
            { "WINGS", "hasDoubleJump" },
            { "ACID", "hasAcidArmour" },
            { "LANTERN", "hasLantern" },
            { "TRAM", "hasTramPass" },
            { "FIREBALL", "fireballLevel" },
            { "QUAKE", "quakeLevel" },
            { "SCREAM", "screamLevel" },
            { "DREAMER", "guardiansDefeated" },
            { "ESSENCE", "dreamOrbs" },
            { "Cyclone_Slash", "hasCyclone" },
            { "Dash_Slash", "hasUpwardSlash" }, // the game's own names for these two are mixed up
            { "Great_Slash", "hasDashSlash" },
            { "King's_Brand", "hasKingsBrand" },
            { "Dirtmouth_Stag", "openedTown" },
            { "Crossroads_Stag", "openedCrossroads" },
            { "Greenpath_Stag", "openedGreenpath" },
            { "Queen's_Station_Stag", "openedFungalWastes" },
            { "Queen's_Gardens_Stag", "openedRoyalGardens" },
            { "City_Storerooms_Stag", "openedRuins1" },
            { "King's_Station_Stag", "openedRuins2" },
            { "Resting_Grounds_Stag", "openedRestingGrounds" },
            { "Distant_Village_Stag", "openedDeepnest" },
            { "Hidden_Station_Stag", "openedHiddenStation" },
            { "Stag_Nest_Stag", "openedStagNest" },
            { "Grimmchild", "gotCharm_40" },
            { "CHARM:Grimmchild", "gotCharm_40" },
            { "CHARM:Defender's_Crest", "gotCharm_10" },
            { "CHARM:Glowing_Womb", "gotCharm_22" },
            { "CHARM:Spore_Shroom", "gotCharm_17" },
            { "CHARM:Fragile_Heart", "gotCharm_23" },
            { "CHARM:Fragile_Greed", "gotCharm_24" },
            { "CHARM:Fragile_Strength", "gotCharm_25" },
            { "CHARM:Grubberfly's_Elegy", "gotCharm_35" },
            { "CHARM:King_Fragment", "gotKingFragment" },
        };

        /// <summary>Doors a Simple Key opens: the term, and the field that says this one is open already.</summary>
        static readonly Dictionary<string, string> SimpleKeyDoors = new Dictionary<string, string>
        {
            { "WATERWAYSUNLOCK", "openedWaterwaysManhole" },
            { "PLEASUREHOUSEUNLOCK", "bathHouseOpened" },
            { "GODTUNERUNLOCK", "hasGodfinder" },
            { "JIJIUNLOCK", "jijiDoorUnlocked" },
        };

        /// <param name="save">The player's progress.</param>
        /// <param name="keepKeys">Only count doors that are open already: a Simple Key is not spent on a detour.</param>
        public static Dictionary<string, int> Of(ISave save, bool keepKeys = false)
        {
            Func<bool, int> one = yes => yes ? 1 : 0;
            Func<string, string, int> either = (a, b) => one(save.Has(a) || save.Has(b));

            var have = FieldOf.ToDictionary(x => x.Key, x => save.Value(x.Value));
            foreach (var door in SimpleKeyDoors)
                have[door.Key] = keepKeys ? save.Value(door.Value) : either(door.Value, "simpleKeys");

            have["LEFTDASH"] = have["RIGHTDASH"] = save.Value("hasDash") + save.Value("hasShadowDash");
            have["SPELLS"] = have["FIREBALL"] + have["QUAKE"] + have["SCREAM"];
            have["DREAMNAIL"] = save.Has("dreamNailUpgraded")
                ? 3
                : save.Value("hasDreamNail") + save.Value("hasDreamGate");

            have["Love_Key"] = either("hasLoveKey", "openedLoveDoor");
            have["CREST"] = either("hasCityKey", "openedCityGate");
            have["ELEGANT"] = one(save.Has("hasWhiteKey") || save.Has("usedWhiteKey") || save.Has("openedMageDoor_v2"));
            have["SHOPKEY"] = either("hasSlykey", "gaveSlykey");

            // Stations as the game counts them before the Last Stag remembers his nest: without Dirtmouth.
            have["STAGS"] = have.Where(x =>
                    x.Key.EndsWith("_Stag") && x.Key != "Dirtmouth_Stag" && x.Key != "Stag_Nest_Stag"
                )
                .Sum(x => x.Value);

            have["CLEAN"] = one(!save.Has("crossroadsInfected"));
            have["CARRY"] = one(save.CarriesFlower());
            have["LIFEBLOOD_N"] = one(
                Lifeblood.DoorOpens(save) || Lifeblood.BestCharms(save).Masks >= Lifeblood.MasksNeeded
            );
            have["FLAMES"] = Flames(save);
            have["CHARM:Kingsoul"] = one(save.Value("royalCharmState") >= 3);
            have["CHARM:Void_Heart"] = one(save.Value("royalCharmState") >= 4);
            return have;
        }

        /// <summary>Flames collected in all. The game starts again from zero with each Grimmchild level.</summary>
        static int Flames(ISave save)
        {
            int level = save.Value("grimmChildLevel"),
                collected = save.Value("flamesCollected");
            return level >= 3 ? 6
                : level >= 2 ? 3 + collected
                : collected;
        }
    }
}
