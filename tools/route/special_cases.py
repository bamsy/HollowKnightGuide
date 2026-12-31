"""Facts about the game that no list has: written by hand and checked against the game's files by write_guide.py."""

import re

# Cornifer moves on after a while. From then on Iselda sells his map in Dirtmouth:
# map -> (his name for the area in the save, her price)
CORNIFER_MAPS = {
    "Crossroads_Map": ("crossroads", 40),
    "Greenpath_Map": ("greenpath", 80),
    "Fog_Canyon_Map": ("fogCanyon", 200),
    "Fungal_Wastes_Map": ("fungalWastes", 100),
    "City_of_Tears_Map": ("city", 120),
    "Royal_Waterways_Map": ("waterways", 100),
    "Crystal_Peak_Map": ("mines", 150),
    "Howling_Cliffs_Map": ("cliffs", 100),
    "Deepnest_Map-Right": ("deepnest", 50),
    "Deepnest_Map-Upper": ("deepnest", 50),
    "Kingdom's_Edge_Map": ("outskirts", 150),
    "Queen's_Gardens_Map": ("royalGardens", 200),
    "Ancient_Basin_Map": ("abyss", 150),
}
OTHER_MAPS = {"Resting_Grounds_Map", "Collector's_Map"}

# With the Delicate Flower in hand these steps point at where it has to go: text, hint, room, object or place there
FLOWER_GOALS = {
    "Mask_Shard-Grey_Mourner": (
        "Carry the Delicate Flower to the grave in Queen's Gardens",
        "Afterwards go back to the Grey Mourner for the mask shard.",
        "Fungus3_49",
        [22.0, 7.0],
    ),
    "flower_elder": ("Carry the Delicate Flower to Elderbug", "Talk to him and say yes.", "Town", "Elderbug"),
    "flower_god": (
        "Carry the Delicate Flower to the Godseeker in the Junk Pit",
        "She is awake where her cocoon stood. Talk to her.",
        "GG_Waterways",
        "Godseeker Awake",
    ),
}

# Fights the panel gives a preparation line for, besides everything that starts with Boss_
BOSS_STEPS = set(
    """
    gruz false_knight mawlek hornet1 mantis_lords soul_master guardian1 broken_vessel dung nosk hornet2 hive_knight
    colo1 colo2 colo3 flukemarm watcher_knights collector uumuu traitor enraged grimm nkg gpz ending1 ending2 ending3
    """.split()
)

# Things done that no step is about, and the field of the save that shows them
DONE_FIELDS = {
    "Lit_Abyss_Lighthouse": "abyssLighthouse",
    "Opened_Glade_Door": "gladeDoorOpened",
    "Opened_Emilitia_Door": "city2_sewerDoor",
    "Opened_Resting_Grounds_Floor": "openedRestingGrounds02",
    "Opened_Gardens_Stag_Exit": "openedGardensStagStation",
    "Opened_Black_Egg_Temple": "openedBlackEggDoor",
    "Palace_Entrance_Lantern_Lit": "whitePalaceOrb_1",
    "Palace_Left_Lantern_Lit": "whitePalaceOrb_3",  # the game counts them the other way round
    "Palace_Right_Lantern_Lit": "whitePalaceOrb_2",
    "Broke_Sanctum_Glass_Floor": "brokenMageWindow",
    "Can_Visit_Lemm": "metRelicDealerShop",
}

# These do not get done by just walking past, so the guide may only count on them once the save shows them.
ONLY_WHEN_DONE = [
    "Lit_Abyss_Lighthouse",
    "Opened_Glade_Door",
    "Palace_Entrance_Lantern_Lit",
    "Palace_Left_Lantern_Lit",
    "Palace_Right_Lantern_Lit",
    "Palace_Atrium_Gates_Opened",
]

# Fights that shut the way: name for the player, room, and the objects or the field that show it is over
FOES = {
    "Ancestral_Mound_Baldur": ("the Elder Baldur (use Vengeful Spirit)", "Crossroads_ShamanTemple", ["Blocker"]),
    "Crossroads_Baldur": ("the Elder Baldur", "Crossroads_11_alt", ["Blocker"]),
    "Right_Cliffs_Baldur": ("the Elder Baldurs", "Fungus1_28", ["Blocker 1", "Blocker 2"]),
    "West_Queen's_Gardens_Arena": ("the enemies in the arena", "Fungus3_10", ["Battle Scene"]),
    "Shrumal_Ogre_Arena": ("the Shrumal Ogres", "Fungus2_05", ["Battle Scene v2"]),
    "King's_Station_Arena": ("the enemies in the arena", "Ruins2_09", ["Battle Scene"]),
    "Elegant_Warrior": ("the Soul Warrior", "Ruins1_31b", ["Battle Scene v2"]),
    "Sanctum_Warrior": ("the Soul Warrior", "Ruins1_23", ["Battle Scene v2"]),
    "Brooding_Mawlek": ("the Brooding Mawlek", "Crossroads_09", "killedMawlek"),
    "Watcher_Knights": ("the Watcher Knights", "Ruins2_03", "killedBlackKnight"),
    "Traitor_Lord": ("the Traitor Lord", "Fungus3_23", "killedTraitorLord"),
    "Mantis_Lords": ("the Mantis Lords", "Fungus2_15", "defeatedMantisLords"),
    "Hornet_2": ("Hornet", "Deepnest_East_Hornet", "hornetOutskirtsDefeated"),
    "Broken_Vessel": ("the Broken Vessel", "Abyss_19", "killedInfectedKnight"),
    "Collector": ("the Collector", "Ruins2_11", "collectorDefeated"),
    "False_Knight": ("the False Knight", "Crossroads_10", "falseKnightDefeated"),
    "Crystal_Guardian": ("the Crystal Guardian", "Mines_18", "defeatedMegaBeamMiner"),
    "Uumuu": ("Uumuu", "Fungus3_archive_02", "defeatedMegaJelly"),
    "Hornet_1": ("Hornet", "Fungus1_04", "hornet1Defeated"),
    "Gruz_Mother": ("Gruz Mother", "Crossroads_04", "killedBigFly"),
    "Soul_Master": ("the Soul Master", "Ruins1_24", "mageLordDefeated"),
    "Dung_Defender": ("the Dung Defender", "Waterways_05", "defeatedDungDefender"),
}
# It only matters on the way out once the player has this.
FOE_ON_THE_WAY_OUT = {"Ancestral_Mound_Baldur": "fireballLevel"}

# Floors that only Desolate Dive breaks: which object it is
DIVE_FLOORS = {
    "Basin_Grub": "Quake Floor",
    "Cliffs_Dark_Room": "Quake Floor",
    "Crystal_Peak_Dive_Egg": "Quake Floor",
    "Crystal_Peak_Entrance": "mine_1_quake_floor",
    "Crystallized_Mound": "mine_1_quake_floor",
    "Dung_Defender": "Quake Floor",
    "Edge_Journal": "Quake Floor (1)",
    "Flukemarm": "Quake Floor",
    "Goam_Entry": "Quake Floor",
    "Lower_Edge": "Quake Floor",
    "Oro_1": "Quake Floor",
    "Oro_2": "Quake Floor (1)",
    "Oro_3": "Quake Floor (2)",
    "Pilgrim's_Way": "Quake Floor",
    "Resting_Grounds": "Quake Floor",
    "Sanctum_Escape_1": "Quake Floor Glass",
    "Sanctum_Escape_2": "Quake Floor Glass (1)",
    "Waterways_Bench_1": "Quake Floor",
    "Waterways_Bench_2": "Quake Floor (1)",
    "Waterways_Bench_3": "Quake Floor (1)",
    "After_Soul_Master_1": "Quake Floor Glass (1)",
    "After_Soul_Master_2": "Quake Floor Glass (2)",
    "After_Soul_Master_3": "Quake Floor Glass (3)",
    "After_Soul_Master_4": "Quake Floor Glass (4)",
}
DIVE_FLOOR_TEXT = "Break the floor here with Desolate Dive."
DIVE_FLOOR_TEXTS = {
    "Pilgrim's_Way": "Climb up over the gate and go left along the top. Break the floor there with Desolate Dive.",
}

# Exits that look like a wall, or that the arrow alone does not explain
EXIT_TEXTS = {
    "Town[left1]": "King's Pass: go to the far left end of Dirtmouth and climb the cliff there. The opening is high up"
    " on the left.",
    "Tutorial_01[top2]": "This exit is at the top left, but the way there winds through the whole room. Follow the top"
    " path left, drop down, go right along the middle and down again, then left along the very bottom to the far left"
    " end. Climb that shaft all the way up.",
    "Crossroads_04[right1]": "This exit is hidden, high up above the bench. Climb the wall on the far left, above the"
    " door to the Gruz Mother arena, until you are just under the ceiling. Then use Crystal Heart to the right.",
    "Abyss_06_Core[left1]": "Stand on the plinth in front of the blue door and wait until all 14 lights are on. Then it"
    " opens for good.",
    "RestingGrounds_06[top1]": "Climb the ledges on the far left. If the way up is closed, hit the switch on the top"
    " ledge to open it.",
}

# Passages that the infection closes for good, both ways. Monarch Wings or the first Dreamer sets it off.
CLOSED_BY_INFECTION = [
    {"Crossroads_06[right1]", "Crossroads_10[left1]"},
    {"Crossroads_03[bot1]", "Crossroads_19[top1]"},
]

# Gates that shut behind the player for good: the way, and the field of the save that shuts it
SHUT_BY_PROGRESS = {
    ("White_Palace_03_hub", "White_Palace_03_hub[left1]"): "whitePalaceOrb_3",
    ("White_Palace_03_hub", "White_Palace_03_hub[left2]"): "whitePalaceOrb_3",
    ("White_Palace_03_hub", "White_Palace_03_hub[right1]"): "whitePalaceOrb_2",
    ("White_Palace_03_hub", "White_Palace_03_hub[bot1]"): "whitePalaceMidWarp",
}

# What the game does not count for 112%, going by PlayerData.CountGameCompletion, and what nothing else on the
# route needs. The endings do not count either, but they are the story, so they are not called optional.
OPTIONAL_KINDS = re.compile(
    r"^(Bench-|Rancid_Egg|Hallownest_Seal|Wanderer's_Journal|Geo_Chest|King's_Idol|Arcane_Egg|Mimic_Grub|Journal_Entry"
    r"|Charm_Notch|Boss_Geo-(Massive|Gorgeous)|World_Sense|Lumafly_Escape|mushroom|divine_|.*_Map(-|$))"
)
OPTIONAL_STEPS = set(
    """
    elderbug quill myla Hunter's_Journal zote1 zote2 cloth1 cloth2 quirrel_spa quirrel_lake mines_lift salubra_3
    salubra_4 salubra_all pins pleasure_house path_of_pain flower_elder flower_god nailsmith happy_couple jiji attuned pantheon5
    bindings ordeal ascended radiant bindings5 journal
    """.split()
)
# These only give Essence. The Seer's last gifts, which do count, take this much of it.
ESSENCE_ONLY = re.compile(r"^(Whispering_Root|Boss_Essence-(Failed_Champion|Soul_Tyrant|Lost_Kin|White_Defender)|gpz$)")
ESSENCE_FOR_COMPLETION = 2400
