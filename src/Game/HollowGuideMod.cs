using System.IO;
using System.Reflection;
using Modding;
using UnityEngine;

namespace HollowGuide
{
    /// <summary>The mod itself: loads the route and starts <see cref="GuideHud"/>.</summary>
    public class HollowGuideMod : Mod, IGlobalSettings<GlobalSettings>, ILocalSettings<LocalSettings>
    {
        public static HollowGuideMod Instance { get; private set; }
        public static GlobalSettings Settings { get; private set; } = new GlobalSettings();
        public static LocalSettings Slot { get; private set; } = new LocalSettings();
        public static Guide Guide { get; private set; }

        public HollowGuideMod()
            : base("Hollow Guide") { }

        public override string GetVersion()
        {
            return "1.0.0";
        }

        /// <summary>After the map mods, whose controls the guide can use.</summary>
        public override int LoadPriority()
        {
            return 50;
        }

        public void OnLoadGlobal(GlobalSettings settings)
        {
            Settings = settings ?? new GlobalSettings();
        }

        public GlobalSettings OnSaveGlobal()
        {
            return Settings;
        }

        public void OnLoadLocal(LocalSettings slot)
        {
            Slot = slot ?? new LocalSettings();
        }

        public LocalSettings OnSaveLocal()
        {
            return Slot;
        }

        public override void Initialize()
        {
            Instance = this;
            var data = Assembly.GetExecutingAssembly().GetManifestResourceStream("HollowGuide.guide.json");
            using (var reader = new StreamReader(data))
                Guide = new Guide(reader.ReadToEnd());
            var hud = new GameObject("HollowGuide");
            Object.DontDestroyOnLoad(hud);
            hud.AddComponent<GuideHud>();
            Log("Loaded " + Guide.Steps.Count + " steps");
        }
    }
}
