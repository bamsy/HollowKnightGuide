"""The main steps of the guide in their order, written by hand. Everything else is fitted in between by place_items.py.

Each step is one call:

    step(name, text, where, done, hint, ...)

where   How to get there:
            g:NODE|NODE     one of these gates or rooms
            wp:NAME         wherever the logic says this can be done, such as "Defeated_Gruz_Mother"
            loc:NAME        the place of an item, as the randomizer calls it
done    How the save shows that it is done, and `when` what is needed before it makes sense:
            pd:FIELD        a field of the save is true; pd:FIELD>=3 for a number
            off:FIELD       a field is false
            loc:NAME        the item is collected
            geo>=250        enough geo
            door:1.completed, statues:1     pantheons and Hall of Gods
            manual          only the player knows
        They can be joined with & (all) and | (any). & binds tighter.

pickup(item, text, hint, ...) is a step that is about one item of the randomizer.
"""

import itertools

STEPS = []
_chapter = ""


def chapter(title):
    """Starts a chapter. The steps after it belong to it."""
    global _chapter
    _chapter = title


def step(
    name,
    text,
    where,
    done,
    hint="",
    gives=(),
    when="",
    side=False,
    target=None,
    gear=False,
    held=None,
):
    """
    gives     what the player can do from then on, in the words of the logic
    side      not part of the main line
    target    (room, object) to point the arrow at
    gear      makes fights easier, so it is worth a longer detour
    held      somebody keeps a thing of yours until you pay
    """
    STEPS.append(
        dict(
            id=name,
            chapter=_chapter,
            text=text,
            where=where,
            done=done,
            hint=hint,
            gives=list(gives),
            when=when,
            side=side,
            target=target,
            gear=gear,
            held=held,
        )
    )


def pickup(item, text, hint="", **more):
    step(item, text, "loc:" + item, "loc:" + item, hint, **more)


def fragile_charms(also=""):
    """All three Fragile charms, in your bag or with Divine."""
    either = [
        (f"pd:gotCharm_{number}", f"pd:gaveFragile{name}")
        for name, number in (("Heart", 23), ("Greed", 24), ("Strength", 25))
    ]
    return "|".join("&".join(charms) + also for charms in itertools.product(*either))


chapter("1. King's Pass & Dirtmouth")
step(
    "elderbug",
    "Talk to Elderbug",
    "g:Town",
    "pd:metElderbug",
    "Leave King's Pass by the right exit, then drop into Dirtmouth.",
    target=("Town", "Elderbug"),
)

chapter("2. Forgotten Crossroads")
pickup("Crossroads_Map", "Buy the Crossroads map from Cornifer", "Follow the papers and humming.")
step(
    "quill",
    "Buy the Quill from Iselda",
    "g:Room_mapper[left1]",
    "pd:hasQuill",
    "Needed so your map fills in. Costs 120 geo.",
    when="geo>=120",
    target=("Room_mapper", "Figurehead Relic Dealer"),
)
step(
    "compass",
    "Buy Wayward Compass from Iselda",
    "g:Room_mapper[left1]",
    "pd:gotCharm_2",
    "220 geo.",
    when="geo>=220",
    gives=[],
    target=("Room_mapper", "Figurehead Relic Dealer"),
)
step(
    "gruz",
    "Defeat Gruz Mother",
    "wp:Defeated_Gruz_Mother",
    "pd:killedBigFly",
    "Opens the way to Sly.",
    gives=["WP:Defeated_Gruz_Mother"],
)
step(
    "sly",
    "Rescue Sly",
    "wp:Rescued_Sly",
    "pd:slyRescued",
    "He is in the ruined house past Gruz Mother. He reopens his Dirtmouth shop.",
    gives=["WP:Rescued_Sly"],
)
step(
    "false_knight",
    "Defeat the False Knight and take the City Crest",
    "loc:City_Crest",
    "loc:City_Crest",
    "",
    gives=["CREST", "WP:Defeated_False_Knight"],
)
pickup("Crossroads_Stag", "Open the Crossroads stag station", "50 geo.")
pickup("Dirtmouth_Stag", "Open the Dirtmouth stag station", "Take the stag from Crossroads.")
pickup("Vengeful_Spirit", "Get Vengeful Spirit from the Snail Shaman", "Ancestral Mound.")
step(
    "myla",
    "Say hello to Myla",
    "g:Crossroads_45[left1]",
    "pd:metMiner",
    "MISSABLE: talk to her before you get Crystal Heart.",
    target=("Crossroads_45", "Miner"),
)

chapter("3. Greenpath")
pickup("Hunter's_Journal", "Meet the Hunter and get the Hunter's Journal", "Get this early so every kill is recorded.")
step(
    "zote1",
    "Rescue Zote from Vengefly King",
    "g:Fungus1_20_v02[bot1]|Fungus1_20_v02[bot2]|Fungus1_20_v02[right1]",
    "pd:zoteRescuedBuzzer",
    "MISSABLE: needed later for the Colosseum and Grey Prince Zote. (Letting him die gives the Neglect"
    " achievement instead.)",
    target=("Fungus1_20_v02", "Zote Death"),
)
step(
    "hornet1",
    "Defeat Hornet Protector and take the Mothwing Cloak",
    "loc:Mothwing_Cloak",
    "loc:Mothwing_Cloak",
    "",
    gives=["WP:Defeated_Hornet_1"],
)
pickup("Greenpath_Stag", "Open the Greenpath stag station")

chapter("4. Fungal Wastes")
pickup("Queen's_Station_Stag", "Open the Queen's Station stag")
step(
    "cloth1",
    "Meet Cloth",
    "g:Fungus2_09[left1]|Fungus2_09[right1]",
    "pd:metCloth",
    "Skip it if nobody is there any more.",
    side=True,
    target=("Fungus2_09", "Cloth NPC 1"),
)
pickup("Mantis_Claw", "Get the Mantis Claw", "Mantis Village.")
step(
    "sly_1",
    "Sly: buy the first Mask Shard",
    "g:Room_shop[left1]",
    "pd:slyShellFrag1",
    "150 geo. Four shards make a mask.",
    when="geo>=150",
    target=("Room_shop", "Figurehead Relic Dealer"),
    gear=True,
)
step(
    "sly_2",
    "Sly: buy the second Mask Shard",
    "g:Room_shop[left1]",
    "pd:slyShellFrag2",
    "500 geo.",
    when="geo>=500&pd:slyShellFrag1",
    target=("Room_shop", "Figurehead Relic Dealer"),
    gear=True,
)
step(
    "grubs_5",
    "Grubfather: collect a Mask Shard for 5 grubs",
    "g:Crossroads_38[right1]",
    "pd:grubRewards>=5",
    "He also gives you geo for every grub.",
    when="pd:grubsCollected>=5",
    gear=True,
)
step(
    "mawlek",
    "Defeat Brooding Mawlek (mask shard)",
    "loc:Mask_Shard-Brooding_Mawlek",
    "loc:Mask_Shard-Brooding_Mawlek",
    "",
    gives=["WP:Defeated_Brooding_Mawlek"],
)
step(
    "salubra_1",
    "Salubra: buy the first Charm Notch and Shaman Stone",
    "g:Room_Charm_Shop[left1]",
    "pd:salubraNotch1&pd:gotCharm_19",
    "The notch is 120 geo and needs 5 charms. Shaman Stone makes your spells much stronger.",
    when="pd:charmsOwned>=5&geo>=340",
    target=("Room_Charm_Shop", "Figurehead Relic Dealer"),
    gear=True,
)
step(
    "leg_eater",
    "Leg Eater: buy the three Fragile charms",
    "g:Fungus2_26[left1]",
    fragile_charms(""),
    "Heart 350, Greed 250, Strength 600 geo.",
    when="geo>=600",
    side=True,
    gives=["CHARM:Fragile_Heart", "CHARM:Fragile_Greed", "CHARM:Fragile_Strength"],
)

chapter("5. City of Tears")
step(
    "city", "Enter the City of Tears with the City Crest", "g:Ruins1_01[left1]", "pd:openedCityGate|pd:visitedRuins", ""
)
step(
    "lemm1",
    "Meet Lemm and sell your relics",
    "g:Ruins1_05b[top1]",
    "pd:metRelicDealerShop",
    "Go in from the room above: the gate by the lift only opens from the shop side. Relics have no other use"
    " than being sold.",
    target=("Ruins1_05b", "Relic Dealer"),
)
step(
    "nail1",
    "Nail upgrade 1: Sharpened Nail",
    "g:Room_nailsmith[left1]",
    "pd:nailSmithUpgrades>=1",
    "250 geo.",
    when="geo>=250",
    gear=True,
)
pickup("City_Storerooms_Stag", "Open the City Storerooms stag")
pickup(
    "Boss_Geo-Sanctum_Soul_Warrior",
    "Defeat the Soul Warrior in Soul Sanctum",
    "",
    gives=["WP:Defeated_Sanctum_Warrior"],
)
step(
    "soul_master",
    "Defeat Soul Master and get Desolate Dive",
    "loc:Desolate_Dive",
    "loc:Desolate_Dive",
    "",
    gives=["WP:Defeated_Soul_Master"],
)
pickup("Simple_Key-City", "Get the Simple Key in the City", "", gives=["SIMPLE_KEY"])
step(
    "mantis_lords",
    "Defeat the Mantis Lords",
    "wp:Defeated_Mantis_Lords",
    "pd:defeatedMantisLords",
    "The way down opens with a lever in the middle of Mantis Village. Reach it from the top of the village,"
    " through the passages on the right. It opens the floor in the middle.",
    gives=["WP:Defeated_Mantis_Lords"],
)
pickup("Mark_of_Pride", "Take Mark of Pride from the Mantis treasure room")
pickup("Howling_Wraiths", "Get Howling Wraiths", "Overgrown Mound in Fog Canyon.")
step(
    "lantern",
    "Buy the Lumafly Lantern from Sly",
    "g:Room_shop[left1]",
    "pd:hasLantern",
    "1800 geo. Sell relics to Lemm if you are short.",
    when="geo>=1800",
    gives=["LANTERN"],
    target=("Room_shop", "Figurehead Relic Dealer"),
)
step(
    "sly_a",
    "Sly: buy the Simple Key, mask shards, vessel fragment and charms you can afford",
    "g:Room_shop[left1]",
    "pd:slySimpleKey&pd:slyShellFrag1&pd:slyShellFrag2&pd:slyVesselFrag1&pd:gotCharm_1&pd:gotCharm_4",
    "Simple Key 950, shards 150 and 500, fragment 550.",
    when="geo>=950",
    side=True,
    gives=["SIMPLE_KEY"],
    target=("Room_shop", "Figurehead Relic Dealer"),
)

chapter("6. Crystal Peak & Resting Grounds")
step(
    "dream_nail",
    "Get the Dream Nail",
    "loc:Dream_Nail",
    "loc:Dream_Nail",
    "Touch the glowing monument in Resting Grounds.",
)
step(
    "seer1",
    "Meet the Seer",
    "g:RestingGrounds_07[right1]",
    "pd:metMoth",
    "She trades rewards for Essence.",
    target=("RestingGrounds_07", "Dream Moth"),
)
step(
    "guardian1",
    "Defeat Crystal Guardian",
    "wp:Defeated_Crystal_Guardian",
    "pd:defeatedMegaBeamMiner",
    "",
    gives=["WP:Defeated_Crystal_Guardian"],
)
pickup("Crystal_Heart", "Get the Crystal Heart")
step(
    "shopkey",
    "Get the Shopkeeper's Key",
    "loc:Shopkeeper's_Key",
    "loc:Shopkeeper's_Key",
    "Crystal Peak. It opens the rest of what Sly sells.",
)
step(
    "mines_lift",
    "Open the lift between Crystal Peak and Dirtmouth",
    "g:Town[right1]",
    "pd:mineLiftOpened",
    "Come out of Crystal Peak at its top left exit, above Dirtmouth, and hit the lever next to the lift.",
    side=True,
    gives=["WP:RMC-Lever_Dirtmouth_Elevator"],
    target=("Town", "Mines Lever"),
)
pickup("Descending_Dark", "Get Descending Dark", "Crystallised Mound.")
pickup("Resting_Grounds_Stag", "Open the Resting Grounds stag")
step(
    "sly_key",
    "Give Sly the Shopkeeper's Key",
    "g:Room_shop[left1]",
    "pd:gaveSlykey",
    "Talk to Sly in Dirtmouth. After that there is much more to buy.",
    when="pd:hasSlykey",
    gear=True,
    target=("Room_shop", "Figurehead Relic Dealer"),
)
step(
    "sly_3",
    "Sly: buy the third Mask Shard",
    "g:Room_shop[left1]",
    "pd:slyShellFrag3",
    "800 geo.",
    when="geo>=800&pd:gaveSlykey&pd:slyShellFrag2",
    gear=True,
    target=("Room_shop", "Figurehead Relic Dealer"),
)
step(
    "sly_v2",
    "Sly: buy the second Vessel Fragment",
    "g:Room_shop[left1]",
    "pd:slyVesselFrag2",
    "900 geo.",
    when="geo>=900&pd:gaveSlykey&pd:slyVesselFrag1",
    gear=True,
    target=("Room_shop", "Figurehead Relic Dealer"),
)
step(
    "sly_4",
    "Sly: buy the fourth Mask Shard",
    "g:Room_shop[left1]",
    "pd:slyShellFrag4",
    "1500 geo.",
    when="geo>=1500&pd:gaveSlykey&pd:slyShellFrag3",
    gear=True,
    target=("Room_shop", "Figurehead Relic Dealer"),
)
step(
    "salubra_a",
    "Salubra: buy charms and the first Charm Notches",
    "g:Room_Charm_Shop[left1]",
    "pd:salubraNotch1&pd:salubraNotch2&pd:gotCharm_8&pd:gotCharm_18&pd:gotCharm_14&pd:gotCharm_19&pd:gotCharm_7",
    "Notches unlock at 5, 10, 18 and 25 charms.",
    when="geo>=500",
    side=True,
    target=("Room_Charm_Shop", "Figurehead Relic Dealer"),
)
step(
    "grubs_a",
    "Grubfather: collect your rewards",
    "g:Crossroads_38[right1]",
    "pd:grubRewards>=10",
    "Rewards: 5 mask shard, 10 Grubsong, 16 rancid egg, 23 Hallownest Seal, 31 pale ore, 38 King's Idol, 46"
    " Grubberfly's Elegy.",
    when="pd:grubsCollected>=10",
    side=True,
)

chapter("7. Ancient Basin & Waterways")
step(
    "broken_vessel",
    "Defeat Broken Vessel and get Monarch Wings",
    "loc:Monarch_Wings",
    "loc:Monarch_Wings",
    "",
    gives=["WP:Defeated_Broken_Vessel"],
)
pickup("Simple_Key-Basin", "Get the Simple Key in Ancient Basin", "", gives=["SIMPLE_KEY"])
pickup("King's_Station_Stag", "Open the King's Station stag")
step(
    "nail2",
    "Nail upgrade 2: Channelled Nail",
    "g:Room_nailsmith[left1]",
    "pd:nailSmithUpgrades>=2",
    "800 geo + 1 Pale Ore.",
    when="geo>=800&pd:ore>=1",
    gear=True,
)
pickup("Hidden_Station_Stag", "Open the Hidden Station stag")
step(
    "bretta",
    "Rescue Bretta",
    "wp:Rescued_Bretta",
    "pd:brettaRescued",
    "Fungal Wastes. Needed for a mask shard and Grey Prince Zote.",
    gives=["WP:Rescued_Bretta"],
)
step(
    "waterways",
    "Open the Royal Waterways with a Simple Key",
    "wp:Opened_Waterways_Manhole",
    "pd:openedWaterwaysManhole",
    "The manhole is below Lemm's shop. Costs one Simple Key.",
    when="pd:simpleKeys>=1",
    gives=["WP:Opened_Waterways_Manhole", "WATERWAYSUNLOCK"],
)
step(
    "dung",
    "Defeat Dung Defender",
    "wp:Defeated_Dung_Defender",
    "pd:defeatedDungDefender",
    "",
    gives=["WP:Defeated_Dung_Defender"],
)
pickup("Defender's_Crest", "Take Defender's Crest")
pickup("Isma's_Tear", "Get Isma's Tear", "Lets you swim in acid.")
step(
    "love_key",
    "Get the Love Key",
    "loc:Love_Key",
    "loc:Love_Key",
    "Hidden across the acid in the lower Queen's Gardens.",
)

chapter("8. Deepnest")
step(
    "zote2",
    "Rescue Zote again in Deepnest",
    "wp:Rescued_Deepnest_Zote",
    "pd:zoteRescuedDeepnest",
    "MISSABLE: he must survive to fight in the Colosseum.",
    gives=["WP:Rescued_Deepnest_Zote"],
    target=("Deepnest_33", "Zote Deepnest"),
)
step(
    "quirrel_spa",
    "Meet Quirrel at the Deepnest hot spring",
    "g:Deepnest_30[left1]",
    "pd:quirrelSpaEncountered",
    "Skip it if nobody is there any more.",
    side=True,
    target=("Deepnest_30", "Quirrel Spa"),
)
pickup("Distant_Village_Stag", "Open the Distant Village stag")
pickup("Herrah", "DREAMER: Herrah the Beast", "Use the Dream Nail on her in Beast's Den.")
step("nosk", "Defeat Nosk (Pale Ore)", "loc:Pale_Ore-Nosk", "loc:Pale_Ore-Nosk", "", gives=["WP:Defeated_Nosk"])
pickup("Tram_Pass", "Get the Tram Pass", "Failed Tramway.")
pickup("Boss_Essence-Galien", "Defeat Galien (dream warrior)", "", gives=["WP:Defeated_Galien"])
step(
    "cloth2",
    "Meet Cloth in Ancient Basin",
    "g:Abyss_17[top1]",
    "pd:clothEnteredTramRoom",
    "Part of her story line.",
    side=True,
    gives=["ESSENCE"] * 200,
    target=("Abyss_17", "Cloth NPC Tramway"),
)

chapter("9. Kingdom's Edge & the Hive")
step(
    "glade",
    "Seer: 200 Essence opens the Spirits' Glade",
    "g:RestingGrounds_07[right1]",
    "pd:gladeDoorOpened",
    "Take your other Essence rewards too.",
    when="pd:dreamOrbs>=200",
    gives=["WP:Opened_Glade_Door"],
    target=("RestingGrounds_07", "Dream Moth"),
)
step(
    "seer_300",
    "Seer: Pale Ore for 300 Essence",
    "g:RestingGrounds_07[right1]",
    "pd:dreamReward3",
    "Take the other rewards you have earned too.",
    when="pd:dreamOrbs>=300",
    target=("RestingGrounds_07", "Dream Moth"),
    gear=True,
)
step(
    "soul_nail3",
    "Nail upgrade 3: Coiled Nail",
    "g:Room_nailsmith[left1]",
    "pd:nailSmithUpgrades>=3",
    "2000 geo + 2 Pale Ore.",
    when="geo>=2000&pd:ore>=2&pd:nailSmithUpgrades>=2",
    gear=True,
)
step(
    "hornet2",
    "Defeat Hornet Sentinel and get the King's Brand",
    "loc:King's_Brand",
    "loc:King's_Brand",
    "",
    gives=["WP:Defeated_Hornet_2"],
)
step(
    "hive_knight",
    "Defeat Hive Knight and take Hiveblood",
    "loc:Hiveblood",
    "loc:Hiveblood",
    "",
    gives=["WP:Defeated_Hive_Knight"],
)
step(
    "colo1",
    "Colosseum: Trial of the Warrior",
    "loc:Charm_Notch-Colosseum",
    "loc:Charm_Notch-Colosseum",
    "100 geo entry. Zote is the last wave if you rescued him twice.",
    gives=["WP:Defeated_Colosseum_1", "WP:Defeated_Colosseum_Zote"],
)
step(
    "colo2",
    "Colosseum: Trial of the Conqueror",
    "loc:Pale_Ore-Colosseum",
    "loc:Pale_Ore-Colosseum",
    "450 geo entry.",
    gives=["WP:Defeated_Colosseum_2"],
)
step(
    "lurker",
    "Defeat the Pale Lurker (Simple Key)",
    "loc:Simple_Key-Lurker",
    "loc:Simple_Key-Lurker",
    "",
    gives=["WP:Defeated_Pale_Lurker", "SIMPLE_KEY"],
)
step(
    "seer2",
    "Seer: collect your rewards (Dream Gate at 900 Essence)",
    "g:RestingGrounds_07[right1]",
    "pd:hasDreamGate",
    "",
    when="pd:dreamOrbs>=900",
    target=("RestingGrounds_07", "Dream Moth"),
)
pickup("Great_Slash", "Learn Great Slash from Sheo")
pickup("Dash_Slash", "Learn Dash Slash from Oro", "800 geo.")
pickup("Cyclone_Slash", "Learn Cyclone Slash from Mato")
pickup("Nailmaster's_Glory", "Tell Sly you know all three Nail Arts: Nailmaster's Glory")
step(
    "enraged",
    "Defeat Enraged Guardian (mask shard)",
    "loc:Mask_Shard-Enraged_Guardian",
    "loc:Mask_Shard-Enraged_Guardian",
    "",
    gives=["WP:Defeated_Enraged_Guardian"],
)
step(
    "salubra_3",
    "Salubra: buy the third Charm Notch",
    "g:Room_Charm_Shop[left1]",
    "pd:salubraNotch3",
    "900 geo and 18 charms.",
    when="pd:charmsOwned>=18&geo>=900&pd:salubraNotch2",
    gear=True,
    target=("Room_Charm_Shop", "Figurehead Relic Dealer"),
)
step(
    "grubs_31",
    "Grubfather: collect the Pale Ore for 31 grubs",
    "g:Crossroads_38[right1]",
    "pd:grubRewards>=31",
    "",
    when="pd:grubsCollected>=31",
    gear=True,
)

chapter("10. The Abyss")
step(
    "lighthouse",
    "Light the Abyss Lighthouse",
    "wp:Lit_Abyss_Lighthouse",
    "pd:abyssLighthouse",
    "It calms the void tendrils so you can cross to the Shade Cloak.",
    gives=["WP:Lit_Abyss_Lighthouse"],
)
pickup("Shade_Cloak", "Get the Shade Cloak")
pickup("Abyss_Shriek", "Get Abyss Shriek", "Cast your Howling Wraiths on the plinth.")


chapter("11. Upper City, Fog Canyon & the Dreamers")
step(
    "elegant",
    "Sly: buy the Elegant Key",
    "g:Room_shop[left1]",
    "pd:hasWhiteKey|pd:openedMageDoor_v2",
    "800 geo. It leads to Shade Soul.",
    when="geo>=800&pd:gaveSlykey",
    gives=["ELEGANT"],
    target=("Room_shop", "Figurehead Relic Dealer"),
)
step(
    "sly_charms",
    "Sly: buy Heavy Blow and Sprintmaster",
    "g:Room_shop[left1]",
    "pd:gotCharm_15&pd:gotCharm_37",
    "350 and 400 geo.",
    when="geo>=750&pd:gaveSlykey",
    target=("Room_shop", "Figurehead Relic Dealer"),
)
step(
    "pins",
    "Iselda: buy all map pins and markers",
    "g:Room_mapper[left1]",
    "pd:hasPinBench&pd:hasPinCocoon&pd:hasPinDreamPlant&pd:hasPinGhost&pd:hasPinShop&pd:hasPinSpa&pd:hasPinStag&pd:hasPinTram&pd:hasMarker_r&pd:hasMarker_b&pd:hasMarker_y&pd:hasMarker_w",
    "1440 geo for everything.",
    when="geo>=1440&pd:hasDreamNail&pd:hasTramPass",
    side=True,
    target=("Room_mapper", "Figurehead Relic Dealer"),
)
step(
    "salubra_4",
    "Salubra: buy the fourth Charm Notch",
    "g:Room_Charm_Shop[left1]",
    "pd:salubraNotch4",
    "1400 geo and 25 charms.",
    when="pd:charmsOwned>=25&geo>=1400&pd:salubraNotch3",
    gear=True,
    target=("Room_Charm_Shop", "Figurehead Relic Dealer"),
)
step(
    "nail4",
    "Nail upgrade 4: Pure Nail",
    "g:Room_nailsmith[left1]",
    "pd:nailSmithUpgrades>=4",
    "4000 geo + 3 Pale Ore.",
    when="geo>=4000&pd:ore>=3&pd:nailSmithUpgrades>=3",
    gear=True,
)
pickup("Shade_Soul", "Get Shade Soul", "Use the Elegant Key in the City.")
step(
    "flukemarm",
    "Defeat Flukemarm and take Flukenest",
    "loc:Flukenest",
    "loc:Flukenest",
    "",
    gives=["WP:Defeated_Flukemarm"],
)
step(
    "watcher_knights",
    "Defeat the Watcher Knights",
    "wp:Defeated_Watcher_Knights",
    "pd:killedBlackKnight",
    "Drop the chandelier on them from the room above to remove one.",
    gives=["WP:Defeated_Watcher_Knights"],
)
pickup("Lurien", "DREAMER: Lurien the Watcher", "Use the Dream Nail at the top of the spire.")
step(
    "pleasure_house",
    "Open the Pleasure House with a Simple Key",
    "g:Ruins2_04[door_Ruin_Elevator]",
    "pd:bathHouseOpened",
    "",
    when="pd:simpleKeys>=1",
    gives=["PLEASUREHOUSEUNLOCK"],
    target=("Ruins2_04", "door_Ruin_Elevator"),
)
step(
    "collector",
    "Defeat the Collector",
    "wp:Defeated_Collector",
    "pd:collectorDefeated",
    "Tower of Love. Needs the Love Key.",
    gives=["WP:Defeated_Collector"],
)
pickup("Collector's_Map", "Take the Collector's Map", "Shows grubs on your map.")
step("uumuu", "Defeat Uumuu", "wp:Defeated_Uumuu", "pd:defeatedMegaJelly", "", gives=["WP:Defeated_Uumuu"])
pickup("Monomon", "DREAMER: Monomon the Teacher", "Use the Dream Nail on her.")
step(
    "quirrel_lake",
    "Say goodbye to Quirrel at the Blue Lake",
    "g:Crossroads_50[left1]|Crossroads_50[right1]",
    "pd:quirrelEpilogueCompleted",
    "He is here after Monomon.",
    side=True,
    target=("Crossroads_50", "Quirrel Lakeside"),
    when="pd:monomonDefeated",
)

chapter("12. Queen's Gardens")
pickup("Queen's_Gardens_Stag", "Open the Queen's Gardens stag")
pickup(
    "Stag_Nest_Stag",
    "Ride to the Stag Nest",
    "With every other station open, talk to the Last Stag: he remembers the way.",
)
step(
    "traitor",
    "Defeat Traitor Lord",
    "wp:Defeated_Traitor_Lord",
    "pd:killedTraitorLord",
    "Cloth joins the fight if you followed her story.",
    gives=["WP:Defeated_Traitor_Lord"],
)
pickup("Queen_Fragment", "Get the White Lady's half of Kingsoul")
pickup(
    "Mask_Shard-Grey_Mourner",
    "Delicate Flower quest for the Grey Mourner",
    "No damage and no fast travel while carrying it. Clear enemies on the way first.",
    gives=["WP:Can_Deliver_Flower"],
)
# The Grey Mourner leaves for good. From the next rest after the delivery new flowers grow at the grave, one at a time and
# as often as you like.
step(
    "flower_elder",
    "Pick another Delicate Flower for Elderbug",
    "wp:Can_Deliver_Flower",
    "pd:elderbugGaveFlower",
    "New ones grow at the grave in Queen's Gardens where you left the first. Then carry it to" " Dirtmouth on foot.",
    when="loc:Mask_Shard-Grey_Mourner&pd:extraFlowerAppear",
    side=True,
    target=("Fungus3_49", "gg_white_flower_collect"),
)

chapter("13. Grimm Troupe")
step(
    "leg_eater2",
    "Leg Eater: all three Fragile charms, bought and repaired",
    "g:Fungus2_26[left1]",
    fragile_charms("&off:brokenCharm_23&off:brokenCharm_24&off:brokenCharm_25"),
    "They break when you die with them on. Repairs cost 200, 150 and 350 geo.",
    when="geo>=600",
    side=True,
)
pickup("Joni's_Blessing", "Get Joni's Blessing", "You need it for the blue door in the Abyss.", gives=["LIFEBLOOD_N"])
step(
    "lantern_grimm",
    "Light the Nightmare Lantern",
    "wp:Nightmare_Lantern_Lit",
    "pd:nightmareLanternLit",
    "Howling Cliffs: use the Dream Nail on the masked bug, then strike the brazier.",
    gives=["WP:Nightmare_Lantern_Lit"],
    target=("Cliffs_06", "Nightmare Lantern"),
)


def grimmkin_flame(rank, area):
    item = "Grimmkin_Flame-" + area.replace("the ", "").replace(" ", "_")
    pickup(item, f"Grimmkin flame ({rank}): {area}", "Equip Grimmchild.", gives=["FLAME"])


pickup("Grimmchild", "Talk to Grimm and get Grimmchild", "Keep it equipped while collecting flames.")
for area in ("Greenpath", "City Storerooms", "Crystal Peak"):
    grimmkin_flame("Novice", area)
step(
    "grimm_up1",
    "Return to Grimm (Grimmchild level 2)",
    "wp:First_Grimmchild_Upgrade",
    "pd:grimmChildLevel>=2",
    "",
    gives=["WP:First_Grimmchild_Upgrade"],
    target=("Grimm_Main_Tent", "Grimm NPC"),
)
for area in ("King's Pass", "Resting Grounds", "Kingdom's Edge"):
    grimmkin_flame("Master", area)
step(
    "grimm",
    "Defeat Troupe Master Grimm",
    "loc:Charm_Notch-Grimm",
    "pd:killedGrimm&loc:Charm_Notch-Grimm",
    "",
    gives=["WP:Defeated_Grimm"],
    target=("Grimm_Main_Tent", "Grimm NPC"),
)
step(
    "grimm_up2",
    "Grimmchild level 3",
    "wp:Second_Grimmchild_Upgrade",
    "pd:grimmChildLevel>=3",
    "",
    gives=["WP:Second_Grimmchild_Upgrade"],
    target=("Grimm_Main_Tent", "Grimm NPC"),
)
for area in ("Fungal Core", "Ancient Basin", "the Hive"):
    grimmkin_flame("Nightmare", area)

chapter("14. Dream bosses & White Palace")
step(
    "seer_1500",
    "Seer: Mask Shard for 1500 Essence",
    "g:RestingGrounds_07[right1]",
    "pd:dreamReward7",
    "She also has an Arcane Egg for 1200 Essence, worth 1200 geo at Lemm. Keep talking to her until she has"
    " nothing more.",
    when="pd:dreamOrbs>=1500",
    target=("RestingGrounds_07", "Dream Moth"),
    gear=True,
)
for boss, where in (
    ("Failed Champion", "Dream Nail the False Knight's body."),
    ("Soul Tyrant", "Dream Nail Soul Master's remains."),
    ("Lost Kin", "Dream Nail Broken Vessel's body."),
    ("White Defender", "Dream Nail Dung Defender asleep behind his arena."),
):
    name = boss.replace(" ", "_")
    pickup("Boss_Essence-" + name, "Dream boss: " + boss, where, gives=["WP:Defeated_" + name])
step(
    "gpz",
    "Dream boss: Grey Prince Zote",
    "loc:Boss_Essence-Grey_Prince_Zote",
    "loc:Boss_Essence-Grey_Prince_Zote",
    "In Bretta's basement.",
    gives=["WP:Defeated_Grey_Prince_Zote"],
)
step(
    "awoken",
    "Awaken the Dream Nail at the Seer (1800 Essence)",
    "g:RestingGrounds_07[right1]",
    "pd:dreamNailUpgraded",
    "Collect every reward she offers.",
    when="pd:dreamOrbs>=1800",
    gives=["DREAMNAIL", "DREAMNAIL"],
    target=("RestingGrounds_07", "Dream Moth"),
)
step(
    "orb1",
    "White Palace: light the entrance orb",
    "wp:Palace_Entrance_Lantern_Lit",
    "pd:whitePalaceOrb_1",
    "Enter by using the Awoken Dream Nail on the body in Palace Grounds.",
    gives=["WP:Palace_Entrance_Lantern_Lit"],
    target=("White_Palace_02", "White Palace Orb Lever"),
)
step(
    "orb2",
    "White Palace: light the left orb",
    "wp:Palace_Left_Lantern_Lit",
    "pd:whitePalaceOrb_3",
    "",
    gives=["WP:Palace_Left_Lantern_Lit"],
    target=("White_Palace_14", "White Palace Orb Lever"),
)
step(
    "orb3",
    "White Palace: light the right orb",
    "wp:Palace_Right_Lantern_Lit",
    "pd:whitePalaceOrb_2",
    "Both orbs open the way up from the atrium.",
    gives=["WP:Palace_Right_Lantern_Lit"],
    target=("White_Palace_15", "White Palace Orb Lever"),
)
step(
    "path_of_pain",
    "Path of Pain",
    "loc:Journal_Entry-Seal_of_Binding",
    "loc:Journal_Entry-Seal_of_Binding",
    "Break the wall in the White Palace room with the buzzsaws and spike lift. In the second room a lever at the top"
    " right opens the gate. In the last room, beat the two Kingsmoulds to open the gate. Very hard: use the skip key"
    " to leave it for later.",
    gives=["WP:Completed_Path_of_Pain"],
)
step(
    "king_fragment",
    "White Palace: get the King's half of Kingsoul",
    "loc:King_Fragment",
    "loc:King_Fragment",
    "Enter by using the Awoken Dream Nail on the body in Palace Grounds.",
)

chapter("15. Finishing everything")
step(
    "grubs_all",
    "Grubfather: hand in all 46 grubs",
    "g:Crossroads_38[right1]",
    "pd:finalGrubRewardCollected",
    "",
    when="pd:grubsCollected>=46",
)
step(
    "seer_final",
    "Seer: final visit with 2400 Essence",
    "g:RestingGrounds_07[right1]",
    "pd:mothDeparted",
    "Do not miss any of her rewards first.",
    when="pd:dreamOrbs>=2400",
    target=("RestingGrounds_07", "Dream Moth"),
)
pickup(
    "Lifeblood_Core",
    "Get Lifeblood Core",
    "The blue door needs 14 lifeblood masks. Joni's Blessing turns your masks into lifeblood, and Lifeblood"
    " Heart adds 2.",
)
step(
    "salubra_all",
    "Salubra: buy Salubra's Blessing",
    "g:Room_Charm_Shop[left1]",
    "pd:salubraBlessing",
    "800 geo. Needs all 40 charms and all four notches.",
    when="pd:charmsOwned>=40&geo>=800&pd:salubraNotch4",
    target=("Room_Charm_Shop", "Figurehead Relic Dealer"),
)
step(
    "nailsmith",
    "Nailsmith: walk away without striking him",
    "g:Ruins1_04[right1]|Ruins1_04[door1]",
    "pd:nailsmithSpared|pd:nailsmithKilled",
    "ONE-WAY CHOICE: leaving him alive leads to Happy Couple. Killing him gives Purity instead.",
    when="pd:nailSmithUpgrades>=4",
    target=("Ruins1_04", "Nailsmith Cliff NPC"),
)
step(
    "happy_couple",
    "Visit Sheo and the Nailsmith",
    "g:Room_nailmaster_02[left1]",
    "pd:nailsmithSheo",
    "Happy Couple.",
    when="pd:nailsmithSpared",
    target=("Room_nailmaster_02", "NM Sheo NPC"),
)
step(
    "colo3",
    "Colosseum: Trial of the Fool",
    "g:Room_Colosseum_01[left1]",
    "pd:colosseumGoldCompleted",
    "800 geo entry.",
    when="geo>=800",
)

# Mister Mushroom appears after all three Dreamers, needs Spore Shroom equipped, fixed order.
MUSHROOMS = [
    ("Fungus2_18", "Fungal Wastes", "g:Fungus2_18"),
    ("Deepnest_East_01", "Kingdom's Edge", "g:Deepnest_East_01[bot1]|Deepnest_East_01[right1]|Deepnest_East_01[top1]"),
    ("Deepnest_40", "Deepnest", "g:Deepnest_40[right1]"),
    ("Room_nailmaster", "Howling Cliffs (Mato's hut)", "g:Room_nailmaster[left1]"),
    ("Abyss_21", "Ancient Basin", "g:Abyss_21[right1]"),
    ("Fungus3_44", "Fog Canyon (Overgrown Mound entrance)", "g:Fungus3_44[bot1]|Fungus3_44[door1]|Fungus3_44[right1]"),
    ("Tutorial_01", "King's Pass", "g:Tutorial_01"),
]
for number, (scene, area, gates) in enumerate(MUSHROOMS, 1):
    step(
        f"mushroom{number}",
        f"Mister Mushroom {number}/7: {area}",
        gates,
        f"pd:mrMushroomState>={number + 1}|pd:mrMushroomState>=8",
        "Equip Spore Shroom and talk to him. All seven give Passing of the Age when you finish the game.",
        when="pd:guardiansDefeated>=3&pd:gotCharm_17",
        target=(scene, "Mr Mushroom NPC") if scene != "Tutorial_01" else None,
    )

# The hardest fight outside Godhome. Nothing waits for it, so it comes once every upgrade is there.
step(
    "nkg",
    "Defeat Nightmare King Grimm (finish the ritual)",
    "g:Grimm_Main_Tent[left1]",
    "pd:defeatedNightmareGrimm|pd:destroyedNightmareLantern",
    "Wear Grimmchild. He sleeps in the back room, all the way right past the stage. Hit him with the Dream"
    " Nail to start the fight. ONE-WAY CHOICE: this gives Ritual, and Divine stays until you are done with"
    " her. To get Banishment instead, talk to Brumm in Dirtmouth and break the lantern with him, but then"
    " Divine leaves too.",
    target=("Grimm_Main_Tent", "Dream Enter Grimm"),
)

chapter("16. Endings")
# He waits behind the door at the far right of the hallway inside the Black Egg.
step(
    "ending1",
    "ENDING 1 - The Hollow Knight: defeat the Hollow Knight",
    "g:Room_Final_Boss_Atrium[left1]",
    "pd:killedHollowKnight",
    "Do this BEFORE taking Void Heart. After the credits you continue from your last bench.",
    when="pd:guardiansDefeated>=3",
    target=("Room_Final_Boss_Atrium", "right1"),
)
step(
    "ending1b",
    "ENDING 2 - Sealed Siblings: take Void Heart, then beat the Hollow Knight again WITHOUT using the Dream Nail",
    "loc:Void_Heart",
    "loc:Void_Heart",
    "Void Heart: equip Kingsoul and go to the very bottom of the Abyss.",
    when="pd:guardiansDefeated>=3",
)
step(
    "ending2",
    "ENDING 2 - Sealed Siblings: beat the Hollow Knight, ignore the Dream Nail prompt",
    "g:Room_Final_Boss_Atrium[left1]",
    "manual",
    'Press the "mark done" key after the credits.',
    when="pd:guardiansDefeated>=3&pd:royalCharmState>=4",
    target=("Room_Final_Boss_Atrium", "right1"),
)
step(
    "ending3",
    "ENDING 3 - Dream No More: Dream Nail the Hollow Knight when Hornet holds him, then beat the Radiance",
    "g:Room_Final_Boss_Atrium[left1]",
    "pd:killedFinalBoss",
    "",
    when="pd:guardiansDefeated>=3&pd:royalCharmState>=4",
    target=("Room_Final_Boss_Atrium", "right1"),
)

chapter("17. Godhome")
# Divine keeps the charm you hand her until it is paid for, and talks about no other one before that. She stays after the
# Nightmare King (the game only sends her away once all three are done, or when the Troupe is banished), so the dear ones
# can wait for geo from everything else.
# Charm, its number, its name in the save once it is unbreakable, and the price.
DIVINE = [("Strength", 25, "Strength", 15000), ("Heart", 23, "Health", 12000), ("Greed", 24, "Greed", 9000)]
for charm, number, saved_as, price in DIVINE:
    # She talks about this charm only while she holds neither of the other two.
    others_settled = itertools.product(
        *(
            (f"pd:fragile{other_saved_as}_unbreakable", f"off:gaveFragile{other}")
            for other, _, other_saved_as, _ in DIVINE
            if other != charm
        )
    )
    others_settled = ["&".join(conditions) for conditions in others_settled]
    in_hand = f"pd:gotCharm_{number}&off:brokenCharm_{number}"
    held_by_divine = f"pd:gaveFragile{charm}"
    step(
        "divine_" + charm.lower(),
        f"Divine: turn Fragile {charm} into Unbreakable {charm}",
        "g:Grimm_Divine[left1]",
        f"pd:fragile{saved_as}_unbreakable",
        f"{price} geo. Wear the charm, or she does not ask for it. She keeps it until you pay, so give it to her"
        " only when you have the geo. Then pick it up from the floor.",
        when="|".join(
            f"{own}&pd:divineInTown&geo>={price}&{settled}"
            for own in (in_hand, held_by_divine)
            for settled in others_settled
        ),
        target=("Grimm_Divine", "Divine NPC"),
        held=held_by_divine,
    )
step(
    "godtuner",
    "Unlock Godhome with a Simple Key",
    "loc:Godtuner",
    "loc:Godtuner",
    "Open the cocoon in the Junk Pit, then Dream Nail the Godseeker inside.",
    when="pd:simpleKeys>=1|pd:hasGodfinder",
    gives=["GODTUNERUNLOCK"],
    target=("GG_Waterways", "Godseeker Waterways"),
)
step(
    "jiji",
    "Open the Confessor's door in Dirtmouth with a Simple Key",
    "g:Town",
    "pd:jijiDoorUnlocked",
    "Use your last key here.",
    when="pd:simpleKeys>=1",
    side=True,
    target=("Town", "Jiji Door"),
)
for number, owner in enumerate(("Master", "Artist", "Sage", "Knight"), 1):
    step(
        f"pantheon{number}",
        f"Pantheon of the {owner}",
        "g:GG_Atrium",
        f"door:{number}.completed",
        "",
        gives=["WP:RMC-Opened_Godhome_Roof"] if number == 4 else [],
    )
step(
    "attuned",
    "Hall of Gods: beat every statue on Attuned",
    "g:GG_Workshop",
    "statues:1",
    "Statues unlock as you beat bosses in the world and the pantheons.",
)
step(
    "flower_god",
    "Pick a Delicate Flower for the Godseeker",
    "wp:Can_Deliver_Flower",
    "pd:givenGodseekerFlower",
    "They grow at the grave in Queen's Gardens. Then carry it on foot to the Godseeker in the Junk Pit. It"
    " changes the last ending to Delicate Flower.",
    when="loc:Mask_Shard-Grey_Mourner&pd:extraFlowerAppear",
    target=("Fungus3_49", "gg_white_flower_collect"),
)
step(
    "pantheon5",
    "ENDINGS 4 & 5 - Pantheon of Hallownest",
    "g:GG_Atrium_Roof[bot1]|GG_Atrium_Roof[bot2]",
    "door:5.completed",
    "With the flower given: Delicate Flower. Without it: Embrace the Void.",
)
step(
    "bindings",
    "Pantheons 1-4 with all bindings",
    "g:GG_Atrium",
    "door:1.allBindings&door:2.allBindings&door:3.allBindings&door:4.allBindings",
    "8 bindings opens the Lifeblood room door.",
)
step(
    "ordeal",
    "Eternal Ordeal: defeat 57 Zotelings",
    "g:GG_Workshop",
    "pd:ordealAchieved",
    "Break the wall at the top of the Hall of Gods.",
)
step("ascended", "Hall of Gods: beat every statue on Ascended", "g:GG_Workshop", "statues:2", "")
step(
    "radiant",
    "Hall of Gods: beat every statue on Radiant",
    "g:GG_Workshop",
    "statues:3",
    "No hits allowed. There is no achievement for it.",
)
step(
    "bindings5",
    "Pantheon of Hallownest with all bindings",
    "g:GG_Atrium_Roof[bot1]|GG_Atrium_Roof[bot2]",
    "door:5.allBindings",
    "There is no achievement for it.",
)

chapter("18. Hunter's Journal")
step(
    "journal",
    "Complete the Hunter's Journal and return to the Hunter",
    "g:Fungus1_08[left1]",
    "pd:hasHuntersMark",
    "Check your journal for missing entries. The Hunter gives you the Hunter's Mark.",
    target=("Fungus1_08", "Hunter Hangout NPC"),
    when="pd:guardiansDefeated>=3",
)
