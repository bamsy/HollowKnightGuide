using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HollowGuide
{
    /// <summary>
    /// Keeps track of what to do now while the game runs: asks the guide, and prepares everything the panel, the arrow
    /// and the map show.
    /// </summary>
    class Navigator
    {
        const float CheckEvery = 1f;

        /// <summary>
        /// A full search also runs on a new room or a finished step. This is in case something else changed.
        /// </summary>
        const float SearchEvery = 20f;

        /// <summary>The objects of a room are not all there in the first moment.</summary>
        const float RoomIsReadyAfter = 1.5f;
        const float PauseAfterError = 10f;

        readonly LiveSave _save = new LiveSave();
        readonly ArenaDoors _doors = new ArenaDoors();
        readonly Notice _notice;

        float _nextCheck;
        float _nextSearch;
        float _enteredRoomAt;
        bool _roomScanned;
        string _gate;
        string _lastStep;

        public Navigator(Notice notice)
        {
            _notice = notice;
        }

        /// <summary>What to do now, or null when nothing is left within reach.</summary>
        public Leg Leg { get; private set; }

        /// <summary>The room the player is in.</summary>
        public string Scene { get; private set; }

        /// <summary>Where the arrow points in this room, if anywhere.</summary>
        public Vector3? Target { get; private set; }

        /// <summary>An arena has shut its doors.</summary>
        public bool LockedIn { get; private set; }
        public int DoneCount { get; private set; }

        // Lines for the panel. Empty when there is nothing to say.
        public string ExitText { get; private set; } = "";
        public string ObstacleText { get; private set; } = "";
        public string OptionalText { get; private set; } = "";
        public string Preparation { get; private set; } = "";
        public string Then { get; private set; } = "";
        public string AlsoHere { get; private set; } = "";

        static Guide Guide
        {
            get { return HollowGuideMod.Guide; }
        }

        static HashSet<string> Skipped
        {
            get { return new HashSet<string>(HollowGuideMod.Slot.Skipped); }
        }

        static HashSet<string> Marked
        {
            get { return new HashSet<string>(HollowGuideMod.Slot.Marked); }
        }

        Place Here
        {
            get
            {
                var position = HeroController.instance.transform.position;
                return new Place(Scene, _gate, new[] { position.x, position.y });
            }
        }

        /// <summary>Forgets the current step and looks for a new one right away.</summary>
        public void Restart()
        {
            Leg = null;
            _nextCheck = 0;
        }

        public void Pause()
        {
            _nextCheck = Time.unscaledTime + PauseAfterError;
        }

        /// <summary>Call this every frame while the player is in a room.</summary>
        public void Update()
        {
            float now = Time.unscaledTime;
            if (GameManager.instance.sceneName != Scene)
                ChangeRoom(now);
            if (now < _nextCheck)
                return;
            _nextCheck = now + CheckEvery;
            if (!_roomScanned && now - _enteredRoomAt > RoomIsReadyAfter)
            {
                _roomScanned = true;
                _save.EnterRoom();
                _doors.EnterRoom();
                _nextSearch = 0;
            }
            LockedIn = _doors.AreShut();
            _save.Refresh();

            // Most of the time, only look at whether the current step got finished. A search takes longer.
            if (Leg != null && now < _nextSearch && !IsFinished(Leg))
            {
                Guide.UpdateFight(Leg, _save);
                Describe();
                return;
            }
            _nextSearch = now + SearchEvery;
            Search();
        }

        void ChangeRoom(float now)
        {
            Scene = GameManager.instance.sceneName;
            _gate = EntranceUsed();
            _enteredRoomAt = now;
            _roomScanned = false;
            _doors.LeaveRoom();
            LockedIn = false;
            _nextCheck = _nextSearch = 0;
        }

        /// <summary>
        /// The game adds "(Clone)" style suffixes to some gates, and leaves the old gate name in place after dream
        /// warps.
        /// </summary>
        static string EntranceUsed()
        {
            string gate = GameManager.instance.entryGateName;
            if (string.IsNullOrEmpty(gate))
                return null;
            return FindGate(gate) != null || gate.StartsWith("door") || gate.Contains("elev") ? gate : null;
        }

        static TransitionPoint FindGate(string name)
        {
            var gates = TransitionPoint.TransitionPoints;
            return gates == null ? null : gates.FirstOrDefault(x => x != null && x.name == name);
        }

        bool IsFinished(Leg leg)
        {
            return Guide.StopIsOver(leg, _save) || Guide.IsDone(leg.Step, _save, Marked);
        }

        void Search()
        {
            var here = Here;
            var skippedAgain = HollowGuideMod.Slot.Skipped.GroupBy(x => x).Where(x => x.Count() > 1).Select(x => x.Key);
            Leg = Guide.Next(_save, here, Skipped, Marked, Leg?.Step.Id, new HashSet<string>(skippedAgain));
            if (HollowGuideMod.Settings.RestBeforeBoss)
                Leg = Guide.RestFirst(_save, Leg, here) ?? Leg;

            string step = Leg?.Step.Id;
            if (step != null && _lastStep != null && step != _lastStep && !_notice.IsShowing)
                _notice.Show("Next: " + Leg.Step.Text);
            _lastStep = step;

            DoneCount = Guide.DoneCount(_save, Marked);
            Describe();
            OptionalText = Leg == null ? "" : DescribeOptional(Leg.Step);
            Preparation = string.Join("\n", PreparationLines(here).ToArray());
            var next = Guide.Upcoming(_save, Leg, Skipped, Marked, 3).Select((x, i) => $"{i + 2}. {x.Step.Text}");
            Then = string.Join("\n", next.ToArray());
            AlsoHere = string.Join("  •  ", OtherThingsHere().ToArray());
        }

        // ---------- where to go in this room ----------
        void Describe()
        {
            Target = null;
            ExitText = ObstacleText = "";
            if (Leg == null)
                return;
            ExitText = Directions.For(Leg, Guide, Scene, _save);
            Target = GoalInRoom();
            var obstacle = Guide.NextObstacle(Leg, _save);
            ObstacleText = obstacle != null ? obstacle.Text : Guide.Trick(Leg);
            if (obstacle != null && obstacle.Position != null)
                Target = ToVector(obstacle.Position);
        }

        /// <summary>The spot of the item or of the exit to take.</summary>
        Vector3? GoalInRoom()
        {
            string exit = Leg.ExitNode;
            if (exit == null)
                return ToVector(Leg.Destination.Position);

            Dictionary<string, float[]> rooms;
            float[] position;
            if (Guide.TravelSpots.TryGetValue(exit, out rooms) && rooms.TryGetValue(Scene, out position))
                return ToVector(position);
            var gate = FindGate(Guide.GateOf(exit));
            if (gate != null)
                return gate.transform.position;
            if (Guide.SceneOf(exit) == Scene && Guide.Positions.TryGetValue(exit, out position))
                return ToVector(position);
            return null;
        }

        static Vector3? ToVector(float[] position)
        {
            return position == null ? (Vector3?)null : new Vector3(position[0], position[1], 0);
        }

        // ---------- lines for the panel ----------
        string DescribeOptional(Step step)
        {
            if (step.OptionalIf == null)
                return "";
            return Guide.IsOptional(step, _save)
                ? "Optional: not needed for 112%."
                : "Counts only for its Essence: 112% takes 2400, and you have " + _save.Value("dreamOrbs") + ".";
        }

        IEnumerable<string> PreparationLines(Place here)
        {
            if (Leg != null && Leg.Step.Boss)
            {
                var charms = Charms.PickForFight(_save);
                if (charms.Any(x => !Charms.Worn(_save, x)))
                    yield return "Good charms for this fight: "
                        + string.Join(", ", charms.Select(x => Charms.Name(_save, x)).ToArray())
                        + ".";

                var upgrades = Guide.UpgradesBefore(_save, Leg.Step, here, Skipped, Marked);
                if (upgrades.Count > 0)
                    yield return "Upgrades you could still get first: "
                        + string.Join("; ", upgrades.Take(3).Select(x => x.Text).ToArray())
                        + (upgrades.Count > 3 ? $"; and {upgrades.Count - 3} more." : ".");
            }

            var nail = Guide.SavingFor(_save, Skipped, Marked);
            if (nail != null && nail != Leg?.Step)
            {
                int geo = _save.GeoWithRelics();
                yield return $"Saving up: {Words.LowerFirst(nail.Text)} costs {nail.Price} geo. You have {geo}"
                    + (geo > _save.Geo() ? " with your relics." : ".");
            }
        }

        IEnumerable<string> OtherThingsHere()
        {
            var others = Guide.Steps.Where(x =>
                x.Scene == Scene && !x.Milestone && x != Leg?.Step && !Guide.IsDone(x, _save, Marked)
            );
            foreach (var step in others.Take(3))
                yield return step.Text;

            List<KeyValuePair<string, Newtonsoft.Json.Linq.JArray>> rocks;
            if (!Guide.GeoRocks.TryGetValue(Scene, out rocks))
                yield break;
            int left = rocks.Count(x => _save.Tracked(x.Key) != true && !Guide.IsMet(x.Value, _save));
            if (left > 0)
                yield return left + (left == 1 ? " geo rock" : " geo rocks");
        }

        /// <summary>The next stops for the map, after the current one.</summary>
        public List<Leg> Upcoming(int count)
        {
            return Guide.Upcoming(_save, Leg, Skipped, Marked, count);
        }
    }

    /// <summary>A short message on the panel that goes away by itself.</summary>
    class Notice
    {
        string _text = "";
        float _until;

        public bool IsShowing
        {
            get { return Time.unscaledTime <= _until; }
        }

        public string Text
        {
            get { return Time.unscaledTime < _until ? _text : ""; }
        }

        public void Show(string text, float seconds = 4f)
        {
            _text = text;
            _until = Time.unscaledTime + seconds;
        }
    }
}
