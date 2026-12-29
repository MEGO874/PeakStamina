using System;
using System.Collections.Generic;
using UnityEngine;

namespace PeakStamina
{
    internal sealed class ItemOverlay
    {
        private struct Marker : IComparable<Marker>
        {
            public Indicator Point;
            public float DistanceSquared;
            public IconArt Icon;

            public int CompareTo(Marker other)
            {
                return DistanceSquared.CompareTo(other.DistanceSquared);
            }
        }

        private readonly ItemCatalog catalog = new ItemCatalog();
        private readonly List<Marker> projected = new List<Marker>();
        private float retryAt;

        public void Clear()
        {
            projected.Clear();
            catalog.Clear();
        }

        public void Draw(Camera camera, Vector3 origin, MarkerLayout layout, ICanvas canvas, OverlaySettings settings)
        {
            if (Time.unscaledTime < retryAt) return;
            try
            {
                catalog.Refresh(settings, Character.localCharacter, origin, Time.unscaledTime);
                projected.Clear();
                foreach (var pickup in catalog.Nearby)
                {
                    if (!settings[pickup.Category] || !pickup.Available) continue;
                    Vector3 position = pickup.Loose ? pickup.Loose.Center() : pickup.Anchor;
                    float distance = (position - origin).sqrMagnitude;
                    if (float.IsNaN(distance) || float.IsInfinity(distance) || !settings.InItemRange(distance)) continue;
                    var view = camera.WorldToViewportPoint(position);
                    if (!(view.z > 0 && view.x >= 0 && view.x <= 1 && view.y >= 0 && view.y <= 1)) continue;
                    projected.Add(new Marker
                    {
                        Point = layout.Project(view.x, view.y, view.z),
                        DistanceSquared = distance,
                        Icon = pickup.Category == Option.Food ? IconArt.Burger : IconArt.Suitcase
                    });
                }
                projected.Sort();
                foreach (var marker in projected)
                    layout.DrawItem(canvas, marker.Icon, marker.Point.X, marker.Point.Y, settings.IconSize,
                        Mathf.RoundToInt(Mathf.Sqrt(marker.DistanceSquared)), settings[Option.ItemDistance]);
            }
            catch (Exception error)
            {
                Clear();
                retryAt = Time.unscaledTime + 3f;
                Debug.LogException(error);
            }
        }
    }
}
