using System.Collections.Generic;

namespace HollowGuide
{
    /// <summary>
    /// What the player can change in HollowGuideMod.GlobalSettings.json. The README explains each one. The names of the
    /// fields are the names in that file.
    /// </summary>
    public class GlobalSettings
    {
        public string ToggleKey = "F6";
        public string WayKey = "F5";
        public string SkipKey = "F7";
        public string BackKey = "F8";
        public string MarkDoneKey = "F9";
        public bool ControllerButtons = true; // stick clicks, which the game itself leaves unused

        public PanelView View = PanelView.Slim;
        public bool ShowPanel = true;
        public bool ShowArrow = true;
        public bool ShowMapRoute = true;

        /// <summary>False: the arrow points straight at the goal. True: it follows the way through the room.</summary>
        public bool ShowWay = false;

        /// <summary>How many upcoming stops to number on the map.</summary>
        public int MapStops = 10;

        /// <summary>Lead to the closest bench before a fight.</summary>
        public bool RestBeforeBoss = true;
        public float PanelScale = 1f;
    }

    public enum PanelView
    {
        Slim = 0, // objective only
        Full = 1,
        Hidden = 2,
    }

    /// <summary>
    /// What the guide remembers for each save slot. The names of the fields are the names in the save.
    /// </summary>
    public class LocalSettings
    {
        /// <summary>
        /// Steps to leave out for now. One that is in here twice was skipped again after the guide brought it back.
        /// </summary>
        public List<string> Skipped = new List<string>();
        public List<string> Marked = new List<string>();

        /// <summary>Rooms whose bench the player has sat on. The game itself keeps no such list.</summary>
        public List<string> Benches = new List<string>();

        /// <summary>Skipped and marked steps in the order it happened, for undo.</summary>
        public List<string> History = new List<string>();

        public void Skip(string step)
        {
            Skipped.Add(step);
            History.Add(step);
        }

        public void Mark(string step)
        {
            Marked.Add(step);
            History.Add(step);
        }

        /// <summary>
        /// Takes back the last skip or mark. Returns the step, or null when there is nothing to undo.
        /// </summary>
        public string Undo()
        {
            if (History.Count == 0)
                return null;
            string step = History[History.Count - 1];
            History.RemoveAt(History.Count - 1);
            Skipped.Remove(step);
            Marked.Remove(step);
            return step;
        }
    }
}
