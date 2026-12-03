using System.Collections.Generic;
using UnityEngine;

namespace Balatruc.Presentation.Hud
{
    /// <summary>
    /// Sprites blancos de rectángulo redondeado, generados en memoria, para Image en modo Sliced (9 partes):
    /// relleno o solo el contorno. Se tiñen con Image.color. Las medidas son en píxeles a 1080p, como los
    /// tokens del Design System (radius.m = 12, stroke.m = 3). Se crean una vez por medida.
    /// </summary>
    public static class RoundedSprite
    {
        private static readonly Dictionary<(int, int), Sprite> Cache = new Dictionary<(int, int), Sprite>();

        /// <summary>Rectángulo redondeado relleno.</summary>
        public static Sprite Fill(int radius) => Get(radius, 0);

        /// <summary>Solo el contorno, de <paramref name="stroke"/> píxeles; por dentro, transparente.</summary>
        public static Sprite Frame(int radius, int stroke) => Get(radius, stroke);

        private static Sprite Get(int radius, int stroke)
        {
            radius = Mathf.Max(1, radius);
            if (Cache.TryGetValue((radius, stroke), out var cached) && cached != null) return cached;

            int border = Mathf.Max(radius, stroke) + 1; // las esquinas caben enteras en las 9 partes
            int size = border * 2 + 2;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"RoundedRect r{radius} s{stroke}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };

            var pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Distancia con signo al borde del rectángulo redondeado (negativa dentro).
                float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude
                                + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;

                float alpha = Mathf.Clamp01(0.5f - outside);
                if (stroke > 0) alpha *= Mathf.Clamp01(outside + stroke + 0.5f);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                                       SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.name = texture.name;
            sprite.hideFlags = HideFlags.DontSave;
            Cache[(radius, stroke)] = sprite;
            return sprite;
        }
    }
}
