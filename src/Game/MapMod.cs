using System;
using System.Linq;
using System.Reflection;

namespace HollowGuide
{
    /// <summary>
    /// The optional link to MapChanger, which comes with Vanilla Map Mod. It goes through reflection, so the guide
    /// works the same when that mod is not there.
    /// </summary>
    static class MapMod
    {
        const BindingFlags Static = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        static readonly Lazy<Type> Modes = new Lazy<Type>(() => FindType("MapChanger.ModeManager"));
        static readonly Lazy<Func<string, bool>> Tracker = new Lazy<Func<string, bool>>(FindTracker);

        public static bool Installed
        {
            get { return Modes.Value != null; }
        }

        public static void TogglePins()
        {
            Call("ToggleModEnabled");
        }

        public static void NextMode()
        {
            Call("ToggleMode");
        }

        /// <summary>
        /// Whether the item at a location has been picked up, or null without the mod. It notices pickups immediately;
        /// the save only does when the player leaves the room.
        /// </summary>
        public static bool? HasCollected(string location)
        {
            if (Tracker.Value == null)
                return null;
            try
            {
                return Tracker.Value(location);
            }
            catch (Exception)
            {
                return null; // a location it does not know
            }
        }

        static void Call(string method)
        {
            if (!Installed)
                return;
            var info = Modes.Value.GetMethod(method, Static);
            if (info != null)
                info.Invoke(null, null);
            else
                HollowGuideMod.Instance.LogWarn("Map mod control not found: " + method);
        }

        static Func<string, bool> FindTracker()
        {
            var method = FindType("MapChanger.Tracker")
                ?.GetMethod(
                    "HasClearedLocation",
                    BindingFlags.Public | BindingFlags.Static,
                    null,
                    new[] { typeof(string) },
                    null
                );
            return method == null
                ? null
                : (Func<string, bool>)Delegate.CreateDelegate(typeof(Func<string, bool>), method);
        }

        static Type FindType(string name)
        {
            return AppDomain
                .CurrentDomain.GetAssemblies()
                .Select(x => x.GetType(name, false))
                .FirstOrDefault(x => x != null);
        }
    }
}
