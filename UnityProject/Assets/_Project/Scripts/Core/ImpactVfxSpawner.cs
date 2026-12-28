using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

namespace SilenceGun.Core
{
    public class ImpactVfxSpawner : MonoBehaviour
    {
        private static ImpactVfxSpawner _instance;
        private ObjectPool<ParticleSystem> _burstPool;
        private Material _particleMaterial;
        private Material _unlitFlashMaterial;
        private Material _scorchMaterial;

        public static ImpactVfxSpawner Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindAnyObjectByType<ImpactVfxSpawner>();
                    if (_instance == null)
                    {
                        var go = new GameObject("[ImpactVfxSpawner]");
                        _instance = go.AddComponent<ImpactVfxSpawner>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            _instance = null;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;

            _particleMaterial = RuntimeMaterialFactory.CreateSafeMaterial(
                "Mat_ImpactParticle",
                "Universal Render Pipeline/Particles/Unlit",
                "Universal Render Pipeline/Unlit",
                Color.white);

            _unlitFlashMaterial = RuntimeMaterialFactory.CreateSafeMaterial(
                "Mat_UnlitFallback",
                "Universal Render Pipeline/Unlit",
                "Sprites/Default",
                new Color(1f, 0.76f, 0.28f, 1f));

            _scorchMaterial = RuntimeMaterialFactory.CreateSafeMaterial(
                "Mat_UnlitFallback",
                "Universal Render Pipeline/Unlit",
                "Sprites/Default",
                new Color(0.08f, 0.07f, 0.06f, 0.92f));

            _burstPool = new ObjectPool<ParticleSystem>(
                createFunc: CreateBurst,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps => ps.gameObject.SetActive(false),
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false,
                defaultCapacity: 12,
                maxSize: 36
            );
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_particleMaterial != null) Destroy(_particleMaterial);
            if (_unlitFlashMaterial != null) Destroy(_unlitFlashMaterial);
            if (_scorchMaterial != null) Destroy(_scorchMaterial);
        }

        private ParticleSystem CreateBurst()
        {
            var go = new GameObject("PooledImpactBurst");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.55f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.48f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 6.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
            main.gravityModifier = 0.65f;
            main.useUnscaledTime = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 16) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.04f;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            if (_particleMaterial != null) renderer.sharedMaterial = _particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            go.SetActive(false);
            return ps;
        }

        public void SpawnSpark(Vector3 point, Vector3 normal)
        {
            SpawnInternal(point, normal, new Color(1f, 0.78f, 0.28f), 20, 7.5f, 0.05f, 0.14f, 0.65f, 0.48f);
        }

        public void SpawnDust(Vector3 point, Vector3 normal)
        {
            SpawnInternal(point, normal, new Color(0.76f, 0.72f, 0.64f), 14, 4.2f, 0.08f, 0.22f, 0.45f, 0.52f);
        }

        public void SpawnImpactRed(Vector3 point, Vector3 normal)
        {
            SpawnInternal(point, normal, new Color(0.85f, 0.16f, 0.14f), 14, 3.8f, 0.05f, 0.14f, 0.65f, 0.45f);
        }

        public void SpawnMuzzleSmoke(Vector3 point, Vector3 forward)
        {
            SpawnInternal(point, forward, new Color(0.86f, 0.86f, 0.84f, 0.55f), 10, 2.2f, 0.07f, 0.18f, -0.15f, 0.48f);
        }

        public void SpawnSurfaceImpact(SurfaceMaterialType surface, Vector3 point, Vector3 normal)
        {
            switch (surface)
            {
                case SurfaceMaterialType.Concrete:
                    SpawnInternal(point, normal, new Color(0.64f, 0.63f, 0.60f), 16, 4.6f, 0.06f, 0.19f, 0.75f, 0.55f);
                    SpawnInternal(point, normal, new Color(1f, 0.84f, 0.48f), 7, 6.2f, 0.03f, 0.07f, 0.85f, 0.28f);
                    break;
                case SurfaceMaterialType.Wood:
                    SpawnInternal(point, normal, new Color(0.56f, 0.39f, 0.22f), 18, 5.2f, 0.05f, 0.16f, 0.85f, 0.50f);
                    break;
                case SurfaceMaterialType.Sandbag:
                    SpawnInternal(point, normal, new Color(0.76f, 0.66f, 0.46f), 20, 4.4f, 0.09f, 0.24f, 0.55f, 0.58f);
                    break;
                case SurfaceMaterialType.Metal:
                    SpawnInternal(point, normal, new Color(1f, 0.76f, 0.25f), 22, 8.8f, 0.04f, 0.09f, 0.90f, 0.38f);
                    break;
                case SurfaceMaterialType.HeavyArmor:
                    SpawnInternal(point, normal, new Color(1f, 0.92f, 0.52f), 28, 11.5f, 0.05f, 0.11f, 0.95f, 0.42f);
                    GameEvents.RaisePlaySfx("ricochet", true);
                    break;
                case SurfaceMaterialType.Rubber:
                    SpawnInternal(point, normal, new Color(0.14f, 0.14f, 0.15f), 20, 5.5f, 0.06f, 0.16f, 0.85f, 0.48f);
                    GameEvents.RaisePlaySfx("tire_pop", true);
                    break;
                case SurfaceMaterialType.Foliage:
                    SpawnInternal(point, normal, new Color(0.28f, 0.46f, 0.20f), 16, 3.6f, 0.06f, 0.14f, 0.35f, 0.55f);
                    GameEvents.RaisePlaySfx("bush_rustle", false);
                    break;
                case SurfaceMaterialType.Grass:
                    SpawnInternal(point, normal, new Color(0.36f, 0.44f, 0.22f), 12, 3.5f, 0.06f, 0.16f, 0.55f, 0.46f);
                    break;
                default:
                    SpawnDust(point, normal);
                    break;
            }
        }

        public void SpawnFoliageRustle(Vector3 position)
        {
            SpawnInternal(position + Vector3.up * 0.55f, Vector3.up, new Color(0.30f, 0.48f, 0.21f), 9, 2.2f, 0.05f, 0.11f, 0.28f, 0.52f);
        }

        public void SpawnFootstepDust(Vector3 position, SurfaceMaterialType surface)
        {
            Color col = surface == SurfaceMaterialType.Grass || surface == SurfaceMaterialType.Foliage
                ? new Color(0.38f, 0.46f, 0.24f, 0.75f)
                : surface == SurfaceMaterialType.Concrete
                    ? new Color(0.68f, 0.67f, 0.65f, 0.65f)
                    : new Color(0.62f, 0.54f, 0.40f, 0.75f);
            SpawnInternal(position + Vector3.up * 0.06f, Vector3.up, col, 6, 1.8f, 0.08f, 0.18f, 0.20f, 0.42f);
        }

        public void SpawnBigExplosion(Vector3 center, float scale = 1.0f, bool leaveScorch = true)
        {
            // Camera shake + haptics via GameEvents (keeps Core asmdef decoupled from Cinematics)
            GameEvents.RaiseExplosionShakeRequested(center, scale);

            // Multi-burst fireball core, sparks, and outward shockwave dust
            SpawnInternal(center, Vector3.up, new Color(1.0f, 0.56f, 0.12f), 32, 9.5f * scale, 0.28f * scale, 0.75f * scale, -0.25f, 0.72f);
            SpawnInternal(center, Vector3.up, new Color(1.0f, 0.88f, 0.36f), 28, 13.5f * scale, 0.10f * scale, 0.24f * scale, 0.85f, 0.85f);
            SpawnInternal(center + Vector3.up * 0.3f, Vector3.up, new Color(0.26f, 0.24f, 0.22f), 26, 7.2f * scale, 0.45f * scale, 1.05f * scale, -0.35f, 1.15f);

            // Expanding flash sphere + transient point light + shockwave ring + rising smoke column
            StartCoroutine(AnimateExplosionFlash(center, scale));
            StartCoroutine(AnimateShockwaveRing(center, scale));
            StartCoroutine(AnimateSmokePlume(center, scale, puffs: 10, interval: 0.24f));

            if (leaveScorch)
            {
                SpawnGroundScorch(center, 2.9f * scale);
            }
        }

        public void SpawnPersistentFireSmoke(Transform anchor, float duration = 12f, bool withFlame = true)
        {
            if (anchor == null) return;
            StartCoroutine(PersistentFireSmokeRoutine(anchor, duration, withFlame));
        }

        private IEnumerator PersistentFireSmokeRoutine(Transform anchor, float duration, bool withFlame)
        {
            float elapsed = 0f;
            float nextPuff = 0f;
            while (elapsed < duration && anchor != null)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                if (elapsed >= nextPuff)
                {
                    nextPuff = elapsed + 0.38f;
                    Vector3 pos = anchor.position + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.15f, 0.45f), Random.Range(-0.35f, 0.35f));
                    if (withFlame)
                    {
                        SpawnInternal(pos, Vector3.up, new Color(1.0f, 0.48f, 0.10f), 6, 2.8f, 0.18f, 0.42f, -0.45f, 0.48f);
                    }
                    StartCoroutine(AnimateSingleSmokePuff(pos + Vector3.up * 0.25f, 0.65f, 2.6f, 1.55f));
                }
                yield return null;
            }
        }

        private IEnumerator AnimateExplosionFlash(Vector3 center, float scale)
        {
            var flashGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flashGo.name = "ExplosionFlash";
            var col = flashGo.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            flashGo.transform.position = center;
            flashGo.transform.localScale = Vector3.one * (0.9f * scale);
            var mr = flashGo.GetComponent<MeshRenderer>();
            if (mr != null && _unlitFlashMaterial != null)
            {
                mr.sharedMaterial = _unlitFlashMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", new Color(1f, 0.86f, 0.38f, 1f));
                mpb.SetColor("_Color", new Color(1f, 0.86f, 0.38f, 1f));
                mr.SetPropertyBlock(mpb);
            }

            var lightGo = new GameObject("ExplosionFlashLight");
            lightGo.transform.position = center + Vector3.up * 0.8f;
            var ptLight = lightGo.AddComponent<Light>();
            ptLight.type = LightType.Point;
            ptLight.color = new Color(1.0f, 0.62f, 0.20f);
            ptLight.range = 18f * scale;
            ptLight.intensity = 18f * scale;

            float t = 0f;
            const float dur = 0.45f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                if (flashGo != null)
                {
                    float fScale = Mathf.Lerp(0.8f, 5.2f, Mathf.Pow(u, 0.45f)) * scale;
                    flashGo.transform.localScale = Vector3.one * fScale;
                    if (u > 0.22f && flashGo.activeSelf) flashGo.SetActive(false);
                }
                if (ptLight != null)
                {
                    ptLight.intensity = Mathf.Lerp(18f * scale, 0f, u * u);
                }
                yield return null;
            }

            if (flashGo != null) Destroy(flashGo);
            if (lightGo != null) Destroy(lightGo);
        }

        private IEnumerator AnimateShockwaveRing(Vector3 center, float scale)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "ExplosionShockwave";
            var col = ring.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            ring.transform.position = new Vector3(center.x, center.y - 0.15f, center.z);
            ring.transform.localScale = new Vector3(1.2f * scale, 0.04f, 1.2f * scale);

            var mr = ring.GetComponent<MeshRenderer>();
            if (mr != null && _unlitFlashMaterial != null)
            {
                mr.sharedMaterial = _unlitFlashMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", new Color(0.92f, 0.80f, 0.62f, 0.65f));
                mpb.SetColor("_Color", new Color(0.92f, 0.80f, 0.62f, 0.65f));
                mr.SetPropertyBlock(mpb);
            }

            float t = 0f;
            const float dur = 0.34f;
            while (t < dur && ring != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float radius = Mathf.Lerp(1.2f, 13.5f, Mathf.Pow(u, 0.55f)) * scale;
                ring.transform.localScale = new Vector3(radius, Mathf.Lerp(0.18f, 0.01f, u), radius);
                yield return null;
            }

            if (ring != null) Destroy(ring);
        }

        private IEnumerator AnimateSmokePlume(Vector3 center, float scale, int puffs, float interval)
        {
            for (int i = 0; i < puffs; i++)
            {
                Vector3 pos = center + new Vector3(Random.Range(-0.9f, 0.9f) * scale, Random.Range(0.2f, 1.0f) * scale, Random.Range(-0.9f, 0.9f) * scale);
                StartCoroutine(AnimateSingleSmokePuff(pos, 1.15f * scale, 3.8f * scale, Random.Range(3.2f, 5.2f)));
                yield return new WaitForSeconds(interval);
            }
        }

        private IEnumerator AnimateSingleSmokePuff(Vector3 startPos, float startSize, float endSize, float lifetime)
        {
            var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            puff.name = "ExplosionSmokePuff";
            var col = puff.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            puff.transform.position = startPos;
            puff.transform.localScale = Vector3.one * startSize;

            var mr = puff.GetComponent<MeshRenderer>();
            if (mr != null && _unlitFlashMaterial != null)
            {
                mr.sharedMaterial = _unlitFlashMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                float shade = Random.Range(0.10f, 0.22f);
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", new Color(shade, shade * 0.96f, shade * 0.92f, 0.85f));
                mpb.SetColor("_Color", new Color(shade, shade * 0.96f, shade * 0.92f, 0.85f));
                mr.SetPropertyBlock(mpb);
            }

            Vector3 drift = new Vector3(Random.Range(-0.75f, 0.75f), Random.Range(1.8f, 3.1f), Random.Range(-0.55f, 0.55f));
            float t = 0f;
            while (t < lifetime && puff != null)
            {
                float dt = Time.deltaTime;
                t += dt;
                float u = Mathf.Clamp01(t / lifetime);
                puff.transform.position += drift * dt * Mathf.Lerp(1.2f, 0.45f, u);
                float curScale = u < 0.75f
                    ? Mathf.Lerp(startSize, endSize, u / 0.75f)
                    : Mathf.Lerp(endSize, 0.05f, (u - 0.75f) / 0.25f);
                puff.transform.localScale = Vector3.one * curScale;
                yield return null;
            }

            if (puff != null) Destroy(puff);
        }

        private void SpawnGroundScorch(Vector3 center, float diameter)
        {
            Vector3 pos = center;
            int mask = (1 << 0) | (1 << 8);
            if (Physics.Raycast(center + Vector3.up * 2.5f, Vector3.down, out RaycastHit hit, 8f, mask, QueryTriggerInteraction.Ignore))
            {
                pos = hit.point + hit.normal * 0.03f;
            }
            else
            {
                pos.y = 0.03f;
            }

            var scorch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            scorch.name = "ExplosionScorchMark";
            var col = scorch.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            scorch.transform.position = pos;
            scorch.transform.localScale = new Vector3(diameter, 0.015f, diameter);

            var mr = scorch.GetComponent<MeshRenderer>();
            if (mr != null && _scorchMaterial != null)
            {
                mr.sharedMaterial = _scorchMaterial;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        public void SpawnBrassShell(Vector3 origin, Vector3 rightDir, Vector3 upDir)
        {
            var shell = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shell.name = "EjectedBrassShell";
            shell.transform.position = origin;
            shell.transform.localScale = new Vector3(0.014f, 0.032f, 0.014f);
            shell.transform.rotation = Random.rotation;

            var col = shell.GetComponent<Collider>();
            if (col != null) col.enabled = false;

            var mr = shell.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (_particleMaterial != null) mr.sharedMaterial = _particleMaterial;
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", new Color(0.92f, 0.72f, 0.24f, 1f));
                mpb.SetColor("_Color", new Color(0.92f, 0.72f, 0.24f, 1f));
                mr.SetPropertyBlock(mpb);
            }

            StartCoroutine(AnimateBrassShell(shell, rightDir * Random.Range(1.6f, 2.4f) + upDir * Random.Range(1.5f, 2.2f)));
        }

        private IEnumerator AnimateBrassShell(GameObject shell, Vector3 initialVel)
        {
            Vector3 vel = initialVel;
            Vector3 spin = new Vector3(Random.Range(420f, 780f), Random.Range(320f, 640f), Random.Range(180f, 420f));
            float t = 0f;
            const float dur = 1.25f;
            while (t < dur && shell != null)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                vel += Vector3.down * (9.81f * dt);
                shell.transform.position += vel * dt;
                shell.transform.Rotate(spin * dt, Space.Self);
                yield return null;
            }
            if (shell != null) Destroy(shell);
        }

        private void SpawnInternal(
            Vector3 point,
            Vector3 normal,
            Color color,
            short count,
            float maxSpeed,
            float minSize = 0.05f,
            float maxSize = 0.14f,
            float gravityMod = 0.65f,
            float releaseDelay = 0.55f)
        {
            ParticleSystem ps = _burstPool.Get();
            ps.transform.SetPositionAndRotation(point, normal.sqrMagnitude > 0.001f ? Quaternion.LookRotation(normal) : Quaternion.identity);

            var main = ps.main;
            main.startColor = color;
            main.startSpeed = new ParticleSystem.MinMaxCurve(Mathf.Max(0.4f, maxSpeed * 0.28f), maxSpeed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.gravityModifier = gravityMod;

            var emission = ps.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

            ps.Clear(true);
            ps.Play(true);
            StartCoroutine(ReleaseAfter(ps, releaseDelay));
        }

        private IEnumerator ReleaseAfter(ParticleSystem ps, float unscaledDelay)
        {
            yield return new WaitForSecondsRealtime(unscaledDelay);
            if (ps != null && ps.gameObject.activeSelf)
            {
                _burstPool.Release(ps);
            }
        }
    }
}
