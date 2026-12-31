using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace HollowGuide
{
    /// <summary>The panel in the top right corner.</summary>
    class Panel
    {
        class Line
        {
            public string Text;
            public GUIStyle Style;
        }

        /// <summary>A hint with one of these words is worth showing on the slim panel too.</summary>
        static readonly string[] ImportantWords =
        {
            "MISSABLE",
            "ONE-WAY",
            "No ability needed",
            "BEFORE",
            "Equip ",
            "mark done",
            "No damage",
            "unhurt",
            "Do not miss",
        };

        readonly Navigator _navigator;
        readonly RoomPath _path;
        readonly Notice _notice;
        readonly Texture2D _background = Textures.Solid(new Color(0.03f, 0.04f, 0.08f, 0.78f));
        readonly List<Line> _lines = new List<Line>();
        GUIStyle _title;
        GUIStyle _text;
        GUIStyle _small;

        public Panel(Navigator navigator, RoomPath path, Notice notice)
        {
            _navigator = navigator;
            _path = path;
            _notice = notice;
        }

        static GlobalSettings Settings
        {
            get { return HollowGuideMod.Settings; }
        }

        static bool UsesController
        {
            get { return Settings.ControllerButtons && InGame.LastUsedController(); }
        }

        /// <summary>The size of everything: 1 on a screen 1080 pixels high.</summary>
        static float Scale
        {
            get { return Screen.height / 1080f * Mathf.Clamp(Settings.PanelScale, 0.5f, 2.5f); }
        }

        /// <summary>Call this from OnGUI.</summary>
        public void Draw()
        {
            bool slim = Settings.View == PanelView.Slim;
            _lines.Clear();
            if (slim)
            {
                SetFontSizes(16, 14, 14);
                AddSlimLines();
            }
            else
            {
                SetFontSizes(21, 19, 15);
                AddFullLines();
            }
            DrawLines((slim ? 290 : 470) * Scale, (slim ? 16 : 24) * Scale, (slim ? 9 : 14) * Scale);
        }

        /// <summary>Shown while the map is open, when the map mod is there to listen to the sticks.</summary>
        public void DrawMapHelp()
        {
            if (!UsesController || !MapMod.Installed)
                return;
            SetFontSizes(21, 19, 15);
            GUI.Label(
                new Rect(24 * Scale, Screen.height - 40 * Scale, 800 * Scale, 30 * Scale),
                "L3  item pins on / off      R3  change what the pins show",
                _small
            );
        }

        // ---------- what it says ----------
        void AddSlimLines()
        {
            var leg = _navigator.Leg;
            Add(StepText(), _title);
            Add(_navigator.OptionalText, _small);
            Add(leg?.StopText, _text);
            Add(NeededText(), _small);
            Add(FightText(), _text);
            Add(_navigator.ObstacleText, _text);
            Add(ShutOffText(), _text);
            if (leg == null || ImportantWords.Any(StepHint().Contains))
                Add(StepHint(), _small);
            if (leg != null && leg.Rooms <= 1)
                Add(_navigator.Preparation, _small); // only when the fight is close
            if (leg != null && Directions.NeedsWords(leg))
                Add(_navigator.ExitText, _small);
            if (!_notice.Text.StartsWith("Next: "))
                Add(_notice.Text, _small);
        }

        void AddFullLines()
        {
            var leg = _navigator.Leg;
            Add(leg?.Step.Chapter, _small);
            Add(StepText(), _title);
            Add(_navigator.OptionalText, _small);
            Add(leg?.StopText, _text);
            Add(NeededText(), _small);
            Add(FightText(), _text);
            Add(_navigator.ObstacleText, _text);
            Add(ShutOffText(), _text);
            Add(_navigator.ExitText, _text);
            Add(StepHint(), _small);
            Add(_navigator.Preparation, _small);
            AddIfAny("Then:\n", _navigator.Then, _small);
            AddIfAny("Also in this room: ", _navigator.AlsoHere, _small);
            Add(Footer(), _small);
            Add(_notice.Text, _text);
        }

        string StepText()
        {
            if (_navigator.Leg != null)
                return _navigator.Leg.Step.Text;
            return _navigator.DoneCount >= HollowGuideMod.Guide.Steps.Count
                ? "Everything is done!"
                : "Nothing left that you can reach right now.";
        }

        string StepHint()
        {
            if (_navigator.Leg != null)
                return _navigator.Leg.Step.Hint ?? "";
            string undo = UsesController ? "L3 + R3 held" : Settings.BackKey;
            return "Unskip a step with " + undo + " if you skipped some.";
        }

        string NeededText()
        {
            return _navigator.Leg != null && _navigator.Leg.Needed
                ? "You skipped this, but you need it to get further. Skip it again to look for something else first."
                : "";
        }

        string FightText()
        {
            if (_navigator.LockedIn)
                return "The doors are shut: beat the enemies here first.";
            var leg = _navigator.Leg;
            if (leg == null || leg.Fight == null)
                return "";
            return "First beat " + leg.Fight + (leg.ExitNode == null ? "." : ", then you can leave.");
        }

        /// <summary>For gates that the guide has nothing to say about.</summary>
        string ShutOffText()
        {
            bool explained = _navigator.LockedIn || _navigator.ObstacleText.Length > 0 || FightText().Length > 0;
            return Settings.ShowArrow && Settings.ShowWay && _path.IsShutOff && !explained
                ? "The way on is shut from this side. Look for a lever here, or go around and come from the other side."
                : "";
        }

        string Footer()
        {
            string progress = $"{_navigator.DoneCount} / {HollowGuideMod.Guide.Steps.Count} steps\n";
            if (UsesController)
                return progress + "R3 view   L3 path     Hold: L3 skip   R3 done   both undo";
            return progress
                + $"{Settings.ToggleKey} view   {Settings.WayKey} path   {Settings.SkipKey} skip   "
                + $"{Settings.MarkDoneKey} done   {Settings.BackKey} undo";
        }

        void Add(string text, GUIStyle style)
        {
            if (!string.IsNullOrEmpty(text))
                _lines.Add(new Line { Text = text, Style = style });
        }

        void AddIfAny(string label, string text, GUIStyle style)
        {
            if (text.Length > 0)
                Add(label + text, style);
        }

        // ---------- how it looks ----------
        void DrawLines(float width, float top, float padding)
        {
            float gap = 5 * Scale;
            float textWidth = width - 2 * padding;
            Func<Line, float> heightOf = line => line.Style.CalcHeight(new GUIContent(line.Text), textWidth);
            float left = Screen.width - width - 24 * Scale;
            float height = 2 * padding + _lines.Sum(x => heightOf(x) + gap);

            GUI.DrawTexture(new Rect(left, top, width, height), _background);
            var edge = new Rect(left, top, 3 * Scale, height);
            GUI.DrawTexture(edge, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Textures.Gold, 0, 0);

            float y = top + padding;
            foreach (var line in _lines)
            {
                float lineHeight = heightOf(line);
                GUI.Label(new Rect(left + padding, y, textWidth, lineHeight), line.Text, line.Style);
                y += lineHeight + gap;
            }
        }

        void SetFontSizes(int title, int text, int small)
        {
            if (_title == null)
            {
                _title = NewStyle(Textures.Gold);
                _title.font = Textures.GameFont();
                _text = NewStyle(new Color(0.94f, 0.96f, 1f));
                _small = NewStyle(new Color(0.72f, 0.78f, 0.88f));
            }
            _title.fontSize = Mathf.RoundToInt(title * Scale);
            _text.fontSize = Mathf.RoundToInt(text * Scale);
            _small.fontSize = Mathf.RoundToInt(small * Scale);
        }

        static GUIStyle NewStyle(Color color)
        {
            var style = new GUIStyle { wordWrap = true };
            style.normal.textColor = color;
            return style;
        }
    }
}
