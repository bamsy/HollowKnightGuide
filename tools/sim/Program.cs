using System;
using System.IO;

namespace HollowGuide.Sim
{
    /// <summary>
    /// Tests the guide without the game. Usage:
    ///   sim checks                 single situations, such as a gate that is still shut
    ///   sim rooms                  the way through every room
    ///   sim play [options]         the whole route from start to end, see <see cref="PlayOptions"/>
    /// The exit code is the number of problems found.
    /// </summary>
    static class Program
    {
        public static readonly string Repository = "/g";

        static int Main(string[] args)
        {
            switch (args.Length > 0 ? args[0] : "")
            {
                case "checks":
                    ButtonChecks.Run();
                    ObstacleChecks.Run();
                    DirectionChecks.Run();
                    GeoChecks.Run();
                    DivineChecks.Run();
                    StoryChecks.Run();
                    return Check.Failed;
                case "rooms":
                    RoomChecks.Run();
                    return Check.Failed;
                case "play":
                    return new Playthrough(LoadGuide(), new PlayOptions(args)).Run();
                default:
                    Console.WriteLine("Usage: sim checks | rooms | play [options]");
                    return 1;
            }
        }

        public static string GuideJson
        {
            get { return File.ReadAllText(Repository + "/src/Data/guide.json"); }
        }

        /// <summary>A fresh guide: it keeps some results, so checks should not share one.</summary>
        public static Guide LoadGuide()
        {
            return new Guide(GuideJson);
        }
    }

    /// <summary>Prints one line for each thing that is checked, and counts the failures.</summary>
    static class Check
    {
        public static int Failed { get; private set; }

        public static void That(string what, bool ok)
        {
            if (!ok)
                Failed++;
            Console.WriteLine((ok ? "ok   " : "FAIL ") + what);
        }

        public static void Same(string what, string got, string want)
        {
            That(what + ": " + got, got == want);
        }

        /// <summary>Something to read, without a right or wrong.</summary>
        public static void Note(string text)
        {
            Console.WriteLine("     " + text);
        }
    }
}
