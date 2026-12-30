"""Turns the randomizer's logic into lists of ways.

The randomizer describes how to reach a place by a formula, such as

    (Town[left1] | Town[right1]) + LEFTCLAW

The result is a list of ways. Each way is a set of parts that all have to be true, and each part is a pair:
"""

import re

NODE = "n"  # ... of NODE and a place to come from,
FLAG = "f"  # ... FLAG and something to have or to have done,
ANYWHERE = "r"  # ... or ANYWHERE and a place that only has to be within reach

TOKEN = re.compile(r"\s*(\$?[A-Za-z0-9_'\-]+(?:\[[^\]]*\])?(?:(?:[<>=])\$?[A-Za-z0-9_]+(?:\[[^\]]*\])?)?|[|+?()/*])")

# Tricks and settings of the randomizer that a normal game does without
NEVER = set(
    """
    FALSE NONE ACIDSKIPS BACKGROUNDPOGOS COMPLEXSKIPS CURSED DAMAGEBOOSTS DANGEROUSSKIPS DARKROOMS DIFFICULTSKIPS
    ENEMYPOGOS FIREBALLSKIPS FULLAREARANDO INFECTIONSKIPS ITEMRANDO MAPAREARANDO OBSCURESKIPS PRECISEMOVEMENT
    PROFICIENTCOMBAT SHADESKIPS SPIKETUNNELS $SHADESKIP $SHRIEKPOGO $SLOPEBALL $TAKEDAMAGE $WARPTOSTART $WARPTOBENCH
    $StartLocation
    """.split()
)
# What everybody can do from the start
ALWAYS = set(
    """
    TRUE ANY LEFTSLASH RIGHTSLASH UPSLASH FOCUS SWIM RANDOMELEVATORS=0 NOFLOWER=FALSE Upslash Leftslash Rightslash Focus
    $ANY $BENCHRESET $HOTSPRINGRESET $FLOWERGET $STAGSTATEMODIFIER $CASTSPELL
    """.split()
)


def tokenize(text):
    tokens, at = [], 0
    while text[at:].strip():
        match = TOKEN.match(text, at)
        if not match:
            raise ValueError(f"Cannot read {text[at:at + 40]!r} in {text[:80]!r}")
        tokens.append(match.group(1))
        at = match.end()
    return tokens


class Parser:
    """Makes a tree out of a formula. A leaf is ("t", name); the other nodes start with their sign: | + ? / *"""

    def __init__(self, text):
        self.text = text
        self.tokens = tokenize(text)
        self.at = 0

    def parse(self):
        tree = self.any_of()
        if self.peek() is not None:
            raise ValueError(f"Did not expect {self.tokens[self.at:]} in {self.text!r}")
        return tree

    def peek(self):
        return self.tokens[self.at] if self.at < len(self.tokens) else None

    def take(self):
        self.at += 1
        return self.tokens[self.at - 1]

    def any_of(self):
        return self.list_of("|", self.all_of)

    def all_of(self):
        return self.list_of("+", self.first_known)

    def list_of(self, sign, part):
        parts = [part()]
        while self.peek() == sign:
            self.take()
            parts.append(part())
        return parts[0] if len(parts) == 1 else (sign, parts)

    def first_known(self):
        """a ? b means: a if there is such a thing, else b."""
        part = self.single()
        if self.peek() != "?":
            return part
        self.take()
        return ("?", part, self.first_known())

    def single(self):
        token = self.take()
        if token == "(":
            tree = self.any_of()
            if self.take() != ")":
                raise ValueError(f"Missing bracket in {self.text!r}")
        elif token == "*":  # the logic of another location
            tree = ("*", self.take())
        else:
            tree = ("t", token)
        if self.peek() == "/":  # the place only has to be within reach
            self.take()
            tree = ("/", tree)
        return tree


def parse(text):
    return Parser(text).parse()


def replace(tree, name, new):
    """The same tree with another one in place of a name."""
    kind = tree[0]
    if kind == "t":
        return new if tree[1] == name else tree
    if kind in "|+":
        return (kind, [replace(part, name, new) for part in tree[1]])
    if kind == "?":
        return ("?", replace(tree[1], name, new), replace(tree[2], name, new))
    if kind == "/":
        return ("/", replace(tree[1], name, new))
    return tree


def without_detours(ways):
    """Drops every way that asks for more than another one does."""
    kept = []
    for way in sorted(set(ways), key=len):
        if not any(shorter <= way for shorter in kept):
            kept.append(way)
    return kept


class Logic:
    """All formulas of the game, as trees."""

    def __init__(self, places, locations, macros, waypoints):
        self.places = {name: parse(text) for name, text in places.items()}  # nodes and waypoints
        self.locations = {name: parse(text) for name, text in locations.items()}
        self.macros = {name: parse(text) for name, text in macros.items()}
        self.waypoints = waypoints  # things to have done; the other places are nodes to be at
        self.nodes = {name for name in self.places if name not in waypoints}
        self.unknown = set()

    def table_with(self, name):
        for table in (self.places, self.locations):
            if name in table:
                return table
        raise KeyError(f"The logic has no {name}")

    def ways(self, tree):
        kind = tree[0]
        if kind == "|":
            return without_detours([way for part in tree[1] for way in self.ways(part)])
        if kind == "+":
            ways = [frozenset()]
            for part in tree[1]:
                more = self.ways(part)
                ways = without_detours([a | b for a in ways for b in more])
                if not ways:
                    return []
            return ways
        if kind == "?":
            is_known = tree[1][1] in self.places or tree[1][1] in self.macros
            return self.ways(tree[1] if is_known else tree[2])
        if kind == "/":
            return without_detours(
                [
                    frozenset((ANYWHERE, name) if part == NODE else (part, name) for part, name in way)
                    for way in self.ways(tree[1])
                ]
            )
        if kind == "*":
            return self.ways(self.locations[tree[1]])
        return self.ways_of_name(tree[1])

    def ways_of_name(self, name):
        def needs(flag):
            return [frozenset([(FLAG, flag)])]

        base = name.split("[")[0] if name[0] == "$" else name
        if base in NEVER or name in NEVER:
            return []
        if base in ALWAYS or name in ALWAYS:
            return [frozenset()]
        if name.startswith("Bench-") and name not in self.places:
            return []
        if name in self.macros:
            return self.ways(self.macros[name])
        if base == "$EQUIPPEDCHARM":
            return needs("CHARM:" + name.split("[")[1][:-1])
        if base == "$LIFEBLOOD":
            return needs("LIFEBLOOD_N")
        if base == "$DEFAULTSTATE":
            return needs("START")
        if "NOTCHES>" in name:
            return []
        if name in self.waypoints:
            return needs("WP:" + name)
        if name in self.nodes:
            return [frozenset([(NODE, name)])]
        if name[0] == "$":
            self.unknown.add(name)
            return []
        return needs(name)
