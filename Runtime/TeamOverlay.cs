using System;
using System.Collections.Generic;
using UnityEngine;

namespace PeakStamina
{
    internal sealed class TeamOverlay : IDisposable
    {
        private readonly PlayerOutlines outlines = new PlayerOutlines();
        private readonly ItemOverlay items = new ItemOverlay();
        private readonly List<Character> visible = new List<Character>();
        private readonly MarkerLayout layout = new MarkerLayout();
        private readonly UnityCanvas canvas = new UnityCanvas();
        private readonly PlayerRoster roster;
        private readonly OverlaySettings settings;
        private readonly List<Marker> markers = new List<Marker>();
        private Camera cachedCamera;
        private MainCamera cameraOwner;

        private struct Marker
        {
            public Indicator Point;
            public Teammate Player;
        }

        public TeamOverlay(PlayerRoster roster, OverlaySettings settings)
        {
            this.roster = roster;
            this.settings = settings;
        }

        private Camera ActiveCamera()
        {
            if (cameraOwner != MainCamera.instance || !cachedCamera)
            {
                cameraOwner = MainCamera.instance;
                cachedCamera = cameraOwner ? cameraOwner.GetComponent<Camera>() : null;
            }
            return cachedCamera && cachedCamera.isActiveAndEnabled ? cachedCamera : Camera.main;
        }

        public void Draw(bool menuOpen, string notice)
        {
            bool enabled = settings[Option.Overlay];
            visible.Clear();
            markers.Clear();
            if (enabled || menuOpen) roster.Refresh();
            var local = Character.localCharacter;
            var camera = (enabled || menuOpen) && local && local.data ? ActiveCamera() : null;
            if (!camera || !settings.ShowItems) items.Clear();
            if (!camera && !enabled && notice == null)
            {
                outlines.Dispose();
                return;
            }
            float scale = Mathf.Clamp(Screen.height / 1080f, 1f, 1.7f);
            int width = Mathf.RoundToInt(Screen.width / scale);
            int height = Mathf.RoundToInt(Screen.height / scale);
            layout.Begin(width, height, 0);
            Vector3 origin = Vector3.zero;
            if (camera && width >= 100 && height >= 100)
            {
                if (local.data.dead || !TryPosition(local, out origin)) origin = camera.transform.position;
                Collect(camera, enabled && settings[Option.Markers], origin);
            }
            outlines.Draw(camera, visible, settings.Width);
            canvas.Begin(Vector2.zero, scale, true);
            if (enabled)
            {
                int bottom = TeamLists.Draw(canvas, roster.Team, settings, width, height);
                layout.ListsBottom = bottom;
                foreach (var marker in markers)
                {
                    string label = marker.Player.Label(settings);
                    layout.Draw(canvas, marker.Point, label, Interface.Tint(marker.Player.State), canvas.Measure(label));
                }
                if (camera && width >= 100 && height >= 100 && settings.ShowItems)
                    items.Draw(camera, origin, layout, canvas, settings);
            }
            if (notice != null) canvas.Hud(0, 30, width, notice, Ink.Text, Align.Center);
        }

        private void Collect(Camera camera, bool showMarkers, Vector3 origin)
        {
            for (int i = 0; i < roster.Team.Count; i++)
            {
                var row = roster.Team[i];
                var player = roster.Characters[i];
                Vector3 position;
                if (row.Local || !TryPosition(player, out position)) continue;
                var delta = position - origin;
                float range = delta.magnitude;
                row.HasLocation = true;
                row.Meters = Mathf.RoundToInt(range);
                row.Height = Mathf.RoundToInt(delta.y);
                if (!showMarkers || !settings.InRange(range)) continue;
                bool dead = row.State == Condition.Dead;
                if (dead && !settings[Option.LastPositions]) continue;
                if (!dead && !player.warping && HasPart(player, BodypartType.Head))
                    position = player.Head + Vector3.up * .22f;
                Vector3 projected = camera.WorldToViewportPoint(position);
                if (!Finite(projected)) continue;
                var point = layout.Project(projected.x, projected.y, projected.z);
                if (!dead && settings[Option.Outline] && projected.z > 0 && projected.x > -.08f &&
                    projected.x < 1.08f && projected.y > -.22f && projected.y < 1.22f)
                    visible.Add(player);
                if (!point.Edge || settings[Option.Directions])
                    markers.Add(new Marker { Point = point, Player = row });
            }
        }

        private static bool TryPosition(Character player, out Vector3 position)
        {
            position = Vector3.zero;
            if (player.data.dead)
            {
                position = player.LastLivingPosition;
                return position != Vector3.zero && Finite(position);
            }
            if (!player.warping && !HasPart(player, BodypartType.Torso)) return false;
            position = player.VirtualCenter;
            return Finite(position);
        }

        private static bool HasPart(Character player, BodypartType part)
        {
            var rig = player.refs == null ? null : player.refs.ragdoll;
            Bodypart body;
            return rig && rig.partDict != null && rig.partDict.TryGetValue(part, out body) && body;
        }

        private static bool Finite(Vector3 point)
        {
            return !float.IsNaN(point.sqrMagnitude) && !float.IsInfinity(point.sqrMagnitude);
        }

        public void Dispose()
        {
            items.Clear();
            outlines.Dispose();
        }
    }
}
