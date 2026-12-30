using System;
using System.Linq;
using InControl;
using UnityEngine;

namespace HollowGuide
{
    /// <summary>The keys and stick clicks that control the guide.</summary>
    class Controls
    {
        const float QuestionSeconds = 6f;

        readonly Navigator _navigator;
        readonly RoomPath _path;
        readonly Notice _notice;
        readonly StickClicks _sticks = new StickClicks();

        public Controls(Navigator navigator, RoomPath path, Notice notice)
        {
            _navigator = navigator;
            _path = path;
            _notice = notice;
        }

        static GlobalSettings Settings
        {
            get { return HollowGuideMod.Settings; }
        }

        static LocalSettings Slot
        {
            get { return HollowGuideMod.Slot; }
        }

        /// <summary>Call this every frame while the player is in a room.</summary>
        public void Update()
        {
            Run(FromKeyboard());
            if (Settings.ControllerButtons)
                Run(FromController());
        }

        // ---------- input ----------
        static StickClicks.Command FromKeyboard()
        {
            if (Pressed(Settings.ToggleKey))
                return StickClicks.Command.SwitchView;
            if (Pressed(Settings.WayKey))
                return StickClicks.Command.SwitchArrow;
            if (Pressed(Settings.SkipKey))
                return StickClicks.Command.Skip;
            if (Pressed(Settings.MarkDoneKey))
                return StickClicks.Command.MarkDone;
            return Pressed(Settings.BackKey) ? StickClicks.Command.Undo : StickClicks.Command.None;
        }

        static bool Pressed(string key)
        {
            KeyCode code;
            return Enum.TryParse(key, true, out code) && Input.GetKeyDown(code);
        }

        StickClicks.Command FromController()
        {
            var device = InputManager.ActiveDevice;
            var command = _sticks.Poll(
                device.LeftStickButton.IsPressed && !GameUses(InputControlType.LeftStickButton),
                device.RightStickButton.IsPressed && !GameUses(InputControlType.RightStickButton),
                InGame.MapIsOpen(),
                Time.unscaledTime,
                IsInUse(device)
            );
            switch (command)
            {
                case StickClicks.Command.Skip:
                    return Confirmed(command, "Skip this step? Hold the left stick in again to confirm: ");
                case StickClicks.Command.MarkDone:
                    return Confirmed(command, "Mark as done? Hold the right stick in again to confirm: ");
                default:
                    return command;
            }
        }

        /// <summary>The command on the second hold. On the first one it asks, and returns None.</summary>
        StickClicks.Command Confirmed(StickClicks.Command command, string question)
        {
            if (_navigator.Leg == null)
                return StickClicks.Command.None;
            var step = _navigator.Leg.Step;
            if (_sticks.Confirm(command, step.Id, Time.unscaledTime))
                return command;
            _notice.Show(question + step.Text, QuestionSeconds);
            return StickClicks.Command.None;
        }

        /// <summary>Moving, or pressing anything besides the stick clicks.</summary>
        static bool IsInUse(InputDevice device)
        {
            var buttons = new[]
            {
                device.Action1,
                device.Action2,
                device.Action3,
                device.Action4,
                device.LeftBumper,
                device.RightBumper,
                device.LeftTrigger,
                device.RightTrigger,
            };
            return device.LeftStick.Vector.magnitude > 0.5f
                || device.RightStick.Vector.magnitude > 0.5f
                || device.DPad.IsPressed
                || buttons.Any(x => x.IsPressed);
        }

        /// <summary>
        /// If the player ever binds a stick click to a game action, the game keeps it and the guide leaves it alone.
        /// </summary>
        static bool GameUses(InputControlType button)
        {
            var actions = InputHandler.Instance == null ? null : InputHandler.Instance.inputActions;
            if (actions == null)
                return true;
            return actions
                .Actions.SelectMany(x => x.Bindings)
                .OfType<DeviceBindingSource>()
                .Any(x => x.Control == button);
        }

        // ---------- commands ----------
        void Run(StickClicks.Command command)
        {
            switch (command)
            {
                case StickClicks.Command.SwitchView:
                    Settings.View = (PanelView)(((int)Settings.View + 1) % 3);
                    break;
                case StickClicks.Command.SwitchArrow:
                    SwitchArrow();
                    break;
                case StickClicks.Command.Skip:
                    LeaveStep("Skipped: ", Slot.Skip);
                    break;
                case StickClicks.Command.MarkDone:
                    LeaveStep("Marked done: ", Slot.Mark);
                    break;
                case StickClicks.Command.Undo:
                    Undo();
                    break;
                case StickClicks.Command.MapPins:
                    MapMod.TogglePins();
                    break;
                case StickClicks.Command.MapMode:
                    MapMod.NextMode();
                    break;
            }
        }

        void SwitchArrow()
        {
            Settings.ShowWay = !Settings.ShowWay;
            if (!Settings.ShowWay)
                _notice.Show("Arrow: straight at the goal.");
            else if (_path.FindNow() != null || !_navigator.Target.HasValue)
                _notice.Show("Arrow: follow the dots through the room.");
            else
                _notice.Show("Arrow: no way known here, so it points straight at the goal.");
        }

        void LeaveStep(string message, Action<string> remember)
        {
            if (_navigator.Leg == null)
                return;
            var step = _navigator.Leg.Step;
            remember(step.Id);
            _notice.Show(message + step.Text);
            _navigator.Restart();
        }

        void Undo()
        {
            string id = Slot.Undo();
            if (id == null)
                return;
            _navigator.Restart();
            var step = HollowGuideMod.Guide.Steps.FirstOrDefault(x => x.Id == id);
            if (step != null)
                _notice.Show("Back on the list: " + step.Text);
        }
    }
}
