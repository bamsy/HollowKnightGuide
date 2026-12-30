using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace HollowGuide.Sim
{
    /// <summary>Counts what happens in a playthrough and prints it at the end.</summary>
    class PlayReport
    {
        const int PassedByShown = 12;

        readonly Stopwatch _clock = new Stopwatch();
        readonly List<string> _passedBy = new List<string>();
        readonly List<string> _rests = new List<string>();
        readonly List<string> _geoStops = new List<string>();
        readonly List<string> _bosses = new List<string>();
        int _questions;
        double _slowest;

        // Seconds of walking, and how they are spread over the story
        readonly List<float> _betweenBeats = new List<float>();
        float _travel;
        float _sinceBeat;
        int _itemsSinceBeat;
        float _longestWait;
        string _longestWaitFor = "";
        int _mostItems;
        string _mostItemsBefore = "";
        int _sideSteps;
        int _sideStepsLeftForTheEnd;

        public int Problems { get; private set; }
        public int RoomsWalked;
        public int ChangedOnTheWay;
        public int Skipped;
        public int SkippedButNeeded;
        public int WanderedOff;
        public int Sold;
        public int FarmRounds;
        public int FlowersDelivered;

        /// <summary>Part of the main line, also when it has to wait for geo or the like.</summary>
        public static bool IsMainStep(Step step)
        {
            return step.Milestone && !step.Side;
        }

        /// <summary>Something that must never happen.</summary>
        public void Problem(string text)
        {
            Problems++;
            Console.WriteLine("PROBLEM " + text);
        }

        /// <summary>Asks the guide something and keeps the time it takes.</summary>
        public Leg Time(Func<Leg> question)
        {
            double before = _clock.Elapsed.TotalMilliseconds;
            _clock.Start();
            var answer = question();
            _clock.Stop();
            _questions++;
            _slowest = Math.Max(_slowest, _clock.Elapsed.TotalMilliseconds - before);
            return answer;
        }

        public void PassedBy(string step, string goal)
        {
            _passedBy.Add($"{step} (while heading for {goal})");
        }

        public void Rested(Leg leg)
        {
            _travel += leg.Cost;
            _rests.Add($"{leg.Step.Id} <- {leg.StopAt.Id.Substring("Bench-".Length)} ({leg.Rooms} rooms)");
        }

        public void Stopped(string text)
        {
            _geoStops.Add(text);
        }

        public void Fought(Step boss, World world)
        {
            _bosses.Add(
                $"{boss.Id} {world.Masks}m({world.MaskShards}) n{world.Save["nailSmithUpgrades"]} {world.Notches}no"
            );
        }

        /// <param name="leg">The way to the next step.</param>
        /// <param name="onlyEndingsLeft">The story is over but for the endings.</param>
        public void SetOut(Leg leg, bool onlyEndingsLeft)
        {
            _travel += leg.Cost;
            if (!IsMainStep(leg.Step))
            {
                _sinceBeat += leg.Cost;
                _itemsSinceBeat++;
                _sideSteps++;
                if (onlyEndingsLeft)
                    _sideStepsLeftForTheEnd++;
                return;
            }
            if (_sinceBeat > _longestWait)
            {
                _longestWait = _sinceBeat;
                _longestWaitFor = leg.Step.Id;
            }
            if (_itemsSinceBeat > _mostItems)
            {
                _mostItems = _itemsSinceBeat;
                _mostItemsBefore = leg.Step.Id;
            }
            _betweenBeats.Add(_sinceBeat);
            _sinceBeat = 0;
            _itemsSinceBeat = 0;
        }

        public void Print(Guide guide, World world, int stepsDone, HashSet<string> skipped)
        {
            var save = world.Save;
            var left = guide.Steps.Where(x => !guide.IsDone(x, save, world.Marked)).ToList();
            Console.WriteLine(
                $"steps {stepsDone}/{guide.Steps.Count} rooms walked {RoomsWalked} problems {Problems} "
                    + $"avg {_clock.Elapsed.TotalMilliseconds / _questions:F1}ms max {_slowest:F0}ms "
                    + $"charms {save["charmsOwned"]} essence {save["dreamOrbs"]} grubs {save["grubsCollected"]}"
            );
            Console.WriteLine(
                $"walked past something collectable {_passedBy.Count} times; "
                    + $"picked things up on the way {ChangedOnTheWay} times"
            );
            foreach (string line in _passedBy.Take(PassedByShown))
                Console.WriteLine("    " + line);
            if (Skipped > 0)
                Console.WriteLine(
                    $"skipped {Skipped} steps on purpose, {SkippedButNeeded} were needed and brought back; "
                        + $"skipped and still open: {left.Count(x => skipped.Contains(x.Id))}, "
                        + $"other: {left.Count(x => !skipped.Contains(x.Id))}"
                );
            PrintBeats();
            Console.WriteLine($"RESTS {_rests.Count}: {string.Join("; ", _rests)}");
            Console.WriteLine(
                $"GEO sold {Sold} times, earned {FarmRounds} rounds: {string.Join("; ", _geoStops.Take(40))}"
            );
            Console.WriteLine("flowers delivered " + FlowersDelivered);
            Console.WriteLine("GEAR " + string.Join(", ", _bosses));
            if (WanderedOff > 0)
                Console.WriteLine($"wandered off {WanderedOff} times");
            Console.WriteLine("left: " + string.Join(", ", left.Select(x => x.Id + (x.Side ? "(side)" : ""))));
        }

        void PrintBeats()
        {
            _betweenBeats.Sort();
            float median = _betweenBeats[_betweenBeats.Count / 2],
                most = _betweenBeats[_betweenBeats.Count * 9 / 10];
            Console.WriteLine(
                $"BEATS travel {_travel / 60:F0} min; between story steps: median {median:F0}s, 90% under {most:F0}s, "
                    + $"worst {_longestWait:F0}s before {_longestWaitFor}, "
                    + $"most items {_mostItems} before {_mostItemsBefore}; "
                    + $"{_sideStepsLeftForTheEnd} of {_sideSteps} side items left for the sweep at the end"
            );
        }
    }
}
