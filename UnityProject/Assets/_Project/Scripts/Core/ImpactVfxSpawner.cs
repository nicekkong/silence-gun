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

            Material resMat = Resources.Load<Material>("Mat_ImpactParticle");
            if (resMat != null)
            {
                _particleMaterial = new Material(resMat) { color = Color.white };
            }
            else
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
                _particleMaterial = new Material(shader) { color = Color.white };
            }

            _burstPool = new ObjectPool<ParticleSystem>(
                createFunc: CreateBurst,
                actionOnGet: ps => ps.gameObject.SetActive(true),
                actionOnRelease: ps => ps.gameObject.SetActive(false),
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: 24
            );
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_particleMaterial != null) Destroy(_particleMaterial);
        }

        private ParticleSystem CreateBurst()
        {
            var go = new GameObject("PooledImpactBurst");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.35f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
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
            renderer.sharedMaterial = _particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;

            go.SetActive(false);
            return ps;
        }

        public void SpawnSpark(Vector3 point, Vector3 normal)
        {
            SpawnInternal(point, normal, new Color(1f, 0.78f, 0.28f), 20, 7.5f);
        }

        public void SpawnDust(Vector3 point, Vector3 normal)
        {
            SpawnInternal(point, normal, new Color(0.76f, 0.72f, 0.64f), 14, 4.2f);
        }

        public void SpawnImpactRed(Vector3 point, Vector3 normal)
        {
            SpawnInternal(point, normal, new Color(0.85f, 0.16f, 0.14f), 14, 3.8f);
        }

        public void SpawnMuzzleSmoke(Vector3 point, Vector3 forward)
        {
            SpawnInternal(point, forward, new Color(0.86f, 0.86f, 0.84f, 0.55f), 10, 2.2f);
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
                mr.sharedMaterial = _particleMaterial;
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

        private void SpawnInternal(Vector3 point, Vector3 normal, Color color, short count, float maxSpeed)
        {
            ParticleSystem ps = _burstPool.Get();
            ps.transform.SetPositionAndRotation(point, normal.sqrMagnitude > 0.001f ? Quaternion.LookRotation(normal) : Quaternion.identity);

            var main = ps.main;
            main.startColor = color;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, maxSpeed);

            var emission = ps.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

            ps.Clear(true);
            ps.Play(true);
            StartCoroutine(ReleaseAfter(ps, 0.55f));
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
