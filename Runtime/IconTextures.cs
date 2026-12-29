using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PeakStamina
{
    internal static class IconTextures
    {
        private static readonly Dictionary<IconArt, Texture2D> textures = new Dictionary<IconArt, Texture2D>();

        public static void Draw(IconArt art, Rect destination)
        {
            Texture2D texture;
            if (!textures.TryGetValue(art, out texture))
            {
                texture = Load(art);
                textures.Add(art, texture);
            }
            if (!texture) return;
            float width = texture.width, height = texture.height;
            var uv = new Rect(art.Left / width, 1f - (art.Top + art.Height) / height, art.Width / width, art.Height / height);
            GUI.DrawTextureWithTexCoords(destination, texture, uv, true);
        }

        private static Texture2D Load(IconArt art)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            try
            {
                if (texture.LoadImage(art.Read(), true)) return texture;
                Debug.LogWarning("Could not decode " + art.Resource);
            }
            catch (Exception error) { Debug.LogWarning(error.Message); }
            Object.Destroy(texture);
            return null;
        }

        public static void Clear()
        {
            foreach (var texture in textures.Values)
                if (texture) Object.Destroy(texture);
            textures.Clear();
        }
    }
}
