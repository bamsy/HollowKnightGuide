using System;
using System.Collections.Generic;
using System.Linq;

namespace HollowGuide.Sim
{
    /// <summary>
    /// What the player is told on the way: hidden exits, stag stations, Crystal Heart, Cornifer or Iselda.
    /// </summary>
    static class DirectionChecks
    {
        public static void Run()
        {
            Cornifer();
            HiddenExits();
            CrystalHeart();
            Gorb();
            StagNest();
            StationNames();
            NoStagToWhereYouAre();
        }

        static void Cornifer()
        {
            var guide = Program.LoadGuide();
            var map = guide.Steps.First(x => x.Id == "Fungal_Wastes_Map");
            var early = new FakeSave();
            var late = new FakeSave("corn_fungalWastesLeft") { ["geo"] = 500 };
            Func<FakeSave, string, int, bool> isSoldIn = (save, scene, price) =>
            {
                guide.Next(save, new Place("Town", null, new[] { 50f, 10f }), Situation.None, Situation.None, null);
                return map.Scene == scene && map.Price == price;
            };
            Check.That(
                "maps move to Iselda when Cornifer has left, and back for another save",
                isSoldIn(early, "Fungus2_18", 0)
                    && isSoldIn(late, "Room_mapper", 100)
                    && isSoldIn(late, "Room_mapper", 100)
                    && isSoldIn(early, "Fungus2_18", 0)
                    && map.Text.EndsWith("Cornifer")
            );
        }

        static Situation BeforeBlueLake()
        {
            return new Situation("hasWalljump", "hasDash", "hasSuperDash", "killedBigFly");
        }

        static void HiddenExits()
        {
            var now = BeforeBlueLake();
            Func<string, string> trick = from => now.Guide.Trick(now.Route("Rancid_Egg-Blue_Lake", from));
            string hidden = trick("Crossroads_04[door_charmshop]"),
                elsewhere = trick("Crossroads_19[right1]");
            Check.That(
                $"the hidden way to the Blue Lake is explained in that room only: {hidden} / {elsewhere}",
                hidden.Contains("hidden") && elsewhere == ""
            );
        }

        static void CrystalHeart()
        {
            var now = BeforeBlueLake();
            var named = new List<string>();
            foreach (string node in now.Guide.Nodes)
            {
                string scene = Guide.SceneOf(node);
                if (Guide.GateOf(node) == null || now.Guide.AreaOf(scene) == null)
                    continue;
                var reach = now.Guide.Search(now.Save, Place.AtNode(node), true);
                foreach (var step in now.Guide.Steps.Where(x => x.Scene == scene))
                {
                    var leg = now.Guide.Route(step, reach, scene, now.Save);
                    if (leg != null && leg.ExitNode == null && leg.CrystalHeart != null)
                        named.Add(step.Id + " " + leg.CrystalHeart);
                }
            }
            Check.Note("Crystal Heart named for: " + string.Join(", ", named.Distinct()));
        }

        static void Gorb()
        {
            var now = new Situation(
                "hasWalljump",
                "hasDash",
                "hasDoubleJump",
                "hasSuperDash",
                "hasDreamNail",
                "fireballLevel"
            );
            Func<string, Leg> from = node => now.Route("Boss_Essence-Gorb", node);
            var town = from("Town[door_bretta]");
            var pass = from("Tutorial_01[right1]");
            var cliffs = from("Cliffs_02[bot1]");
            Check.That(
                "to Gorb: the cliff at the left of Dirtmouth is explained",
                town?.ExitNode == "Town[left1]" && now.Guide.Trick(town).Contains("climb the cliff")
            );
            Check.That(
                "  then the winding way through King's Pass",
                pass?.ExitNode == "Tutorial_01[top2]" && now.Guide.Trick(pass).Contains("very bottom")
            );
            Check.That(
                "  then the wall, and where he sits",
                cliffs != null
                    && cliffs.ExitNode == null
                    && now.Guide.NextObstacle(cliffs, now.Save) != null
                    && cliffs.Step.Hint.Contains("big rock")
            );
        }

        /// <summary>Every station but the Queen's Gardens and the Stag Nest is open.</summary>
        static Situation AlmostAllStations()
        {
            return new Situation(
                "hasWalljump",
                "hasDash",
                "hasDoubleJump",
                "hasSuperDash",
                "hasAcidArmour",
                "openedTown",
                "openedTownBuilding",
                "openedCrossroads",
                "openedGreenpath",
                "openedFungalWastes",
                "openedRuins1",
                "openedRuins2",
                "openedRestingGrounds",
                "openedDeepnest",
                "openedHiddenStation"
            );
        }

        static void StagNest()
        {
            foreach (string id in new[] { "Vessel_Fragment-Stag_Nest", "Stag_Nest_Stag" })
            {
                var now = AlmostAllStations();
                Func<bool, Leg> go = lenient => now.Route(id, "Ruins2_08[left1]", lenient);
                Check.That(id + " waits while a station is still closed", go(false) == null && go(true) == null);
                now.Save["openedRoyalGardens"] = 1;
                var leg = go(false);
                string text = leg == null ? "" : Directions.StagRide(leg, now.Save);
                Check.That(
                    "  then the stag is asked about it",
                    leg?.ExitNode == Guide.StagNode && text.Contains("remembers") && text.Contains("Stag Nest")
                );
                now.Save["openedStagNest"] = 1;
                Check.That(
                    "  and later simply takes you there",
                    Directions.StagRide(go(false), now.Save) == "Ring the bell and take the stag to Stag Nest"
                );
            }
        }

        static void StationNames()
        {
            var now = AlmostAllStations();
            now.Save.Set(1, "openedRoyalGardens", "openedStagNest");
            int rides = 0,
                named = 0;
            foreach (var step in now.Guide.Steps.Where(x => !now.Guide.IsDone(x, now.Save, Situation.None)))
            foreach (string from in new[] { "Ruins2_08", "Abyss_22", "Deepnest_09" })
            {
                var leg = now.Route(step.Id, from + "[left1]");
                if (leg == null || leg.ExitNode != Guide.StagNode)
                    continue;
                rides++;
                if (Directions.StagRide(leg, now.Save).Contains(" to "))
                    named++;
                else
                    Check.Note($"no station named: {step.Id} from {from}");
            }
            Check.That($"every stag ride names its station ({named} of {rides})", rides > 50 && named == rides);
        }

        static void NoStagToWhereYouAre()
        {
            var now = AlmostAllStations();
            now.Save.Set(
                1,
                "hasDreamNail",
                "openedRoyalGardens",
                "openedStagNest",
                "openedGardensStagStation",
                "hasLantern",
                "hasTramPass",
                "quakeLevel",
                "fireballLevel",
                "screamLevel",
                "hasKingsBrand"
            );
            int rides = 0,
                wrong = 0;
            var shown = new HashSet<string>();
            foreach (string platform in now.Guide.Nodes.Where(x => x.EndsWith("[door_stagExit]")))
            {
                string scene = Guide.SceneOf(platform);
                foreach (var place in EveryPlaceIn(now.Guide, scene))
                foreach (bool lenient in new[] { false, true })
                {
                    var reach = now.Guide.Search(now.Save, place, lenient);
                    foreach (var step in now.Guide.Steps)
                    {
                        var leg = now.Guide.Route(step, reach, scene, now.Save);
                        if (leg == null || leg.ExitNode != Guide.StagNode)
                            continue;
                        rides++;
                        if (RideMakesSense(leg, scene, now.Save))
                            continue;
                        wrong++;
                        if (shown.Add(step.Id + scene) && shown.Count < 12)
                            Check.Note(
                                $"{step.Id} from {scene}[{place.Gate}]: {Directions.StagRide(leg, now.Save)} "
                                    + $"({string.Join(" > ", leg.Path)})"
                            );
                    }
                }
            }
            Check.That(
                $"nobody is told to take the stag to where they are ({wrong} of {rides})",
                rides > 1000 && wrong == 0
            );

            Func<Place, string> toMarmu = place =>
            {
                var leg = now.Route("Boss_Essence-Marmu", place);
                if (leg == null)
                    return "none";
                bool byStag = leg.ExitNode == Guide.StagNode;
                return (leg.ExitNode ?? "here") + (byStag ? ": " + Directions.StagRide(leg, now.Save) : "");
            };
            string entrance = toMarmu(new Place("Fungus3_40", "right1")),
                station = toMarmu(new Place("Fungus3_40", "door_stagExit")),
                middle = toMarmu(new Place("Fungus3_40", null, new[] { 150f, 14f })),
                elsewhere = toMarmu(new Place("RestingGrounds_09", "door_stagExit"));
            Check.That(
                $"Marmu is in the room of the Queen's Gardens stag: {entrance}, {station}, {middle}; "
                    + $"from the Resting Grounds {elsewhere}",
                entrance == "here" && station == "here" && middle == "here" && elsewhere.EndsWith("to Queen's Gardens")
            );
        }

        /// <summary>By each entrance, and standing at each spot without a known entrance.</summary>
        static List<Place> EveryPlaceIn(Guide guide, string scene)
        {
            var gates = guide.Nodes.Where(x => Guide.SceneOf(x) == scene && Guide.GateOf(x) != null);
            var spots = guide
                .Positions.Where(x => Guide.SceneOf(x.Key) == scene)
                .Select(x => x.Value)
                .Concat(guide.Steps.Where(x => x.Scene == scene && x.Position != null).Select(x => x.Position));
            return gates.Select(x => Place.AtNode(x)).Concat(spots.Select(x => new Place(scene, null, x))).ToList();
        }

        static bool RideMakesSense(Leg leg, string scene, ISave save)
        {
            int bell = leg.Path.IndexOf(Guide.StagNode);
            string to = bell + 1 < leg.Path.Count ? Guide.SceneOf(leg.Path[bell + 1]) : null;
            if (to == null || to == scene || leg.Step.Scene == scene)
                return false;
            return Directions.StagRide(leg, save).Contains(to == "Cliffs_03" ? "Stag Nest" : " to ");
        }
    }
}
