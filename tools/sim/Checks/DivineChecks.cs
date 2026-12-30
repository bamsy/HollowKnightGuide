using System;
using System.Collections.Generic;
using System.Linq;

namespace HollowGuide.Sim
{
    /// <summary>
    /// Divine keeps a Fragile charm until she is paid a fortune. Getting it back comes first, the other two charms wait
    /// for the end.
    /// </summary>
    static class DivineChecks
    {
        const string Tent = "Grimm_Divine[left1]";
        const int Plenty = 99999;

        static Situation _now;
        static string _stopText;

        public static void Run()
        {
            _now = new Situation(
                "hasWalljump",
                "hasDash",
                "hasDoubleJump",
                "hasSuperDash",
                "hasShadowDash",
                "hasAcidArmour",
                "hasDreamNail",
                "hasLantern",
                "openedTown",
                "openedTownBuilding",
                "openedCrossroads",
                "openedGreenpath",
                "openedFungalWastes",
                "openedRuins1",
                "openedRuins2",
                "openedRestingGrounds",
                "openedDeepnest",
                "openedHiddenStation",
                "openedRoyalGardens",
                "openedGardensStagStation",
                "openedWaterwaysManhole",
                "openedCityGate",
                "quakeLevel",
                "fireballLevel",
                "hasTramPass",
                "divineInTown",
                "metDivine",
                "gotCharm_23",
                "gotCharm_24",
                "gotCharm_25",
                "colosseumSilverCompleted"
            );
            string story = WaitsWithoutGeo();
            HeldCharmComesFirst(story);
            EarnedAtTheHoppers();
            LegEaterIsNotNeeded();
            EmptyPurse();
            OtherCharms();
            BrokenCharmOrGone();
            PlaceInTheList();
        }

        /// <summary>The next step and what comes before it: "here", "go", "sell" or "earn".</summary>
        static string Next(string from = Tent, HashSet<string> skipped = null, string current = null)
        {
            var leg = _now.Next(from, skipped, current: current);
            if (leg == null)
                return "none";
            if (leg.Stop != StopKind.None)
            {
                _stopText = leg.StopText;
                return leg.Step.Id + " " + Situation.Name(leg.Stop);
            }
            return leg.Step.Id + (leg.ExitNode == null ? " here" : " go");
        }

        /// <summary>With everything else skipped, as at the end of the route.</summary>
        static string NextAtTheEnd()
        {
            var others = _now.Guide.Steps.Select(x => x.Id).Where(x => !x.StartsWith("divine_"));
            return Next(skipped: new HashSet<string>(others));
        }

        static string WaitsWithoutGeo()
        {
            _now.Save["geo"] = 2581;
            string next = Next();
            Check.That("Divine waits while there is other work and no geo: " + next, !next.StartsWith("divine_"));
            return next.Split(' ')[0];
        }

        static void HeldCharmComesFirst(string story)
        {
            _now.Save["gaveFragileHeart"] = 1;
            _now.Save["gotCharm_23"] = 0;
            _now.Save.SetRelics(2, 3, 4, 1);
            _now.Save.AddToList("@benches", "Town");
            string poor = Next(),
                earnText = _stopText,
                fromTown = Next("Town[left1]", current: story);
            _now.Save["geo"] = 5900;
            string withRelics = Next(),
                sellText = _stopText;
            _now.Save["geo"] = 12050;
            _now.Save.SetRelics(0, 0, 0, 0);
            string enough = Next(),
                fromLemm = Next("Ruins1_05b[left1]");
            _now.Save["geo"] = Plenty;
            string rich = Next();
            Check.That(
                $"a charm Divine holds comes first: {poor} (also from Dirtmouth: {fromTown}), then {withRelics}, "
                    + $"then {fromLemm}, {enough}, and no other charm before it: {rich}",
                poor == "divine_heart earn"
                    && fromTown == poor
                    && withRelics == "divine_heart sell"
                    && enough == "divine_heart here"
                    && fromLemm == "divine_heart go"
                    && rich == enough
            );
            Check.Note(earnText);
            Check.Note(sellText);
        }

        static void EarnedAtTheHoppers()
        {
            _now.Save["geo"] = 2660;
            _now.Save.SetRelics(2, 3, 4, 1);
            var starts = new[] { "Town[left1]", Tent, "Deepnest_42[bot1]", "Room_Town_Stag_Station[left1]" };
            var legs = starts.Select(x => _now.Next(x)).ToList();
            Check.Note(legs[0].StopText);
            Check.That(
                "  the geo comes from the hoppers below the Colosseum: "
                    + string.Join(", ", legs.Select(x => x.StopAt?.Scene ?? x.Step.Id + " in " + x.Step.Scene)),
                legs.All(x => x.Stop == StopKind.EarnGeo && x.StopAt.Scene == "Deepnest_East_08")
            );
            _now.Save.SetRelics(0, 0, 0, 0);
        }

        static void LegEaterIsNotNeeded()
        {
            Check.That(
                "  and Leg Eater is not asked for a new one",
                _now.Guide.IsDone(_now.Step("leg_eater"), _now.Save, Situation.None)
                    && _now.Guide.IsDone(_now.Step("leg_eater2"), _now.Save, Situation.None)
            );
        }

        static void EmptyPurse()
        {
            _now.Save["geo"] = 0;
            string next = Next();
            Check.That("  with an empty purse the route goes on: " + next, !next.StartsWith("divine_"));
            string end = NextAtTheEnd();
            Check.That(
                $"  but at the very end it is earned however long it takes: {end}. {_stopText}",
                end == "divine_heart earn"
            );
        }

        static void OtherCharms()
        {
            _now.Save.Set(1, "fragileHealth_unbreakable", "gotCharm_23");
            _now.Save["geo"] = 15500;
            string strength = Next();
            _now.Save["geo"] = 9500;
            string greed = Next();
            _now.Save["geo"] = 500;
            string end = NextAtTheEnd();
            Check.That(
                $"  the others follow when the geo is there ({strength}, {greed}) and at the end ({end})",
                strength == "divine_strength here" && greed == "divine_greed here" && end == "divine_strength earn"
            );
        }

        static void BrokenCharmOrGone()
        {
            _now.Save["geo"] = Plenty;
            _now.Save["brokenCharm_25"] = 1;
            string next = NextAtTheEnd();
            Check.That("  never with a broken charm: " + next, next == "divine_greed here");
            _now.Save["brokenCharm_25"] = 0;
            _now.Save["divineInTown"] = 0;
            next = NextAtTheEnd();
            Check.That("  and not once she has left: " + next, !next.StartsWith("divine_"));
        }

        static void PlaceInTheList()
        {
            Func<string, int> number = id => _now.Guide.Steps.FindIndex(x => x.Id == id);
            int grimm = number("nkg"),
                colosseum = number("colo3"),
                ending = number("ending3"),
                divine = number("divine_strength");
            Check.That(
                "  in the list she comes after everything that brings geo "
                    + $"({grimm}, {colosseum}, {ending} < {divine})",
                divine > grimm && divine > colosseum && divine > ending
            );
        }
    }
}
