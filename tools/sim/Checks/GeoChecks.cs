using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace HollowGuide.Sim
{
    /// <summary>When the guide sends the player to buy, sell or earn, and to get lifeblood for the blue door.</summary>
    static class GeoChecks
    {
        /// <summary>A save that has done everything up to a certain step.</summary>
        class Midgame : Situation
        {
            public readonly HashSet<string> Marked;
            public Leg Leg;

            /// <param name="upTo">Everything before this step is done...</param>
            /// <param name="stillOpen">...except these.</param>
            public Midgame(string upTo, int geo, int ore, int nail, params string[] stillOpen)
                : base(
                    "hasWalljump",
                    "hasDash",
                    "hasDoubleJump",
                    "hasSuperDash",
                    "hasDreamNail",
                    "hasLantern",
                    "openedCityGate",
                    "openedRestingGrounds",
                    "openedRuins1",
                    "openedRuins2",
                    "openedCrossroads",
                    "openedTown",
                    "openedTownBuilding",
                    "openedDeepnest",
                    "quakeLevel"
                )
            {
                Save["dreamOrbs"] = 648;
                Save["geo"] = geo;
                Save["ore"] = ore;
                Save["nailSmithUpgrades"] = nail;
                var before = Guide.Steps.Select(x => x.Id).TakeWhile(x => x != upTo);
                Marked = new HashSet<string>(before.Except(stillOpen));
            }

            /// <summary>What to do from here, such as "nail2" or "nail2 sell Ruins1_05b".</summary>
            public string Now(string from)
            {
                Leg = Next(from, marked: Marked);
                if (Leg == null)
                    return "nothing";
                if (Leg.Stop == StopKind.None)
                    return Leg.Step.Id;
                string at = Leg.Stop == StopKind.SellRelics ? " " + Leg.StopAt.Scene : "";
                return Leg.Step.Id + " " + Name(Leg.Stop) + at;
            }
        }

        const string Deepnest = "Deepnest_30[left1]";
        const string RestingGrounds = "RestingGrounds_09[door_stagExit]";
        const string SlysShop = "Room_shop[left1]";
        const string Dirtmouth = "Town[left1]";

        public static void Run()
        {
            NailUpgrades();
            ShopKeyAndShops();
            LegEater();
            BlueDoor();
            FarmsAreSafe();
        }

        static void NailUpgrades()
        {
            var now = new Midgame("nosk", 1389, 1, 1, "nail2");
            Check.Same("an affordable late nail upgrade comes before the rest of Deepnest", now.Now(Deepnest), "nail2");

            now = new Midgame("glade", 1389, 2, 1, "nail2");
            now.Save.SetRelics(0, 2, 2, 0);
            Check.Same(
                "the Seer's Pale Ore first when it makes one trip do for two upgrades",
                now.Now(RestingGrounds),
                "glade"
            );

            now = new Midgame("glade", 700, 1, 1, "nail2");
            now.Save.SetRelics(1, 0, 0, 0);
            Check.Same("relics are sold when the geo is short", now.Now(RestingGrounds), "nail2 sell Ruins1_05b");
            Check.Note(now.Leg.StopText);
            now.Save["geo"] = 900;
            bool over = Guide.StopIsOver(now.Leg, now.Save);
            Check.Same("but not with enough geo in hand", now.Now(RestingGrounds) + " " + over, "nail2 True");

            now = new Midgame("glade", 600, 1, 1, "nail2");
            Check.Same("200 geo short and no relics: earn it", now.Now(RestingGrounds), "nail2 earn");
            Check.Note($"{now.Leg.StopAt.Scene}: {now.Leg.StopText}");

            now = new Midgame("soul_nail3", 100, 2, 2);
            bool goesOn = !now.Now("RestingGrounds_07[right1]").StartsWith("soul_nail3");
            Check.Same("far too short: go on with the route", goesOn ? "on" : "soul_nail3", "on");
            var saving = now.Guide.SavingFor(now.Save, Situation.None, now.Marked);
            Check.Same("and say what is being saved for", saving?.Id ?? "none", "soul_nail3");
        }

        static void ShopKeyAndShops()
        {
            var now = new Midgame("elegant", 300, 0, 3);
            now.Save["gaveSlykey"] = 1;
            now.Save.SetRelics(0, 0, 0, 1);
            Check.Same("the same goes for a shop", now.Now(Dirtmouth), "elegant sell Ruins1_05b");
            now.Save["geo"] = 800;
            Check.Same("which you walk into with enough geo", now.Now(Dirtmouth), "elegant");

            // A long list of open things in the shops: the key goes to Sly first, then everything that can be paid for.
            now = new Midgame(
                "lighthouse",
                7640,
                3,
                3,
                "sly_key",
                "sly_3",
                "sly_v2",
                "sly_4",
                "salubra_4",
                "elegant",
                "sly_charms",
                "pins"
            );
            now.Save.Set(
                1,
                "hasSlykey",
                "hasTramPass",
                "slyShellFrag1",
                "slyShellFrag2",
                "slyVesselFrag1",
                "salubraNotch1",
                "salubraNotch2",
                "salubraNotch3"
            );
            now.Save["charmsOwned"] = 31;
            Check.Same("the Shopkeeper's Key goes to Sly", now.Now(Dirtmouth), "sly_key");

            now.Save["gaveSlykey"] = 1;
            var bought = new List<string>();
            for (int i = 0; i < 5; i++)
            {
                string step = now.Now(SlysShop);
                if (now.Leg == null || now.Leg.Step.Scene != "Room_shop")
                    break;
                bought.Add(step);
                now.Save.Fulfil(now.Leg.Step.Done);
                now.Save["geo"] -= now.Leg.Step.Price;
            }
            bought.Sort(StringComparer.Ordinal);
            Check.Same(
                "and everything else is bought on the same visit",
                string.Join(" ", bought),
                "elegant sly_3 sly_4 sly_charms sly_v2"
            );
            now.Save["geo"] = 3000;
            Check.Same("then Iselda next door", now.Now(SlysShop), "pins");
            now.Save["geo"] = 300;
            Check.Same("but not without the geo", now.Now(SlysShop) == "pins" ? "pins" : "on", "on");
        }

        static void LegEater()
        {
            var now = new Situation("gotCharm_23", "gotCharm_24", "gotCharm_25");
            Func<bool> done = () => now.Guide.IsDone(now.Step("leg_eater2"), now.Save, Situation.None);
            bool whole = done();
            now.Save["brokenCharm_24"] = 1;
            Check.Same("a broken Fragile charm brings Leg Eater back", whole + " " + done(), "True False");
        }

        static void BlueDoor()
        {
            var now = new Midgame("grubs_all", 0, 0, 4);
            now.Marked.Remove("Lifeblood_Core");
            now.Marked.Add("Arcane_Egg-Lifeblood_Core");
            now.Save.Set(
                1,
                "abyssLighthouse",
                "hasShadowDash",
                "hasKingsBrand",
                "hasTramPass",
                "gotCharm_8",
                "gotCharm_23",
                "openedHiddenStation"
            );
            now.Save.Set(2, "screamLevel", "fireballLevel", "quakeLevel", "charmCost_8", "charmCost_23");
            now.Save["charmCost_27"] = 4;
            now.Save["charmSlots"] = 8;
            now.Save["maxHealthBase"] = 8;
            Func<string> core = () =>
            {
                string step = now.Now("Abyss_06_Core[bot1]");
                return step.StartsWith("Lifeblood_Core") ? step : "on";
            };

            Check.Same("the blue door waits without Joni's Blessing", core(), "on");
            now.Save["gotCharm_27"] = 1;
            Check.Same("with it: first to a bench for the charms", core(), "Lifeblood_Core blue");
            Check.Note(now.Leg.StopText);
            now.Save["healthBlue"] = 13;
            Check.Same("13 lifeblood masks are not enough", core(), "Lifeblood_Core blue");
            var stop = now.Leg;
            now.Save["healthBlue"] = 14;
            Check.Same("14 are", core() + " " + Guide.StopIsOver(stop, now.Save), "Lifeblood_Core True");
            now.Save["healthBlue"] = 0;
            now.Save["blueVineDoor"] = 1;
            Check.Same("and the door stays open", core(), "Lifeblood_Core");
            now.Save["blueVineDoor"] = 0;
            now.Save["brokenCharm_23"] = 1;
            Check.Same("8 masks without Fragile Heart are too few", core(), "on");
            now.Save["maxHealthBase"] = 9;
            Check.Same("9 masks are just enough", core(), "Lifeblood_Core blue");
            Check.Note(now.Leg.StopText);
        }

        static void FarmsAreSafe()
        {
            var farms = JObject.Parse(Program.GuideJson)["farms"];
            Check.That(
                $"no spikes to speak of in the {farms.Count()} rooms for earning geo",
                farms.Count() > 12 && farms.All(x => (int)x["spikes"] <= 30 && (string)x["scene"] != "Deepnest_42")
            );
        }
    }
}
