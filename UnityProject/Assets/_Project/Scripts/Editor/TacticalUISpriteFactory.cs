using System.IO;
using UnityEditor;
using UnityEngine;

namespace SilenceGun.Editor
{
    public static class TacticalUISpriteFactory
    {
        public const string UIDir = "Assets/_Project/Art/UI";

        public static void GenerateAllSprites()
        {
            if (!Directory.Exists(UIDir)) Directory.CreateDirectory(UIDir);

            CreateChamferedPanel("UI_PanelChamfered.png", 128, new Color(0.06f, 0.08f, 0.07f, 0.88f), new Color(0.75f, 0.78f, 0.72f, 0.34f), new Vector4(26, 26, 26, 26));
            CreateChamferedPanel("UI_PanelGoldHeader.png", 128, new Color(0.11f, 0.13f, 0.11f, 0.94f), new Color(0.92f, 0.72f, 0.28f, 0.78f), new Vector4(26, 26, 26, 26));
            CreatePill("UI_PillBadge.png", 128, 64, new Color(0.09f, 0.11f, 0.10f, 0.88f), new Color(1f, 1f, 1f, 0.28f));

            CreateCircleActionBtn("UI_CircleActionBtn.png", 256);
            CreateCircleRing("UI_CircleRingGauge.png", 256, 0.76f, 0.92f);

            CreateScopeIcon("UI_Icon_Scope.png", 128);
            CreateBulletIcon("UI_Icon_Bullet.png", 128);
            CreateBreathIcon("UI_Icon_Breath.png", 128);
            CreateDaggerIcon("UI_Icon_Dagger.png", 128);
            CreateSwapIcon("UI_Icon_Swap.png", 128);

            CreateHitMarker("UI_HitMarker.png", 128);
            CreateDamageVignette("UI_DamageVignette.png", 256);
            CreateDetectionArc("UI_DetectionArc.png", 256);

            string mapPath = $"{UIDir}/UI_BriefingMap_Normandy.png";
            if (!File.Exists(mapPath)) CreateNormandyMap("UI_BriefingMap_Normandy.png", 1024, 640);
            else ImportExistingSprite(mapPath, 1024);

            ImportExistingSprite($"{UIDir}/UI_Recon_Officer.png", 512);
            ImportExistingSprite($"{UIDir}/UI_Recon_Crane.png", 512);
            ImportExistingSprite($"{UIDir}/UI_Recon_Alarm.png", 512);
            ImportExistingSprite($"{UIDir}/UI_Recon_Barrel.png", 512);

            CreateSecretStamp("UI_SecretStamp.png", 384, 128);
            CreateRouteChevronTexture("UI_RouteChevron.png", 256);

            AssetDatabase.SaveAssets();
        }

        public static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{UIDir}/{fileName}");
        }

        private static void ImportExistingSprite(string path, int maxAndroidSize)
        {
            if (!File.Exists(path)) return;
            AssetDatabase.ImportAsset(path);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            var android = imp.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = maxAndroidSize;
            android.format = TextureImporterFormat.ASTC_4x4;
            imp.SetPlatformTextureSettings(android);
            imp.SaveAndReimport();
        }

        private static void SaveAndConfigure(Texture2D tex, string fileName, Vector4 border = default)
        {
            int maxSide = Mathf.Max(tex.width, tex.height);
            string path = $"{UIDir}/{fileName}";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spriteBorder = border;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;

            var android = imp.GetPlatformTextureSettings("Android");
            android.overridden = true;
            android.maxTextureSize = Mathf.Max(512, Mathf.NextPowerOfTwo(maxSide));
            android.format = TextureImporterFormat.ASTC_4x4;
            imp.SetPlatformTextureSettings(android);
            imp.SaveAndReimport();
        }

        private static void CreateChamferedPanel(string file, int s, Color fill, Color borderCol, Vector4 sliceBorder)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            const float cut = 14f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Min(x, s - 1 - x);
                    float dy = Mathf.Min(y, s - 1 - y);
                    float d = dx + dy;
                    if (d < cut)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else
                    {
                        bool isBorder = dx < 2.2f || dy < 2.2f || d < cut + 2.6f;
                        float grad = Mathf.Lerp(0.86f, 1.08f, y / (float)s);
                        Color c = isBorder ? borderCol : new Color(fill.r * grad, fill.g * grad, fill.b * grad, fill.a);
                        tex.SetPixel(x, y, c);
                    }
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file, sliceBorder);
        }

        private static void CreatePill(string file, int w, int h, Color fill, Color border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float r = h * 0.48f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float cx = Mathf.Clamp(x, r, w - 1 - r);
                    float cy = h * 0.5f;
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float aa = Mathf.Clamp01(r - dist + 0.5f);
                    if (aa <= 0.01f) { tex.SetPixel(x, y, Color.clear); continue; }
                    bool edge = dist > r - 2.4f;
                    Color c = edge ? border : fill;
                    c.a *= aa;
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file, new Vector4(30, 14, 30, 14));
        }

        private static void CreateCircleActionBtn(string file, int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float c = s * 0.5f;
            float outer = c * 0.94f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c, dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r > outer) { tex.SetPixel(x, y, Color.clear); continue; }
                    float aa = Mathf.Clamp01(outer - r + 0.6f);
                    float ring = r > outer * 0.88f ? 1f : 0f;
                    float inner = 1f - Mathf.Clamp01(r / (outer * 0.88f));
                    float grad = Mathf.Lerp(0.75f, 1.15f, y / (float)s);
                    Color baseCol = Color.Lerp(new Color(0.16f, 0.19f, 0.18f, 0.90f), new Color(0.32f, 0.36f, 0.34f, 0.94f), inner * 0.65f) * grad;
                    Color col = ring > 0.5f ? new Color(0.88f, 0.90f, 0.85f, 0.62f) : baseCol;
                    col.a *= aa;
                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file);
        }

        private static void CreateCircleRing(string file, int s, float rIn, float rOut)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float r = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                    float a = Mathf.Clamp01((r - rIn) * 28f) * Mathf.Clamp01((rOut - r) * 28f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file);
        }

        private static void CreateScopeIcon(string file, int s)
        {
            var tex = ClearTex(s);
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c, dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    bool ring = r > 32 && r < 40;
                    bool ticks = (Mathf.Abs(dx) < 3f && r > 14 && r < 52) || (Mathf.Abs(dy) < 3f && r > 14 && r < 52);
                    bool dot = r < 5f;
                    if (ring || ticks || dot) tex.SetPixel(x, y, Color.white);
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file);
        }

        private static void CreateBulletIcon(string file, int s)
        {
            var tex = ClearTex(s);
            for (int y = 20; y < 108; y++)
            {
                float halfW;
                if (y < 72) halfW = 16f;
                else halfW = Mathf.Lerp(16f, 0f, Mathf.Pow((y - 72f) / 36f, 1.35f));
                for (int x = 0; x < s; x++)
                {
                    if (Mathf.Abs(x - 64f) <= halfW && !(y > 30 && y < 34))
                        tex.SetPixel(x, y, Color.white);
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file);
        }

        private static void CreateBreathIcon(string file, int s)
        {
            var tex = ClearTex(s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - 64f;
                    float dy = y - 58f;
                    bool trachea = Mathf.Abs(dx) < 5f && y >= 56 && y <= 104;
                    bool leftLung = ((dx + 22f) * (dx + 22f)) / 360f + ((dy + 6f) * (dy + 6f)) / 820f < 1f;
                    bool rightLung = ((dx - 22f) * (dx - 22f)) / 360f + ((dy + 6f) * (dy + 6f)) / 820f < 1f;
                    if (trachea || leftLung || rightLung) tex.SetPixel(x, y, Color.white);
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file);
        }

        private static void CreateDaggerIcon(string file, int s)
        {
            var tex = ClearTex(s);
            for (int y = 18; y < 110; y++)
            {
                for (int x = 18; x < 110; x++)
                {
                    float u = (x - 64f) * 0.707f + (y - 64f) * 0.707f;
                    float v = -(x - 64f) * 0.707f + (y - 64f) * 0.707f;
                    bool blade = u > -8f && u < 48f && Mathf.Abs(v) < Mathf.Lerp(9f, 0f, Mathf.Clamp01((u + 8f) / 56f));
                    bool guard = u > -15f && u < -7f && Mathf.Abs(v) < 22f;
                    bool handle = u > -40f && u <= -15f && Mathf.Abs(v) < 6f;
                    if (blade || guard || handle) tex.SetPixel(x, y, Color.white);
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file);
        }

        private static void CreateSwapIcon(string file, int s)
        {
            var tex = ClearTex(s);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    bool topBar = y > 74 && y < 86 && x > 26 && x < 92;
                    bool topHead = x >= 82 && x < 104 && Mathf.Abs(y - 80) < (104 - x) * 0.85f;
                    bool botBar = y > 42 && y < 54 && x > 36 && x < 102;
                    bool botHead = x > 24 && x <= 46 && Mathf.Abs(y - 48) < (x - 24) * 0.85f;
                    if (topBar || topHead || botBar || botHead) tex.SetPixel(x, y, Color.white);
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file);
        }

        private static void CreateHitMarker(string file, int s)
        {
            var tex = ClearTex(s);
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = Mathf.Abs(x - c);
                    float dy = Mathf.Abs(y - c);
                    float diag = Mathf.Abs(dx - dy);
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (diag < 3.6f && dist > 14f && dist < 44f)
                    {
                        tex.SetPixel(x, y, Color.white);
                    }
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file);
        }

        private static void CreateDamageVignette(string file, int s)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - c) / c;
                    float ny = (y - c) / c;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Clamp01((r - 0.55f) / 0.65f);
                    a *= a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file);
        }

        private static void CreateDetectionArc(string file, int s)
        {
            var tex = ClearTex(s);
            float c = s * 0.5f;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - c, dy = y - c;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / c;
                    if (r < 0.66f || r > 0.86f) continue;
                    float angle = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg; // 0 = top
                    if (Mathf.Abs(angle) > 36f) continue;
                    float edge = Mathf.Clamp01((36f - Mathf.Abs(angle)) / 10f);
                    float radial = 1f - Mathf.Abs((r - 0.76f) / 0.10f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(edge * radial * 1.4f)));
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file);
        }

        private static void CreateNormandyMap(string file, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float v = y / (float)h;
                    float paper = Mathf.PerlinNoise(u * 8f, v * 8f) * 0.1f + Mathf.PerlinNoise(u * 26f, v * 26f) * 0.05f;
                    float vignette = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 0.45f;
                    Color col = new Color(0.14f + paper * 0.45f, 0.16f + paper * 0.42f, 0.13f + paper * 0.35f, 0.94f);
                    col *= Mathf.Clamp01(1.08f - vignette);

                    // Topographic contour lines
                    float elev = Mathf.PerlinNoise(u * 3.8f + 1.2f, v * 3.8f + 0.7f);
                    if (Mathf.Abs((elev * 12f) - Mathf.Round(elev * 12f)) < 0.045f)
                        col = Color.Lerp(col, new Color(0.55f, 0.52f, 0.38f, 1f), 0.25f);

                    // Tactical grid lines
                    if (x % 96 == 0 || y % 96 == 0)
                        col = Color.Lerp(col, new Color(0.75f, 0.78f, 0.65f, 1f), 0.16f);

                    // Railway line down center
                    if (Mathf.Abs(u - 0.50f) < 0.012f && (Mathf.Abs(u - 0.50f) > 0.006f || (y % 20 < 6)))
                        col = Color.Lerp(col, new Color(0.92f, 0.85f, 0.68f, 1f), 0.45f);

                    // Bunker footprint rectangle at top center
                    if (u > 0.37f && u < 0.63f && v > 0.74f && v < 0.86f)
                    {
                        bool edge = u < 0.38f || u > 0.62f || v < 0.755f || v > 0.845f;
                        col = Color.Lerp(col, edge ? new Color(0.95f, 0.82f, 0.42f) : new Color(0.30f, 0.28f, 0.22f), edge ? 0.85f : 0.45f);
                    }

                    // Perimeter frame
                    if (x < 6 || x >= w - 6 || y < 6 || y >= h - 6)
                        col = new Color(0.84f, 0.70f, 0.34f, 0.8f);

                    tex.SetPixel(x, y, col);
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file);
        }

        private static void CreateSecretStamp(string file, int w, int h)
        {
            var tex = ClearTex(w, h);
            Color red = new Color(0.88f, 0.18f, 0.14f, 0.94f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool outer = x < 10 || x >= w - 10 || y < 10 || y >= h - 10;
                    bool inner = (x >= 18 && x <= 22 && y >= 18 && y < h - 18) ||
                                 (x >= w - 22 && x <= w - 18 && y >= 18 && y < h - 18) ||
                                 (y >= 18 && y <= 22 && x >= 18 && x < w - 18) ||
                                 (y >= h - 22 && y <= h - 18 && x >= 18 && x < w - 18);
                    float grain = Mathf.PerlinNoise(x * 0.25f, y * 0.25f);
                    if ((outer || inner) && grain > 0.22f)
                    {
                        Color c = red;
                        c.a *= Mathf.Clamp01(grain * 1.4f);
                        tex.SetPixel(x, y, c);
                    }
                    else
                    {
                        tex.SetPixel(x, y, new Color(0.55f, 0.08f, 0.06f, 0.22f));
                    }
                }
            }
            tex.Apply();
            SaveAndConfigure(tex, file, new Vector4(28, 28, 28, 28));
        }

        private static void CreateRouteChevronTexture(string file, int size)
        {
            var tex = ClearTex(size, size);
            var pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float ax = Mathf.Abs(u - 0.5f) * 2f; // 0 at center, 1 at side

                    // Soft edge fade near left/right borders
                    float sideFade = Mathf.Clamp01((0.92f - ax) / 0.14f);

                    // Two stacked forward-pointing (+V) chevrons
                    float peak1 = 0.42f;
                    float peak2 = 0.90f;
                    float d1 = Mathf.Abs(v - (peak1 - ax * 0.30f));
                    float d2 = Mathf.Abs(v - (peak2 - ax * 0.30f));
                    float d = Mathf.Min(d1, d2);

                    float core = 1f - Mathf.SmoothStep(0.032f, 0.068f, d);
                    float glow = (1f - Mathf.SmoothStep(0.055f, 0.155f, d)) * 0.42f;
                    float alpha = Mathf.Clamp01((core + glow) * sideFade);

                    // Subtle thin dashed edge rails for path readability
                    float rail = 1f - Mathf.SmoothStep(0.015f, 0.045f, Mathf.Abs(ax - 0.80f));
                    alpha = Mathf.Max(alpha, rail * 0.28f);

                    Color col = Color.Lerp(new Color(1f, 0.96f, 0.82f, alpha), new Color(1f, 1f, 1f, alpha), core);
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();

            string path = $"{UIDir}/{file}";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path);
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = true;
                var android = imp.GetPlatformTextureSettings("Android");
                android.overridden = true;
                android.maxTextureSize = 256;
                android.format = TextureImporterFormat.ASTC_4x4;
                imp.SetPlatformTextureSettings(android);
                imp.SaveAndReimport();
            }
        }

        private static Texture2D ClearTex(int s) => ClearTex(s, s);
        private static Texture2D ClearTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var clear = new Color32[w * h];
            tex.SetPixels32(clear);
            return tex;
        }
    }
}
