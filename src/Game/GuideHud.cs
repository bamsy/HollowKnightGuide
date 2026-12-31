using System;
using UnityEngine;

namespace HollowGuide
{
    /// <summary>
    /// Unity calls this every frame. It passes the work on to the parts of the guide and draws the result.
    /// </summary>
    public class GuideHud : MonoBehaviour
    {
        readonly Notice _notice = new Notice();
        readonly ConversationWatch _conversation = new ConversationWatch();
        Navigator _navigator;
        RoomPath _path;
        Controls _controls;
        Panel _panel;
        Arrow _arrow;
        MapRoute _mapRoute;
        bool _inConversation;

        static GlobalSettings Settings
        {
            get { return HollowGuideMod.Settings; }
        }

        void Awake()
        {
            _navigator = new Navigator(_notice);
            _path = new RoomPath(_navigator);
            _controls = new Controls(_navigator, _path, _notice);
            _panel = new Panel(_navigator, _path, _notice);
            _arrow = new Arrow(_navigator, _path);
            _mapRoute = new MapRoute(_navigator);
        }

        void Update()
        {
            if (!InGame.IsPlaying())
                return;
            try
            {
                _controls.Update();
                _inConversation = _conversation.IsBusy();
                _navigator.Update();
            }
            catch (Exception e)
            {
                _navigator.Pause();
                HollowGuideMod.Instance.LogError(e);
            }
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !InGame.IsPlaying())
                return;
            if (InGame.MapIsOpen())
            {
                _panel.DrawMapHelp();
                return;
            }
            if (Settings.View == PanelView.Hidden || _inConversation)
                return;
            if (Settings.ShowArrow)
                _arrow.Draw();
            if (Settings.ShowPanel)
                _panel.Draw(); // last, so that it covers the dots
        }

        void LateUpdate()
        {
            if (Settings.ShowMapRoute && InGame.IsPlaying())
                _mapRoute.Update();
        }
    }
}
