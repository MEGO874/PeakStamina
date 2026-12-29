using System;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

namespace PeakStamina
{
    public sealed class Hotkey : MonoBehaviour
    {
        private const float NoticeSeconds = 2.2f;
        private static Hotkey instance;
        private readonly StaminaMode mode = new StaminaMode();
        private readonly OverlaySettings settings = new OverlaySettings();
        private readonly PlayerRoster roster = new PlayerRoster();
        private GameMenu menu;
        private TeamOverlay overlay;
        private string profile, notice;
        private float noticeUntil, retryOverlay;
        private int lastDraw = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Startup()
        {
            if (instance) return;
            var host = new GameObject("Peak Stamina");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<Hotkey>();
        }

        private void Awake()
        {
            profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PeakStamina", "overlay.ini");
            try { settings.Load(profile); }
            catch (Exception error) { Debug.LogWarning("Peak Stamina settings: " + error.Message); }
            menu = new GameMenu(transform, new MenuPanel(settings, roster.Team), Save);
            overlay = new TeamOverlay(roster, settings);
            Notify("[Insert] Menu     [J] Stamina     [F8] HUD");
        }

        private void Save()
        {
            try { settings.Save(profile); }
            catch (Exception error)
            {
                Debug.LogWarning("Peak Stamina settings: " + error.Message);
                Notify("Settings could not be saved");
            }
        }

        private void Notify(string text)
        {
            notice = text;
            noticeUntil = Time.unscaledTime + NoticeSeconds;
        }

        private static bool EditingText()
        {
            var events = EventSystem.current;
            var target = events ? events.currentSelectedGameObject : null;
            if (!target) return false;
            var input = target.GetComponent<TMP_InputField>();
            if (input && input.isFocused) return true;
            var legacy = target.GetComponent<InputField>();
            return legacy && legacy.isFocused;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            bool pressed = keyboard != null && keyboard.jKey.wasPressedThisFrame;
            bool insert = keyboard != null && keyboard.insertKey.wasPressedThisFrame;
            bool hud = keyboard != null && keyboard.f8Key.wasPressedThisFrame;
            bool allowed = Application.isFocused && (pressed || insert || hud) && !EditingText();
            if (insert && allowed) menu.Toggle();
            if (hud && allowed)
            {
                settings[Option.Overlay] = !settings[Option.Overlay];
                Notify(settings[Option.Overlay] ? "[F8] HUD ON" : "[F8] HUD OFF");
                Save();
            }
            bool changed = mode.UpdateKey(pressed, keyboard != null && keyboard.jKey.isPressed, allowed);
            if (menu.Update() && !changed)
            {
                mode.Toggle();
                changed = true;
            }
            if (changed) Notify(mode.Enabled ? "[J] STAMINA ON" : "[J] STAMINA OFF");
        }

        private void LateUpdate()
        {
            var keyboard = Keyboard.current;
            if (menu.Open && Application.isFocused && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                menu.Close();
            if (mode.Enabled) mode.Refresh();
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || lastDraw == Time.frameCount) return;
            lastDraw = Time.frameCount;
            var color = GUI.color;
            var matrix = GUI.matrix;
            int depth = GUI.depth;
            try
            {
                GUI.color = Color.white;
                GUI.depth = -1000;
                GUI.matrix = Matrix4x4.identity;
                if (Time.unscaledTime >= retryOverlay)
                {
                    try { overlay.Draw(menu.Open, Time.unscaledTime < noticeUntil ? notice : null); }
                    catch (Exception error)
                    {
                        retryOverlay = Time.unscaledTime + 3f;
                        Debug.LogException(error);
                    }
                }
                menu.Draw(mode.Enabled);
            }
            finally
            {
                GUI.color = color;
                GUI.depth = depth;
                GUI.matrix = matrix;
            }
        }

        private void OnDestroy()
        {
            if (menu != null) menu.Close();
            if (overlay != null) overlay.Dispose();
            IconTextures.Clear();
            mode.Release();
            if (instance == this) instance = null;
        }
    }
}
