namespace HollowGuide
{
    /// <summary>
    /// Where the player has to be to open something that is shut. guide.json uses the same names, see
    /// tools/route/openings.py.
    /// </summary>
    public enum OpensFrom
    {
        Any,
        Left,
        Right,
        Above,
        Below,

        /// <summary>From above, with Desolate Dive.</summary>
        Dive,

        /// <summary>By a lever, a fight or the story: nothing to be done at the spot itself.</summary>
        Elsewhere,
    }

    /// <summary>A gate, or a wall or floor that breaks, in the way through a room.</summary>
    public class Opening
    {
        public OpensFrom From;

        /// <summary>A short line (x1, y1, x2, y2) that meets something solid for as long as this is shut.</summary>
        public float[] Probe;

        /// <summary>The passages between tiles that it shuts, see <see cref="RoomMap"/>.</summary>
        public int[] Passages;

        /// <summary>Everything counts as shut until the game says otherwise.</summary>
        public bool IsShut = true;
    }

    /// <summary>What the player can do that matters for the way through a room.</summary>
    public struct Moves
    {
        public bool Climb;
        public bool Swim;
        public bool Dive;

        public static readonly Moves All = new Moves
        {
            Climb = true,
            Swim = true,
            Dive = true,
        };

        /// <summary>Whether the player can open something while going through it in this direction.</summary>
        public bool CanOpen(Opening opening, int dx, int dy)
        {
            switch (opening.From)
            {
                case OpensFrom.Any:
                    return true;
                case OpensFrom.Left:
                    return dx >= 0;
                case OpensFrom.Right:
                    return dx <= 0;
                case OpensFrom.Above:
                    return dy <= 0;
                case OpensFrom.Below:
                    return dy >= 0;
                case OpensFrom.Dive:
                    return Dive && dy <= 0;
                default:
                    return false;
            }
        }
    }
}
