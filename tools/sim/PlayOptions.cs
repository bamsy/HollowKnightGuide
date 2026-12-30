using System.Linq;

namespace HollowGuide.Sim
{
    /// <summary>How the simulated player behaves.</summary>
    class PlayOptions
    {
        /// <summary>"poor": starts without geo and pays for everything.</summary>
        public readonly bool Poor;

        /// <summary>"broke": poor, and finds very little.</summary>
        public readonly bool Broke;

        /// <summary>"late": has geo only once in a while.</summary>
        public readonly bool Late;

        /// <summary>"nocornifer": Cornifer has left every area before the player gets there.</summary>
        public readonly bool NoCornifer;

        /// <summary>"nolevers": shut arena gates stay shut unless a step opens them.</summary>
        public readonly bool NoLevers;

        /// <summary>"wander 1": walks off to some other place after every third step or so.</summary>
        public readonly bool Wanders;

        /// <summary>"skips 1": skips about every sixth step.</summary>
        public readonly bool Skips;

        /// <summary>"needed": leaves out everything the guide calls optional.</summary>
        public readonly bool OnlyNeeded;

        /// <summary>"-v": prints every step.</summary>
        public readonly bool Verbose;

        /// <summary>The number after "wander" or "skips". Each one gives a different player.</summary>
        public readonly int Seed = 1;

        public PlayOptions(string[] args)
        {
            Broke = args.Contains("broke");
            Poor = Broke || args.Contains("poor");
            Late = args.Contains("late");
            NoCornifer = args.Contains("nocornifer");
            NoLevers = args.Contains("nolevers");
            Wanders = args.Contains("wander");
            Skips = args.Contains("skips");
            OnlyNeeded = args.Contains("needed");
            Verbose = args.Contains("-v");
            foreach (string arg in args)
                if (int.TryParse(arg, out int seed))
                    Seed = seed;
        }
    }
}
