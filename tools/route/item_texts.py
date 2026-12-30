"""What the guide says about the items that are fitted in between the hand-written steps."""

AREAS = {
    "Canyon": "Fog Canyon",
    "Wastes": "Fungal Wastes",
    "City": "City of Tears",
    "Basin": "Ancient Basin",
    "Edge": "Kingdom's Edge",
    "Peak": "Crystal Peak",
    "Grounds": "Resting Grounds",
    "Gardens": "Queen's Gardens",
    "Palace": "White Palace",
}

# By the first part of the name; {} is the rest of it.
TITLES = {
    "Grub": "Rescue the grub ({})",
    "Mimic_Grub": "Kill the grub mimic ({})",
    "Whispering_Root": "Dream Nail the whispering root ({}) and collect its Essence",
    "Geo_Chest": "Open the geo chest ({})",
    "Mask_Shard": "Mask Shard ({})",
    "Vessel_Fragment": "Vessel Fragment ({})",
    "Rancid_Egg": "Rancid Egg ({})",
    "Charm_Notch": "Charm Notch ({})",
    "Pale_Ore": "Pale Ore ({})",
    "Wanderer's_Journal": "Wanderer's Journal ({})",
    "Hallownest_Seal": "Hallownest Seal ({})",
    "King's_Idol": "King's Idol ({})",
    "Arcane_Egg": "Arcane Egg ({})",
    "Journal_Entry": "Hunter's Journal entry: {}",
    "Boss_Essence": "Defeat {} (dream warrior)",
    "Boss_Geo": "Defeat {}",
    "Lumafly_Escape": "Open the last Junk Pit chest",
    "World_Sense": "Read the Black Egg Temple tablet (World Sense)",
    "Resting_Grounds_Map": "Buy the Resting Grounds Map from Iselda in Dirtmouth",
}

BENCH_TITLES = {  # names that say where these two are
    "Bench-Bretta": "right of Mantis Village",
    "Bench-Mantis_Village": "behind the Mantis Lords",
}

# By the whole name, or else by its first part
HINTS = {
    "World_Sense": "Go through the egg door and all the way right. It stands just past the bench.",
    "Boss_Essence-Gorb": "He sits on top of the big rock in the left half of this area. Stay high and jump from ledge to"
    " ledge going left, then use the Dream Nail on him.",
    "Mask_Shard-Hive": "It is behind a wall that only a big bee can smash. If the bee is dead, rest at a bench and it"
    " comes back. Take Hiveblood off if you wear it: the bees do not attack you with it on.",
    "Grub-Greenpath_Cornifer": "No ability needed. It is above Cornifer: go back left, climb up, then head right along"
    " the top through the hidden opening. Cut the vine to drop the hanging platform and jump across.",
    "Grub-Greenpath_Journal": "No ability needed. Cut the vine to drop the hanging platform, then jump across.",
    "Mimic_Grub": "Looks like a grub but attacks you. Needed for the Hunter's Journal.",
    "Vessel_Fragment-Basin": "Fountain: donate 3000 geo in total.",
    "Rancid_Egg-Tuk_Defender's_Crest": "Talk to Tuk with Defender's Crest equipped.",
    "Mask_Shard-Bretta": "In Bretta's house after you rescue her.",
    "Boss_Essence": "Use the Dream Nail on the ghost.",
}


def readable(name):
    text = name.replace("_", " ")
    for plain, right in (("Queens", "Queen's"), ("Kingdoms", "Kingdom's"), ("Spirits Glade", "Spirits' Glade")):
        text = text.replace(plain, right)
    return text


def bench_title(name, title):
    area, _, rest = title.partition(" ")
    if name in BENCH_TITLES:
        title = BENCH_TITLES[name]
    elif rest and area in AREAS:
        title = f"{AREAS[area]} {rest}"
    return f"Rest at the bench ({title})"


def title_of(name, benches):
    if name in benches:
        return bench_title(name, benches[name]["title"])
    kind, _, rest = name.partition("-")
    if kind in TITLES:
        return TITLES[kind].format(readable(rest))
    if kind.endswith("_Map"):
        return f"Buy the {readable(kind)} from Cornifer"
    return f"Get {readable(kind)}" + (f" ({readable(rest)})" if rest else "")


def hint_of(name, benches):
    if name in benches:
        return "Costs some geo to open." if benches[name]["costs_geo"] else ""
    return HINTS.get(name) or HINTS.get(name.split("-")[0], "")
