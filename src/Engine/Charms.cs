using System;
using System.Collections.Generic;

namespace HollowGuide
{
    /// <summary>The game's charm numbers, and which charms are good all-round choices for a fight.</summary>
    public static class Charms
    {
        public const int LifebloodHeart = 8;
        public const int FragileHeart = 23;
        public const int FragileGreed = 24;
        public const int FragileStrength = 25;
        public const int JonisBlessing = 27;

        // Best first.
        static readonly int[] ForFights = { FragileStrength, FragileHeart, 32, 19, 13, 18, 20, 33, LifebloodHeart, 14 };

        static readonly Dictionary<int, string> Names = new Dictionary<int, string>
        {
            { LifebloodHeart, "Lifeblood Heart" },
            { 13, "Mark of Pride" },
            { 14, "Steady Body" },
            { 18, "Longnail" },
            { 19, "Shaman Stone" },
            { 20, "Soul Catcher" },
            { FragileHeart, "Heart" },
            { FragileGreed, "Greed" },
            { FragileStrength, "Strength" },
            { JonisBlessing, "Joni's Blessing" },
            { 32, "Quick Slash" },
            { 33, "Spell Twister" },
        };

        /// <summary>The name of a charm the guide recommends. Fragile charms are called by what they are now.</summary>
        public static string Name(ISave save, int charm)
        {
            if (!CanBreak(charm))
                return Names[charm];
            return (IsUnbreakable(save, charm) ? "Unbreakable " : "Fragile ") + Names[charm];
        }

        public static bool CanBreak(int charm)
        {
            return charm >= FragileHeart && charm <= FragileStrength;
        }

        static bool IsUnbreakable(ISave save, int charm)
        {
            string name =
                charm == FragileHeart ? "Health"
                : charm == FragileGreed ? "Greed"
                : "Strength";
            return save.Has("fragile" + name + "_unbreakable");
        }

        /// <summary>The player owns this charm and it is not broken.</summary>
        public static bool Usable(ISave save, int charm)
        {
            return save.Has("gotCharm_" + charm) && !(CanBreak(charm) && save.Has("brokenCharm_" + charm));
        }

        public static int Cost(ISave save, int charm)
        {
            return save.Value("charmCost_" + charm);
        }

        public static bool Worn(ISave save, int charm)
        {
            return save.Has("equippedCharm_" + charm);
        }

        /// <summary>The best of the player's charms for a fight that fit into the notches together.</summary>
        public static List<int> PickForFight(ISave save)
        {
            var picked = new List<int>();
            int notches = save.Value("charmSlots");
            foreach (int charm in ForFights)
            {
                int cost = Cost(save, charm);
                if (!Usable(save, charm) || cost > notches)
                    continue;
                picked.Add(charm);
                notches -= cost;
            }
            return picked;
        }
    }
}
