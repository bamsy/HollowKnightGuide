using System;
using System.Collections.Generic;
using System.Linq;

namespace HollowGuide.Sim
{
    /// <summary>The percentage on the save, counted the way the game does in PlayerData.CountGameCompletion.</summary>
    static class Completion
    {
        const int Everything = 112;
        const int Charms = 40;
        const int Kingsoul = 36;

        static readonly string[] OnePercent =
        {
            "killedFalseKnight",
            "hornet1Defeated",
            "hornetOutskirtsDefeated",
            "killedMantisLord",
            "killedMageLord",
            "killedDungDefender",
            "killedBlackKnight",
            "killedInfectedKnight",
            "killedMimicSpider",
            "killedMegaJellyfish",
            "killedTraitorLord",
            "killedJarCollector",
            "killedBigFly",
            "killedMawlek",
            "killedHiveKnight",
            "colosseumBronzeCompleted",
            "colosseumSilverCompleted",
            "colosseumGoldCompleted",
            "killedGhostAladar",
            "killedGhostHu",
            "killedGhostXero",
            "killedGhostMarkoth",
            "killedGhostNoEyes",
            "killedGhostMarmu",
            "killedGhostGalien",
            "hasCyclone",
            "hasDashSlash",
            "hasUpwardSlash",
            "lurienDefeated",
            "hegemolDefeated",
            "monomonDefeated",
            "hasDreamNail",
            "dreamNailUpgraded",
            "mothDeparted",
            "killedGrimm",
            "killedNightmareGrimm",
            "hasGodfinder",
        };
        static readonly string[] TwoPercent =
        {
            "hasDash",
            "hasWalljump",
            "hasDoubleJump",
            "hasAcidArmour",
            "hasSuperDash",
            "hasShadowDash",
            "hasKingsBrand",
        };

        /// <summary>One percent for each level, up to the number.</summary>
        static readonly Dictionary<string, int> Levels = new Dictionary<string, int>
        {
            { "fireballLevel", 2 },
            { "quakeLevel", 2 },
            { "screamLevel", 2 },
            { "nailSmithUpgrades", 4 },
        };

        public static void Check(World world, PlayReport report)
        {
            var save = world.Save;
            var missing = new List<string>();
            int percent = 0;
            Action<string, int, int> count = (what, got, want) =>
            {
                percent += Math.Min(got, want);
                if (got < want)
                    missing.Add($"{what} {got}/{want}");
            };

            foreach (string field in OnePercent)
                count(field, save[field], 1);
            foreach (string field in TwoPercent)
                count(field, 2 * save[field], 2);
            foreach (var level in Levels)
                count(level.Key, save[level.Key], level.Value);
            for (int charm = 1; charm <= Charms; charm++)
                count("charm " + charm, charm == Kingsoul ? save["royalCharmState"] / 3 : save["gotCharm_" + charm], 1);
            count("masks", world.Masks - 5, 4);
            count("vessels", save["MPReserveMax"] / 33, 3);
            for (int door = 1; door <= 4; door++)
                count("pantheon " + door, save.PantheonDoor(door, "completed") ? 1 : 0, 1);

            Console.WriteLine($"completion {percent}% of {Everything}%");
            if (percent != Everything)
                report.Problem("missing for completion: " + string.Join(", ", missing));
        }
    }
}
