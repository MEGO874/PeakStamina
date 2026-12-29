using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace PeakStamina
{
    internal sealed class MenuFocus : MenuWindow
    {
        public override bool selectOnOpen { get { return false; } }
        public override bool closeOnPause { get { return true; } }
    }

    internal sealed class GameMenu
    {
        private readonly MenuPanel panel;
        private readonly Transform owner;
        private readonly UnityCanvas canvas = new UnityCanvas();
        private readonly Action save;
        private MenuFocus window;
        private Vector2 offset, dragOrigin, pointer;
        private bool dragging, dirty;

        public bool Open { get { return window && window.gameObject.activeSelf; } }

        public GameMenu(Transform owner, MenuPanel panel, Action save)
        {
            this.owner = owner;
            this.panel = panel;
            this.save = save;
        }

        public void Toggle()
        {
            if (Open) { Close(); return; }
            if (window) Close();
            var focus = new GameObject("Peak Stamina menu");
            focus.transform.SetParent(owner, false);
            window = focus.AddComponent<MenuFocus>();
        }

        public void Close()
        {
            if (window) Object.Destroy(window.gameObject);
            window = null;
            dragging = false;
            panel.Release();
            Commit();
        }

        private void Commit()
        {
            if (dirty) save();
            dirty = false;
        }

        private float Scale
        {
            get
            {
                float zoom = Mathf.Clamp(Screen.height / 1080f, .95f, 1.6f);
                float limit = Mathf.Min((Screen.width - 12f) / MenuPanel.Width, (Screen.height - 12f) / MenuPanel.Height);
                return Mathf.Max(.1f, Mathf.Min(zoom, limit));
            }
        }

        private Vector2 Origin(float scale)
        {
            var center = new Vector2(Screen.width - MenuPanel.Width * scale, Screen.height - MenuPanel.Height * scale) * .5f;
            return new Vector2(Mathf.Round(Mathf.Clamp(center.x + offset.x, 0, center.x * 2)),
                Mathf.Round(Mathf.Clamp(center.y + offset.y, 0, center.y * 2)));
        }

        public bool Update()
        {
            if (!Open)
            {
                if (window || dirty) Close();
                return false;
            }
            var mouse = Mouse.current;
            if (mouse == null || !Application.isFocused) return false;
            var position = mouse.position.ReadValue();
            position.y = Screen.height - position.y;
            float scale = Scale;
            pointer = (position - Origin(scale)) / scale;
            int x = Mathf.FloorToInt(pointer.x), y = Mathf.FloorToInt(pointer.y);
            float scroll = mouse.scroll.ReadValue().y;
            if (scroll != 0 && x >= 0 && x < MenuPanel.Width && y >= 0 && y < MenuPanel.Height)
                panel.Scroll(scroll > 0 ? -1 : 1);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                switch (panel.Click(x, y))
                {
                    case MenuAction.Close: Close(); break;
                    case MenuAction.Stamina: return true;
                    case MenuAction.Drag:
                        dragging = true;
                        dragOrigin = position - offset;
                        break;
                    case MenuAction.Save: dirty = true; break;
                }
            }
            if (mouse.leftButton.isPressed)
            {
                if (dragging) offset = position - dragOrigin;
                else panel.Drag(x);
            }
            else
            {
                dragging = false;
                panel.Release();
                Commit();
            }
            return false;
        }

        public void Draw(bool stamina)
        {
            if (!Open) return;
            float scale = Scale;
            canvas.Begin(Origin(scale), scale, false);
            panel.Draw(canvas, stamina, (int)pointer.x, (int)pointer.y);
        }
    }
}
