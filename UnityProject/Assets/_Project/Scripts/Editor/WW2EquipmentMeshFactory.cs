using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SilenceGun.Editor
{
    /// <summary>
    /// Generates smooth sculpted 3D WW2 headgear and field equipment meshes
    /// so Allied Sniper and German Wehrmacht units have unmistakable period silhouettes.
    /// </summary>
    public static class WW2EquipmentMeshFactory
    {
        public const string MeshesDir = "Assets/_Project/Art/Meshes";

        public static void GenerateAllMeshes()
        {
            if (!Directory.Exists(MeshesDir)) Directory.CreateDirectory(MeshesDir);

            SaveMesh("WW2_GermanStahlhelm", BuildGermanStahlhelm());
            SaveMesh("WW2_GermanOfficerCap", BuildGermanOfficerCap());
            SaveMesh("WW2_AlliedM1Helmet", BuildAlliedM1Helmet());
            SaveMesh("WW2_SniperGhillieCape", BuildSniperGhillieCape());
            SaveMesh("WW2_SniperHood", BuildSniperHood());
            SaveMesh("WW2_GasMaskCanister", BuildGasMaskCanister());

            // Game-ready mobile-optimized Normandy 3D Conifer Trees (~900 tris, curved drooping bough cards!)
            BuildConiferTreeMeshes(isFir: true, out Mesh firTrunk, out Mesh firFoliage);
            SaveMesh("WW2_NormandyFir_Trunk", firTrunk);
            SaveMesh("WW2_NormandyFir_Foliage", firFoliage);

            BuildConiferTreeMeshes(isFir: false, out Mesh pineTrunk, out Mesh pineFoliage);
            SaveMesh("WW2_NormandyPine_Trunk", pineTrunk);
            SaveMesh("WW2_NormandyPine_Foliage", pineFoliage);

            AssetDatabase.SaveAssets();
        }

        public static Mesh LoadMesh(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Mesh>($"{MeshesDir}/{name}.asset");
        }

        private static void SaveMesh(string name, Mesh mesh)
        {
            mesh.name = name;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            string path = $"{MeshesDir}/{name}.asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                existing.vertices = mesh.vertices;
                existing.triangles = mesh.triangles;
                existing.uv = mesh.uv;
                existing.normals = mesh.normals;
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
            }
            else
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
        }

        /// <summary>
        /// Iconic German M35/M42 Stahlhelm: rounded crown, recessed temple step,
        /// outward-flared rear neck & ear skirt, slight front visor peak.
        /// Front faces +Z in local mesh space.
        /// </summary>
        private static Mesh BuildGermanStahlhelm()
        {
            const int segs = 28;
            // Ring profiles: (y, baseRadius, zOffset, rearFlareExtra, sideFlareExtra, frontPeakExtra)
            float[][] rings =
            {
                new[] {  0.145f, 0.004f,  0.000f, 0.000f, 0.000f, 0.000f }, // crown apex
                new[] {  0.138f, 0.052f,  0.000f, 0.000f, 0.000f, 0.000f },
                new[] {  0.118f, 0.092f,  0.002f, 0.002f, 0.000f, 0.000f },
                new[] {  0.086f, 0.116f,  0.002f, 0.005f, 0.002f, 0.002f },
                new[] {  0.048f, 0.126f,  0.000f, 0.010f, 0.006f, 0.004f }, // dome brow
                new[] {  0.016f, 0.129f, -0.004f, 0.016f, 0.012f, 0.012f }, // temple step
                new[] { -0.014f, 0.138f, -0.010f, 0.032f, 0.022f, 0.022f }, // flared skirt
                new[] { -0.036f, 0.148f, -0.016f, 0.044f, 0.030f, 0.026f }, // rolled rim edge
                new[] { -0.038f, 0.140f, -0.014f, 0.036f, 0.024f, 0.020f }, // inner rim lip
                new[] {  0.008f, 0.118f, -0.002f, 0.006f, 0.004f, 0.004f }, // inner wall (prevents backface gap)
            };

            return BuildLatheHelmet(segs, rings, rearDropExtra: 0.034f, frontLiftExtra: 0.022f);
        }

        /// <summary>
        /// US/British M1 netted helmet: deeper rounded dome with subtle front brim and rear lip.
        /// Front faces +Z.
        /// </summary>
        private static Mesh BuildAlliedM1Helmet()
        {
            const int segs = 28;
            float[][] rings =
            {
                new[] {  0.148f, 0.004f,  0.000f, 0.000f, 0.000f, 0.000f },
                new[] {  0.140f, 0.056f,  0.000f, 0.000f, 0.000f, 0.000f },
                new[] {  0.118f, 0.098f,  0.002f, 0.002f, 0.002f, 0.002f },
                new[] {  0.084f, 0.122f,  0.002f, 0.004f, 0.004f, 0.004f },
                new[] {  0.042f, 0.130f,  0.000f, 0.006f, 0.006f, 0.006f },
                new[] {  0.004f, 0.134f,  0.000f, 0.012f, 0.010f, 0.018f },
                new[] { -0.014f, 0.140f,  0.002f, 0.014f, 0.012f, 0.026f }, // subtle brim
                new[] { -0.016f, 0.130f,  0.000f, 0.008f, 0.006f, 0.014f }, // inner brim
                new[] {  0.020f, 0.118f,  0.000f, 0.002f, 0.002f, 0.002f }, // inner skirt
            };

            return BuildLatheHelmet(segs, rings, rearDropExtra: 0.014f, frontLiftExtra: 0.012f);
        }

        private static Mesh BuildLatheHelmet(int segs, float[][] rings, float rearDropExtra, float frontLiftExtra)
        {
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            int ringCount = rings.Length;
            for (int r = 0; r < ringCount; r++)
            {
                float yBase = rings[r][0];
                float radBase = rings[r][1];
                float zOff = rings[r][2];
                float rearExt = rings[r][3];
                float sideExt = rings[r][4];
                float frontExt = rings[r][5];
                float skirtWeight = Mathf.Clamp01((r - 3f) / 4f);

                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    float sinA = Mathf.Sin(ang);
                    float cosA = Mathf.Cos(ang); // +1 = front (+Z), -1 = rear (-Z)

                    float rearW = Mathf.Max(0f, -cosA);
                    float frontW = Mathf.Max(0f, cosA);
                    float sideW = Mathf.Abs(sinA);

                    float rad = radBase + rearW * rearExt + sideW * sideExt + frontW * frontExt;
                    // Slightly oval front-to-back like real human skull
                    float rx = rad * 0.94f;
                    float rz = rad * 1.07f;

                    float y = yBase;
                    if (r >= 5 && r <= 8)
                    {
                        y -= rearW * rearDropExtra * skirtWeight;
                        y += frontW * frontLiftExtra * skirtWeight;
                        // Ear skirt dip on Stahlhelm
                        y -= sideW * (rearDropExtra * 0.45f) * skirtWeight;
                    }

                    verts.Add(new Vector3(sinA * rx, y, cosA * rz + zOff));
                    uvs.Add(new Vector2(u * 2f, r / (float)(ringCount - 1)));
                }
            }

            int stride = segs + 1;
            for (int r = 0; r < ringCount - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a);
                    tris.Add(c);
                    tris.Add(b);
                    tris.Add(b);
                    tris.Add(c);
                    tris.Add(d);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }


        /// <summary>
        /// WW2 German Officer peaked visor cap (Schirmmütze): high flared saddle crown, recessed band,
        /// sloped visor peak in front (+Z).
        /// </summary>
        private static Mesh BuildGermanOfficerCap()
        {
            const int segs = 28;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            float[][] rings =
            {
                new[] { 0.130f, 0.004f,  0.010f, 0.00f }, // flat top center
                new[] { 0.132f, 0.138f,  0.012f, 0.02f }, // flared upper crown
                new[] { 0.118f, 0.152f,  0.012f, 0.03f }, // crown rim
                new[] { 0.070f, 0.114f,  0.002f, 0.00f }, // recessed cap band top
                new[] { 0.018f, 0.116f,  0.000f, 0.00f }, // band bottom
                new[] { 0.014f, 0.106f,  0.000f, 0.00f }, // inner rim
            };

            int ringCount = rings.Length;
            for (int r = 0; r < ringCount; r++)
            {
                float yBase = rings[r][0];
                float rad = rings[r][1];
                float zOff = rings[r][2];
                float frontLift = rings[r][3];
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    float sinA = Mathf.Sin(ang);
                    float cosA = Mathf.Cos(ang);
                    float y = yBase + Mathf.Max(0f, cosA) * frontLift;
                    verts.Add(new Vector3(sinA * rad * 0.96f, y, cosA * rad * 1.09f + zOff));
                    uvs.Add(new Vector2(u * 2f, r / (float)(ringCount - 1)));
                }
            }

            int stride = segs + 1;
            for (int r = 0; r < ringCount - 1; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a);
                    tris.Add(c);
                    tris.Add(b);
                    tris.Add(b);
                    tris.Add(c);
                    tris.Add(d);
                }
            }

            // Add front sloped peak visor bill (+Z)
            int baseIdx = verts.Count;
            const int vSegs = 12;
            for (int i = 0; i <= vSegs; i++)
            {
                float t = i / (float)vSegs;
                float ang = Mathf.Lerp(-1.05f, 1.05f, t);
                float sx = Mathf.Sin(ang);
                float cz = Mathf.Cos(ang);
                // inner edge at cap band
                verts.Add(new Vector3(sx * 0.110f, 0.024f, cz * 0.122f));
                uvs.Add(new Vector2(t, 0f));
                // outer peak edge extending forward & downward
                float reach = 0.068f * (1f - 0.35f * Mathf.Abs(sx));
                verts.Add(new Vector3(sx * (0.110f + reach * 0.55f), -0.008f - cz * 0.012f, cz * 0.122f + reach));
                uvs.Add(new Vector2(t, 1f));
            }

            for (int i = 0; i < vSegs; i++)
            {
                int i0 = baseIdx + i * 2;
                int i1 = i0 + 1;
                int i2 = i0 + 2;
                int i3 = i0 + 3;
                // top
                tris.Add(i0); tris.Add(i2); tris.Add(i1);
                tris.Add(i1); tris.Add(i2); tris.Add(i3);
                // underside
                tris.Add(i0); tris.Add(i1); tris.Add(i2);
                tris.Add(i1); tris.Add(i3); tris.Add(i2);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }


        /// <summary>
        /// Draped curved 3D Allied Sniper Ghillie Cape/Poncho wrapping smoothly around shoulders
        /// and hanging down the back (-Z) with cloth folds & ragged bottom hem.
        /// Double-sided so it reads cleanly from every TPS and briefing camera angle.
        /// </summary>
        private static Mesh BuildSniperGhillieCape()
        {
            const int cols = 16;
            const int rows = 10;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows; // 0 = neck/shoulders, 1 = hem
                float widthAngle = Mathf.Lerp(1.65f, 1.25f, v); // wider at shoulder wrap, tapers slightly
                float radiusX = Mathf.Lerp(0.24f, 0.34f, Mathf.Pow(v, 0.78f));
                float radiusZ = Mathf.Lerp(0.15f, 0.24f, Mathf.Pow(v, 0.85f));
                float yBase = Mathf.Lerp(0.17f, -0.56f, v);
                float backPush = Mathf.Lerp(-0.02f, -0.14f, v * v);

                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float ang = Mathf.Lerp(-widthAngle, widthAngle, u); // 0 = straight back (-Z)
                    float fold = Mathf.Sin(u * Mathf.PI * 6f) * 0.026f * v;
                    float raggedHem = (r == rows) ? (Mathf.Sin(u * 23f) * 0.032f + Mathf.Cos(u * 13f) * 0.018f) : 0f;

                    float x = Mathf.Sin(ang) * radiusX;
                    float z = -Mathf.Cos(ang) * radiusZ + backPush - fold;
                    float y = yBase + raggedHem - Mathf.Abs(Mathf.Sin(ang)) * 0.04f * (1f - v);
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u * 1.5f, v * 1.6f));
                }
            }

            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int a = r * stride + c;
                    int b = a + 1;
                    int d = a + stride;
                    int e = d + 1;
                    // outer face
                    tris.Add(a); tris.Add(d); tris.Add(b);
                    tris.Add(b); tris.Add(d); tris.Add(e);
                    // inner face (double-sided cloth)
                    tris.Add(a); tris.Add(b); tris.Add(d);
                    tris.Add(b); tris.Add(e); tris.Add(d);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }


        /// <summary>
        /// Camouflage sniper scrim hood draping smoothly around the back & sides of the Allied M1 helmet.
        /// Front opening faces +Z.
        /// </summary>
        private static Mesh BuildSniperHood()
        {
            const int cols = 14;
            const int rows = 7;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= rows; r++)
            {
                float v = r / (float)rows; // 0 = crown, 1 = collar drape
                float maxAng = Mathf.Lerp(1.9f, 2.05f, v); // wraps around back & sides, open in front
                float radius = Mathf.Lerp(0.118f, 0.175f, v);
                float y = Mathf.Lerp(0.140f, -0.145f, v);
                float zOff = Mathf.Lerp(-0.015f, -0.050f, v);

                for (int c = 0; c <= cols; c++)
                {
                    float u = c / (float)cols;
                    float ang = Mathf.Lerp(-maxAng, maxAng, u);
                    float ripple = Mathf.Sin(u * Mathf.PI * 5f + v * 2f) * 0.010f * v;
                    float x = Mathf.Sin(ang) * (radius + ripple);
                    float z = -Mathf.Cos(ang) * (radius + ripple) + zOff;
                    verts.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = cols + 1;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int a = r * stride + c;
                    int b = a + 1;
                    int d = a + stride;
                    int e = d + 1;
                    tris.Add(a); tris.Add(d); tris.Add(b);
                    tris.Add(b); tris.Add(d); tris.Add(e);
                    tris.Add(a); tris.Add(b); tris.Add(d);
                    tris.Add(b); tris.Add(e); tris.Add(d);
                }
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }


        /// <summary>
        /// Iconic German M38 fluted cylindrical gas-mask canister (length ~0.28m, radius ~0.06m).
        /// Oriented vertically along Y.
        /// </summary>
        private static Mesh BuildGasMaskCanister()
        {
            const int segs = 20;
            const int rings = 6;
            const float halfH = 0.14f;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float y = Mathf.Lerp(-halfH, halfH, v);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    float rib = 0.0045f * Mathf.Sin(ang * 10f);
                    float capStep = (r == 0 || r == rings) ? 0.006f : 0f;
                    float rad = 0.056f + rib + capStep;
                    verts.Add(new Vector3(Mathf.Sin(ang) * rad, y, Mathf.Cos(ang) * rad));
                    uvs.Add(new Vector2(u, v));
                }
            }

            int stride = segs + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            // Top cap
            int topCenter = verts.Count;
            verts.Add(new Vector3(0f, halfH + 0.006f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            int topRingStart = rings * stride;
            for (int s = 0; s < segs; s++)
            {
                tris.Add(topCenter);
                tris.Add(topRingStart + s + 1);
                tris.Add(topRingStart + s);
            }

            // Bottom cap
            int botCenter = verts.Count;
            verts.Add(new Vector3(0f, -halfH - 0.006f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));
            for (int s = 0; s < segs; s++)
            {
                tris.Add(botCenter);
                tris.Add(s);
                tris.Add(s + 1);
            }

            var mesh = new Mesh();
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            return mesh;
        }


        /// <summary>
        /// Generates a normalized (height = 1.0 unit) game-ready European Fir or Maritime Pine
        /// with a flared tapered trunk and curved 6-vertex arched drooping foliage bough cards.
        /// </summary>
        private static void BuildConiferTreeMeshes(bool isFir, out Mesh trunkMesh, out Mesh foliageMesh)
        {
            var tVerts = new List<Vector3>();
            var tUvs = new List<Vector2>();
            var tTris = new List<int>();

            const int tSegs = 8;
            const int tRings = 8;
            float baseRadius = isFir ? 0.036f : 0.044f;
            float topY = isFir ? 0.96f : 0.92f;
            float curveAmp = isFir ? 0.008f : 0.024f;

            for (int r = 0; r <= tRings; r++)
            {
                float v = r / (float)tRings;
                float y = v * topY;
                float rootFlare = (r == 0) ? 1.45f : (r == 1 ? 1.12f : 1.0f);
                float rad = Mathf.Lerp(baseRadius, 0.005f, Mathf.Pow(v, 0.85f)) * rootFlare;
                float cx = Mathf.Sin(v * Mathf.PI * 1.4f) * curveAmp;
                float cz = Mathf.Cos(v * Mathf.PI * 1.1f) * curveAmp * 0.5f;

                for (int s = 0; s <= tSegs; s++)
                {
                    float u = s / (float)tSegs;
                    float ang = u * Mathf.PI * 2f;
                    tVerts.Add(new Vector3(cx + Mathf.Sin(ang) * rad, y, cz + Mathf.Cos(ang) * rad));
                    tUvs.Add(new Vector2(u * 2f, v * 5f));
                }
            }

            int stride = tSegs + 1;
            for (int r = 0; r < tRings; r++)
            {
                for (int s = 0; s < tSegs; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tTris.Add(a); tTris.Add(c); tTris.Add(b);
                    tTris.Add(b); tTris.Add(c); tTris.Add(d);
                }
            }

            trunkMesh = new Mesh();
            trunkMesh.SetVertices(tVerts);
            trunkMesh.SetUVs(0, tUvs);
            trunkMesh.SetTriangles(tTris, 0);

            // Curved arched 6-vertex (4-tri) drooping bough cards spiraling upward
            var fVerts = new List<Vector3>();
            var fUvs = new List<Vector2>();
            var fTris = new List<int>();

            int totalBoughs = isFir ? 72 : 64;
            float startY = isFir ? 0.16f : 0.34f;
            float endY = 0.99f;
            const float goldenAngle = 2.3999632f;

            for (int i = 0; i < totalBoughs; i++)
            {
                float t = i / (float)(totalBoughs - 1); // 0 = bottom tier, 1 = apex
                float y = Mathf.Lerp(startY, endY, t);
                float yaw = i * goldenAngle + (isFir ? 0f : 0.8f);

                float cx = Mathf.Sin((y / topY) * Mathf.PI * 1.4f) * curveAmp;
                float cz = Mathf.Cos((y / topY) * Mathf.PI * 1.1f) * curveAmp * 0.5f;

                float radiusProfile;
                float boughLen;
                float boughWidth;
                float droop;
                if (isFir)
                {
                    // Narrow layered conical European spruce/fir
                    radiusProfile = Mathf.Pow(1f - t, 0.78f);
                    boughLen = Mathf.Lerp(0.08f, 0.28f, radiusProfile) * (0.9f + (i % 3) * 0.08f);
                    boughWidth = boughLen * 0.56f;
                    droop = Mathf.Lerp(0.02f, 0.10f, radiusProfile);
                }
                else
                {
                    // Broader Normandy maritime pine canopy
                    float crownBell = Mathf.Sin(Mathf.Clamp01(t * 1.05f) * Mathf.PI * 0.88f);
                    radiusProfile = Mathf.Max(0.25f, crownBell);
                    boughLen = Mathf.Lerp(0.11f, 0.34f, radiusProfile) * (0.88f + (i % 4) * 0.07f);
                    boughWidth = boughLen * 0.68f;
                    droop = Mathf.Lerp(0.01f, 0.06f, 1f - t);
                }

                float archUp = boughLen * (isFir ? 0.10f : 0.16f);
                Quaternion rot = Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f);
                Vector3 origin = new Vector3(cx, y, cz);

                int baseIdx = fVerts.Count;
                // 3 rows along bough length (base -> mid arch -> drooping tip), 2 cols (left/right)
                Vector3[] localPts =
                {
                    new Vector3(-boughWidth * 0.42f, 0f, 0.01f),
                    new Vector3( boughWidth * 0.42f, 0f, 0.01f),
                    new Vector3(-boughWidth * 0.56f, archUp - droop * 0.35f, boughLen * 0.52f),
                    new Vector3( boughWidth * 0.56f, archUp - droop * 0.35f, boughLen * 0.52f),
                    new Vector3(-boughWidth * 0.36f, -droop, boughLen),
                    new Vector3( boughWidth * 0.36f, -droop, boughLen),
                };
                Vector2[] localUvs =
                {
                    new Vector2(0f, 0f), new Vector2(1f, 0f),
                    new Vector2(0f, 0.52f), new Vector2(1f, 0.52f),
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                };
                // Slight roll jitter so cards catch dawn sunlight at varied angles
                Quaternion tilt = Quaternion.Euler(0f, 0f, ((i % 5) - 2) * 5.5f);
                for (int p = 0; p < 6; p++)
                {
                    fVerts.Add(origin + rot * (tilt * localPts[p]));
                    fUvs.Add(localUvs[p]);
                }

                // 4 triangles per curved bough card (double-sided via material _Cull=0)
                fTris.Add(baseIdx + 0); fTris.Add(baseIdx + 2); fTris.Add(baseIdx + 1);
                fTris.Add(baseIdx + 1); fTris.Add(baseIdx + 2); fTris.Add(baseIdx + 3);
                fTris.Add(baseIdx + 2); fTris.Add(baseIdx + 4); fTris.Add(baseIdx + 3);
                fTris.Add(baseIdx + 3); fTris.Add(baseIdx + 4); fTris.Add(baseIdx + 5);
            }

            foliageMesh = new Mesh();
            foliageMesh.SetVertices(fVerts);
            foliageMesh.SetUVs(0, fUvs);
            foliageMesh.SetTriangles(fTris, 0);
        }
    }
}
