using System;
using System.Collections.Generic;
using System.Linq;

namespace HollowGuide.Sim
{
    /// <summary>
    /// Plays the whole route on a fake save by doing exactly what the guide says, one room at a time, and complains
    /// when that leads nowhere.
    /// </summary>
    class Playthrough
    {
        const int MostRoomsForOneStep = 120;
        const int MostSteps = 800;
        const int MostFarmRounds = 40;

        /// <summary>Two are fine: the player can pick something up elsewhere after the first one.</summary>
        const int MostRestsForFight = 2;
        const int MostFarmRoundsForHeldCharm = 400;

        readonly Guide _guide;
        readonly PlayOptions _options;
        readonly PlayReport _report = new PlayReport();
        readonly World _world;
        readonly FakeSave _save;
        readonly Random _random;
        readonly int _firstEnding;

        readonly HashSet<string> _skipped = new HashSet<string>();
        readonly HashSet<string> _passedBy = new HashSet<string>();
        Place _here = new Place("Tutorial_01", null, new[] { 30f, 60f });
        string _current; // the step the player is heading for
        string _restedFor;
        int _restsForFight;
        int _farmRounds;
        int _stepsDone;

        public Playthrough(Guide guide, PlayOptions options)
        {
            _guide = guide;
            _options = options;
            _world = new World(guide, options, _report);
            _save = _world.Save;
            _random = new Random(options.Seed);
            _firstEnding = guide.Steps.FindIndex(x => x.Id == "ending1");
        }

        /// <summary>Returns the number of problems.</summary>
        public int Run()
        {
            while (_stepsDone < MostSteps)
            {
                var leg = Ask();
                if (leg == null)
                {
                    CheckNotTrapped();
                    break;
                }
                if (leg.Step.Boss && RestBefore(leg))
                    continue;
                _report.SetOut(leg, OnlyEndingsLeft());
                leg = Walk(leg);
                if (leg == null)
                    break;
                _world.UpdateHealthAndCharms();
                if (leg.Stop != StopKind.None ? !MakeStop(leg) : !DoStep(leg))
                    break;
            }
            if (_stepsDone >= MostSteps)
                _report.Problem("the route never ends");
            if (_options.OnlyNeeded)
                Completion.Check(_world, _report);
            _report.Print(_guide, _world, _stepsDone, _skipped);
            return _report.Problems;
        }

        Leg Ask()
        {
            var leg = _report.Time(() => _guide.Next(_save, _here, _skipped, _world.Marked, _current));
            if (leg != null)
                _current = leg.Step.Id;
            return leg;
        }

        // ---------- walking ----------
        /// <summary>Follows the guide room by room. Returns the leg that ends here, or null when it got lost.</summary>
        Leg Walk(Leg leg)
        {
            for (int rooms = 0; leg.ExitNode != null; rooms++)
            {
                if (rooms > MostRoomsForOneStep)
                {
                    _report.Problem($"walking in circles for {leg.Step.Id}, now in {_here.Scene}");
                    return null;
                }
                if (_save.CarriesFlower() && leg.Path.Contains(Guide.StagNode))
                    _report.Problem($"{leg.Step.Id}: the stag breaks the flower");
                NoteWhatIsPassedBy(leg);
                GoTo(NextRoom(leg));
                _report.RoomsWalked++;
                string goal = leg.Step.Id;
                leg = Ask();
                if (leg == null)
                {
                    _report.Problem($"lost on the way to {_current} in {_here.Scene}");
                    return null;
                }
                if (leg.Step.Id != goal)
                    _report.ChangedOnTheWay++;
            }
            return leg;
        }

        /// <summary>The next node that is a real room. Stags and trams are not.</summary>
        string NextRoom(Leg leg)
        {
            int i = leg.Path.IndexOf(leg.NextNode);
            while (i < leg.Path.Count - 1 && !IsRoom(Guide.SceneOf(leg.Path[i])))
                i++;
            return leg.Path[i];
        }

        bool IsRoom(string scene)
        {
            return _guide.RoomSizes.ContainsKey(scene) || _guide.AreaOf(scene) != null;
        }

        void GoTo(string node)
        {
            float[] position;
            _guide.Positions.TryGetValue(node, out position);
            _here = Place.AtNode(node, position);
            _world.Enter(_here.Scene);
        }

        /// <summary>Things in this room that could be had right now, although the guide leads on.</summary>
        void NoteWhatIsPassedBy(Leg leg)
        {
            var reach = _guide.Search(_save, _here, false);
            foreach (var step in _guide.Steps)
            {
                if (step.Milestone || step.Scene != _here.Scene || step.Id.StartsWith("Boss_"))
                    continue;
                if (step.Price > _save["geo"] || step.Approaches.All(Guide.NeedsFight))
                    continue;
                if (_guide.IsDone(step, _save, _world.Marked) || !_guide.IsMet(step.When, _save))
                    continue;
                var way = _guide.Route(step, reach, _here.Scene);
                if (way != null && way.ExitNode == null && _passedBy.Add(step.Id))
                    _report.PassedBy(step.Id, leg.Step.Id);
            }
        }

        /// <summary>When the guide has nothing more to say, most of the world should be open.</summary>
        void CheckNotTrapped()
        {
            var reach = _guide.Search(_save, _here, true);
            if (reach.Count() >= 500)
                return;
            _report.Problem($"trapped in {_here.Scene}[{_here.Gate}], only {reach.Count()} places within reach");
            foreach (string way in _guide.WaysOut(reach).Distinct().Take(14))
                Console.WriteLine("    blocked: " + way);
        }

        // ---------- stops ----------
        /// <summary>Goes to the bench the guide suggests before a fight, if any.</summary>
        bool RestBefore(Leg leg)
        {
            var rest = _guide.RestFirst(_save, leg, _here);
            if (rest == null)
                return false;
            _restsForFight = _restedFor == leg.Step.Id ? _restsForFight + 1 : 1;
            _restedFor = leg.Step.Id;
            if (_restsForFight > MostRestsForFight)
            {
                _report.Problem($"rest number {_restsForFight} for {leg.Step.Id} at {rest.StopAt.Id}");
                return false;
            }
            _report.Rested(rest);
            var bench = rest.StopAt;
            string entrance = rest.Path.LastOrDefault(x => Guide.SceneOf(x) == bench.Scene && Guide.GateOf(x) != null);
            string gate =
                entrance != null ? Guide.GateOf(entrance)
                : _here.Scene == bench.Scene ? _here.Gate
                : null;
            _here = new Place(bench.Scene, gate, bench.Position);
            _world.RestAt(bench.Scene);
            return true;
        }

        /// <summary>Sells, earns or changes charms where the guide says. False when that does not help.</summary>
        bool MakeStop(Leg leg)
        {
            if (leg.Stop == StopKind.Lifeblood)
            {
                _world.WearLifebloodCharms();
                _report.Stopped($"blue {_here.Scene} {_save["healthBlue"]}");
                if (Lifeblood.DoorOpens(_save))
                    return true;
                _report.Problem("not enough lifeblood for the blue door");
                return false;
            }

            if (_save.Geo() >= leg.Step.Price)
                _report.Problem($"{leg.Step.Id}: a stop for geo with enough of it");
            _report.Stopped($"{leg.Step.Id} {Situation.Name(leg.Stop)} {_here.Scene}");
            if (leg.Stop == StopKind.SellRelics)
            {
                _world.SellRelics();
                _report.Sold++;
                return true;
            }
            _world.FarmOnce(_here.Scene);
            _report.FarmRounds++;
            _farmRounds++;
            if (_farmRounds <= (leg.Step.Held != null ? MostFarmRoundsForHeldCharm : MostFarmRounds))
                return true;
            _report.Problem("endless rounds of earning geo for " + leg.Step.Id);
            return false;
        }

        // ---------- steps ----------
        /// <summary>Does the step the player has arrived at. Always returns true: the route goes on.</summary>
        bool DoStep(Leg leg)
        {
            var step = leg.Step;
            _farmRounds = 0;
            if (step.Price > _save.Geo())
                _report.Problem($"cannot pay for {step.Id}: {step.Price} geo, has {_save.Geo()}");
            if (step.Id is "ending1" or "ending2" or "ending3" or "journal" && _save["guardiansDefeated"] < 3)
                _report.Problem($"{step.Id} comes too early, after {_stepsDone} steps");
            if (_options.Skips && Skip(leg) || _options.OnlyNeeded && LeaveOut(leg))
                return true;
            if (!_world.CarryFlower(step))
                return true;

            _world.Complete(step);
            _stepsDone++;
            if (step.Boss)
                _report.Fought(step, _world);
            if (_options.Verbose)
                Console.WriteLine($"{_stepsDone, 3} [{step.Chapter}] {step.Text}");

            _current = null;
            _here = new Place(_here.Scene, _here.Gate, step.Position ?? _here.Position);
            if (_options.Wanders && _random.Next(3) == 0)
                WanderOff();
            if (step.Id == "king_fragment")
                _here = new Place("Abyss_05", "door_dreamReturn_reality"); // where the White Palace lets you out
            return true;
        }

        bool Skip(Leg leg)
        {
            if (leg.Needed)
            {
                _report.SkippedButNeeded++;
                return false;
            }
            if (_random.Next(6) != 0 || !_skipped.Add(leg.Step.Id))
                return false;
            _report.Skipped++;
            _current = null;
            return true;
        }

        bool LeaveOut(Leg leg)
        {
            if (!_guide.IsOptional(leg.Step, _save))
                return false;
            if (leg.Needed)
            {
                _report.Problem($"{leg.Step.Id} is called optional, but the way on depends on it");
                return false;
            }
            _skipped.Add(leg.Step.Id);
            _report.Skipped++;
            _current = null;
            return true;
        }

        /// <summary>To the place of some step that is already done.</summary>
        void WanderOff()
        {
            var places = _guide
                .Steps.Where(x => x.Scene != null && x.Position != null)
                .Where(x => _guide.IsDone(x, _save, _world.Marked) && !IsDreamOrGodhome(x.Scene))
                .ToList();
            var to = places[_random.Next(places.Count)];
            _here = new Place(to.Scene, null, to.Position);
            _report.WanderedOff++;
        }

        static bool IsDreamOrGodhome(string scene)
        {
            return scene.StartsWith("GG_") || scene.StartsWith("White_Palace") || scene.StartsWith("Dream_");
        }

        bool OnlyEndingsLeft()
        {
            Func<Step, bool> isOpen = x => !_skipped.Contains(x.Id) && !_guide.IsDone(x, _save, _world.Marked);
            int next = _guide.Steps.FindIndex(x => PlayReport.IsMainStep(x) && isOpen(x));
            return next == _firstEnding;
        }
    }
}
