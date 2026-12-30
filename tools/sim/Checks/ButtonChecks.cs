using System.Collections.Generic;

namespace HollowGuide.Sim
{
    /// <summary>The stick clicks: what counts as a tap, a hold and a confirmation.</summary>
    static class ButtonChecks
    {
        public static void Run()
        {
            Press("tap L3 standing still", "..LL...", "SwitchArrow");
            Press("tap R3", "..RR...", "SwitchView");
            Press("hold L3", "LLLLLLLLLLLLLLL...", "Skip");
            Press("hold R3", "RRRRRRRRRRRRRRR...", "MarkDone");
            Press("hold both, uneven press and release", "LLBBBBBBBBBBBBBBRRR..", "Undo");
            Press("brief both", "LBBR..", "");
            Press("half hold R3", "RRRRRRRR..", "");
            Press("two taps", "RR..RR..", "SwitchView,SwitchView");
            Press("map L3", "LL..", "MapPins", mapOpen: true);
            Press("map R3", "RR..", "MapMode", mapOpen: true);
            Press("map long R3", "RRRRRRRRRRRRRR..", "MapMode", mapOpen: true);
            WhileMoving();
            Confirming();
        }

        /// <summary>Each letter is a tenth of a second: L or R for one stick in, B for both.</summary>
        static void Press(string what, string sticks, string want, bool mapOpen = false)
        {
            var clicks = new StickClicks();
            var given = new List<string>();
            for (int i = 0; i < sticks.Length; i++)
            {
                bool left = sticks[i] is 'L' or 'B',
                    right = sticks[i] is 'R' or 'B';
                Collect(given, clicks.Poll(left, right, mapOpen, i * 0.1f));
            }
            Check.Same(what, string.Join(",", given), want);
        }

        static void WhileMoving()
        {
            var clicks = new StickClicks();
            var given = new List<string>();
            for (int i = 0; i < 60; i++)
                Collect(given, clicks.Poll(true, false, false, i * 0.1f, busy: true));
            Check.That("6 second grip while moving does nothing", given.Count == 0);
            for (int i = 60; i < 75; i++)
                Collect(given, clicks.Poll(true, false, false, i * 0.1f));
            Check.That("hold counts from when you stand still", string.Join(",", given) == "Skip");

            clicks = new StickClicks();
            given.Clear();
            for (int i = 0; i < 8; i++)
                Collect(given, clicks.Poll(i is 2 or 3, false, false, i * 0.1f, busy: i < 4));
            Check.That("tap L3 while moving does nothing", given.Count == 0);
        }

        static void Confirming()
        {
            var clicks = new StickClicks();
            var skip = StickClicks.Command.Skip;
            bool first = clicks.Confirm(skip, "a", 0),
                second = clicks.Confirm(skip, "a", 3),
                third = clicks.Confirm(skip, "a", 4),
                otherStep = clicks.Confirm(skip, "b", 5),
                tooLate = clicks.Confirm(skip, "b", 20),
                otherCommand = clicks.Confirm(StickClicks.Command.MarkDone, "b", 21);
            Check.That(
                "skip needs a second hold on the same step, in time",
                second && !first && !third && !otherStep && !tooLate && !otherCommand
            );
        }

        static void Collect(List<string> given, StickClicks.Command command)
        {
            if (command != StickClicks.Command.None)
                given.Add(command.ToString());
        }
    }
}
