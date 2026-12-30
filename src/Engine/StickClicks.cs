namespace HollowGuide
{
    /// <summary>
    /// Turns the two stick clicks of a controller into guide commands. A tap only ever changes what is shown; anything
    /// that changes progress is a one-second hold.
    /// </summary>
    public class StickClicks
    {
        public enum Command
        {
            None,
            SwitchView,
            SwitchArrow,
            Skip,
            MarkDone,
            Undo,
            MapPins,
            MapMode,
        }

        const float HoldSeconds = 1f;
        const float TapSeconds = 0.5f;
        const float ConfirmSeconds = 6f;

        const int Left = 1;
        const int Right = 2;

        // The press in progress, from the first stick going in until both are out again.
        bool _pressing;
        bool _handled;
        bool _moved;
        bool _mapWasOpen;
        int _sticks; // every stick that was in at some point
        float _since;

        // The question waiting for a second hold.
        Command _asked;
        string _askedFor;
        float _askedAt;

        /// <summary>Skip and MarkDone take two holds on the same step. True on the second one.</summary>
        public bool Confirm(Command command, string step, float now)
        {
            bool confirmed = _asked == command && _askedFor == step && now - _askedAt < ConfirmSeconds;
            _asked = confirmed ? Command.None : command;
            _askedFor = step;
            _askedAt = now;
            return confirmed;
        }

        /// <summary>Call this every frame. Returns the command that was given just now, if any.</summary>
        /// <param name="left">The left stick is in.</param>
        /// <param name="right">The right stick is in.</param>
        /// <param name="mapOpen">The map is on the screen, where taps are for the map mod.</param>
        /// <param name="now">The time in seconds.</param>
        /// <param name="busy">The player is moving or pressing something else.</param>
        public Command Poll(bool left, bool right, bool mapOpen, float now, bool busy = false)
        {
            int sticks = (left ? Left : 0) | (right ? Right : 0);
            if (sticks == 0)
                return Release(now);

            if (!_pressing)
            {
                _pressing = true;
                _handled = _moved = false;
                _mapWasOpen = mapOpen;
                _sticks = sticks;
                _since = now;
            }
            else if ((_sticks | sticks) != _sticks)
            {
                _sticks |= sticks;
                _since = now;
            }
            if (busy)
            {
                // Gripping a stick while running or fighting is not a hold.
                _since = now;
                _moved = true;
            }
            if (_handled || _mapWasOpen || sticks != _sticks || now - _since < HoldSeconds)
                return Command.None;
            _handled = true;
            return _sticks == Left ? Command.Skip
                : _sticks == Right ? Command.MarkDone
                : Command.Undo;
        }

        Command Release(float now)
        {
            if (!_pressing)
                return Command.None;
            _pressing = false;
            if (_handled)
                return Command.None;
            if (_mapWasOpen)
                return _sticks == Left ? Command.MapPins
                    : _sticks == Right ? Command.MapMode
                    : Command.None;
            if (now - _since >= TapSeconds)
                return Command.None;
            if (_sticks == Right)
                return Command.SwitchView;
            // The left stick is easily pressed by accident while running.
            return _sticks == Left && !_moved ? Command.SwitchArrow : Command.None;
        }
    }
}
