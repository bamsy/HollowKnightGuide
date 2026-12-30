using System.Collections.Generic;

namespace HollowGuide
{
    /// <summary>Puts the way out of a room into words.</summary>
    public static class Directions
    {
        /// <summary>The names on the stag's own list of stations.</summary>
        static readonly Dictionary<string, string> StationNames = new Dictionary<string, string>
        {
            { "Room_Town_Stag_Station", "Dirtmouth" },
            { "Crossroads_47", "Forgotten Crossroads" },
            { "Fungus1_16_alt", "Greenpath" },
            { "Fungus2_02", "Queen's Station" },
            { "Fungus3_40", "Queen's Gardens" },
            { "Ruins1_29", "City Storerooms" },
            { "Ruins2_08", "King's Station" },
            { "RestingGrounds_09", "Resting Grounds" },
            { "Deepnest_09", "Distant Village" },
            { "Abyss_22", "Hidden Station" },
            { "Cliffs_03", "Stag Nest" },
        };

        /// <summary>What to do in this room to get on with the leg.</summary>
        public static string For(Leg leg, Guide guide, string scene, ISave save)
        {
            if (leg.ExitNode == null)
                return ForGoalInRoom(leg.Stop);

            string area = guide.AreaOf(Guide.SceneOf(leg.NextNode));
            string to = string.IsNullOrEmpty(area) || area == guide.AreaOf(scene) ? "" : " to " + area;
            string rooms = leg.Rooms <= 1 ? "Next room." : leg.Rooms + " rooms to go.";
            return Exit(leg, to, save) + ". " + rooms;
        }

        static string ForGoalInRoom(StopKind stop)
        {
            switch (stop)
            {
                case StopKind.SellRelics:
                    return "Lemm is in this room.";
                case StopKind.EarnGeo:
                    return "Beat the enemies in this room.";
                case StopKind.Bench:
                case StopKind.Lifeblood:
                    return "The bench is in this room.";
                default:
                    return "It is in this room.";
            }
        }

        static string Exit(Leg leg, string to, ISave save)
        {
            string node = leg.ExitNode,
                gate = Guide.GateOf(node);
            if (node == Guide.StagNode)
                return StagRide(leg, save);
            if (node.Contains("Elevator"))
                return "Ride the lift " + (node.EndsWith("Up") ? "up" : "down");
            if (node.Contains("Tram"))
                return "Take the tram" + to;
            if (node.Contains("Warp"))
                return "Use the warp" + to;
            if (gate == null)
                return "Leave this room" + to;
            if (gate.StartsWith("left"))
                return "Leave on the LEFT" + to;
            if (gate.StartsWith("right"))
                return "Leave on the RIGHT" + to;
            if (gate.StartsWith("top"))
                return "Go UP and out the top" + to;
            if (gate.StartsWith("bot"))
                return "Drop DOWN through the floor exit" + to;
            return "Go through the door" + to;
        }

        /// <summary>
        /// The arrow shows ordinary exits. Stags, lifts, trams and warps need words even on the slim panel.
        /// </summary>
        public static bool NeedsWords(Leg leg)
        {
            string node = leg.ExitNode;
            return node != null
                && (
                    node == Guide.StagNode
                    || node.Contains("Elevator")
                    || node.Contains("Tram")
                    || node.Contains("Warp")
                );
        }

        /// <summary>What to do at a stag bell: names the station to pick.</summary>
        public static string StagRide(Leg leg, ISave save)
        {
            int bell = leg.Path.IndexOf(Guide.StagNode);
            string station =
                bell >= 0 && bell + 1 < leg.Path.Count ? Guide.SceneOf(leg.Path[bell + 1]) : leg.Step.Scene;
            string name;
            StationNames.TryGetValue(station ?? "", out name);
            if (name == "Stag Nest" && !save.Has("openedStagNest"))
                return "Ring the bell and talk to the stag: he now remembers his old home. Then pick Stag Nest on his list";
            return "Ring the bell and take the stag" + (name == null ? "" : " to " + name);
        }
    }
}
