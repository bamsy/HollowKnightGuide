using System.Collections.Generic;
using System.Linq;

namespace HollowGuide
{
    /// <summary>
    /// The blue door in the Abyss lights one lamp for each lifeblood mask and opens at the 14th. This works out whether
    /// the player's charms can bring that many.
    /// </summary>
    public static class Lifeblood
    {
        public const int MasksNeeded = 14;
        public const string DoorNode = "Abyss_06_Core[left1]";
        public const string RoomBehindDoor = "Abyss_08";

        /// <summary>Charms to wear, and how many lifeblood masks they make after a rest.</summary>
        public class Loadout
        {
            public List<int> Charms = new List<int>();
            public int Masks;
        }

        public static bool DoorOpens(ISave save)
        {
            return save.Has("blueVineDoor") || save.Value("healthBlue") >= MasksNeeded;
        }

        /// <summary>The charms that give the most lifeblood masks within the player's notches.</summary>
        public static Loadout BestCharms(ISave save)
        {
            // Fragile Heart helps because Joni's Blessing turns its two extra masks into lifeblood as well.
            int[] useful = { Charms.JonisBlessing, Charms.LifebloodHeart, Charms.FragileHeart };
            var best = new Loadout();
            for (int choice = 1; choice < 1 << useful.Length; choice++)
            {
                var charms = useful.Where((_, i) => (choice >> i & 1) > 0).ToList();
                if (!charms.All(c => Charms.Usable(save, c)))
                    continue;
                if (charms.Sum(c => Charms.Cost(save, c)) > save.Value("charmSlots"))
                    continue;
                int masks = MasksWith(save, charms);
                if (masks > best.Masks)
                    best = new Loadout { Charms = charms, Masks = masks };
            }
            return best;
        }

        static int MasksWith(ISave save, List<int> charms)
        {
            int masks = charms.Contains(Charms.LifebloodHeart) ? 2 : 0;
            if (charms.Contains(Charms.JonisBlessing))
            {
                int health = save.Value("maxHealthBase") + (charms.Contains(Charms.FragileHeart) ? 2 : 0);
                masks += health * 14 / 10;
            }
            return masks;
        }
    }
}
