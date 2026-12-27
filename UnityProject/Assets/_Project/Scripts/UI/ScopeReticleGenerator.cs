using UnityEngine;

namespace SilenceGun.UI
{
    public static class ScopeReticleGenerator
    {
        public static Sprite CreateOpticalMaskSprite(int size = 1024)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            float half = size * 0.5f;
            float lensRadius = half * 0.80f;
            float bezelWidth = half * 0.045f;
            float vignetteStart = lensRadius * 0.72f;

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = y - half;
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    if (r >= lensRadius + bezelWidth)
                    {
                        pixels[y * size + x] = new Color32(4, 5, 5, 255);
                    }
                    else if (r >= lensRadius)
                    {
                        // Metallic chamfered ocular rim
                        float u = (r - lensRadius) / bezelWidth;
                        float highlight = Mathf.Sin(u * Mathf.PI) * 0.25f + Mathf.Max(0f, (-dx + dy) / lensRadius) * 0.10f;
                        byte lum = (byte)Mathf.Clamp((0.08f + highlight) * 255f, 10f, 110f);
                        pixels[y * size + x] = new Color32(lum, (byte)(lum + 3), (byte)(lum + 4), 255);
                    }
                    else
                    {
                        // Subtle anti-reflective optical lens sheen + outer glass darkening
                        float edge = Mathf.Clamp01((r - vignetteStart) / (lensRadius - vignetteStart));
                        float alpha = edge * edge * 0.62f;
                        float glint = Mathf.Exp(-Mathf.Pow((r - lensRadius * 0.88f) / 28f, 2f)) * 0.09f;
                        byte rr = (byte)Mathf.Clamp(6f + glint * 75f, 0f, 255f);
                        byte gg = (byte)Mathf.Clamp(12f + glint * 145f, 0f, 255f);
                        byte bb = (byte)Mathf.Clamp(10f + glint * 120f, 0f, 255f);
                        byte aa = (byte)Mathf.Clamp((alpha + glint * 0.35f) * 255f, 0f, 255f);
                        pixels[y * size + x] = new Color32(rr, gg, bb, aa);
                    }
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        public static Sprite CreateReticleSprite(int size = 1024)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            int c = size / 2;
            Color32 ink = new Color32(10, 14, 12, 240);
            Color32 gold = new Color32(248, 198, 72, 235);
            Color32 redDot = new Color32(255, 86, 52, 245);

            // Ultra-fine hairlines
            for (int i = 0; i < size; i++)
            {
                int dist = Mathf.Abs(i - c);
                if (dist > 8 && dist < c - 72)
                {
                    SetThick(pixels, size, i, c, 1, ink);
                    SetThick(pixels, size, c, i, 1, ink);
                }
            }

            // Thick classic German ZF39 stadia posts (left, right, bottom)
            for (int i = 0; i < size; i++)
            {
                if (i < c - 175 || i > c + 175) SetThick(pixels, size, i, c, 6, ink);
                if (i < c - 205) SetThick(pixels, size, c, i, 6, ink);
            }

            // Tapered subsonic bullet-drop holdover ladder (-1 to -6 mils)
            for (int step = 1; step <= 6; step++)
            {
                int y = c - step * 62;
                int halfLen = step % 2 == 0 ? 34 : 18;
                for (int x = c - halfLen; x <= c + halfLen; x++)
                {
                    SetThick(pixels, size, x, y, 2, ink);
                }
                if (step % 2 == 0)
                {
                    SetThick(pixels, size, c - halfLen - 4, y, 3, gold);
                    SetThick(pixels, size, c + halfLen + 4, y, 3, gold);
                }
                // Horizontal lead mil-dots
                SetThick(pixels, size, c + step * 58, c, 4, ink);
                SetThick(pixels, size, c - step * 58, c, 4, ink);
            }

            // Subtle upper stadia ticks & framing brackets
            for (int step = 1; step <= 3; step++)
            {
                int y = c + step * 62;
                for (int x = c - 10; x <= c + 10; x++) SetThick(pixels, size, x, y, 1, ink);
            }

            // Crisp luminous center aiming dot
            SetCircle(pixels, size, c, c, 4, redDot);
            SetCircle(pixels, size, c, c, 2, new Color32(255, 224, 150, 255));

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        private static void SetThick(Color32[] pixels, int size, int cx, int cy, int r, Color32 col)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                int y = cy + dy;
                if (y < 0 || y >= size) continue;
                for (int dx = -r; dx <= r; dx++)
                {
                    int x = cx + dx;
                    if (x < 0 || x >= size) continue;
                    pixels[y * size + x] = col;
                }
            }
        }

        private static void SetCircle(Color32[] pixels, int size, int cx, int cy, int r, Color32 col)
        {
            int rSq = r * r;
            for (int dy = -r; dy <= r; dy++)
            {
                int y = cy + dy;
                if (y < 0 || y >= size) continue;
                for (int dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > rSq) continue;
                    int x = cx + dx;
                    if (x < 0 || x >= size) continue;
                    pixels[y * size + x] = col;
                }
            }
        }
    }
}
