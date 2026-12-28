using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SilenceGun.Core
{
    public class TacticalAudioManager : MonoBehaviour
    {
        private static TacticalAudioManager _instance;

        [Header("Optional External Free WAV Overrides")]
        [SerializeField] private AudioClip overrideShotQuiet;
        [SerializeField] private AudioClip overrideShotHeavy;
        [SerializeField] private AudioClip overrideBoltCycle;
        [SerializeField] private AudioClip overrideExplosion;

        private AudioSource _primarySource;
        private AudioSource _reverbSource;
        private AudioSource _uiSource;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private const int SampleRate = 44100;

        public static TacticalAudioManager Instance => _instance;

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

            _primarySource = gameObject.AddComponent<AudioSource>();
            _primarySource.playOnAwake = false;
            _primarySource.spatialBlend = 0f;
            _primarySource.volume = 0.95f;

            _reverbSource = gameObject.AddComponent<AudioSource>();
            _reverbSource.playOnAwake = false;
            _reverbSource.spatialBlend = 0f;
            _reverbSource.volume = 0.72f;

            _uiSource = gameObject.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
            _uiSource.spatialBlend = 0f;
            _uiSource.volume = 0.62f;

            BuildEssentialClips();
        }

        private void Start()
        {
            StartCoroutine(BuildRemainingClipsGradually());
        }

        private void OnEnable()
        {
            GameEvents.OnPlaySfxRequested += HandlePlaySfx;
            GameEvents.OnHitMarkerTriggered += HandleHitMarker;
            GameEvents.OnSabotageTriggered += HandleSabotage;
        }

        private void OnDisable()
        {
            GameEvents.OnPlaySfxRequested -= HandlePlaySfx;
            GameEvents.OnHitMarkerTriggered -= HandleHitMarker;
            GameEvents.OnSabotageTriggered -= HandleSabotage;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            foreach (var kv in _clips)
            {
                if (kv.Value != null) Destroy(kv.Value);
            }
            _clips.Clear();
        }

        private void HandlePlaySfx(string sfxId, bool highPower)
        {
            Play(sfxId, highPower ? 0.95f : 0.72f);
        }

        private void HandleHitMarker(HitZone zone, bool killed, bool helmetDeflected)
        {
            if (helmetDeflected) Play("helmet_ping", 0.95f);
            else if (killed && zone == HitZone.Head) Play("hit_confirm", 0.92f);
            else Play("hit_confirm", 0.68f);
        }

        private void HandleSabotage(string gimmickName, bool isAlarmDisable)
        {
            if (isAlarmDisable) Play("spark_zap", 0.90f);
            else if (gimmickName.Contains("화물")) Play("cargo_crash", 0.95f);
            else Play("explosion", 0.98f);
        }

        public void Play(string id, float volume = 0.85f)
        {
            AudioClip clip = GetOverrideOrProcedural(id);
            if (clip == null) return;
            AudioSource src = (id == "typewriter" || id == "stamp_slam" || id == "hit_confirm" || id == "footstep"
                               || id == "footstep_grass" || id == "footstep_concrete" || id == "footstep_wood" || id == "footstep_metal"
                               || id == "bush_rustle" || id == "ladder_step" || id == "vault_whoosh"
                               || id == "alert_sting" || id == "dry_fire" || id == "tag_ping"
                               || id == "bandage_heal" || id == "ammo_pickup" || id == "hit_flesh")
                ? _uiSource
                : (id == "shot_quiet" || id == "shot_heavy" || id == "explosion" || id == "explosion_big")
                    ? _primarySource
                    : _reverbSource;
            if (id.StartsWith("footstep") || id == "ladder_step") volume *= 0.34f;
            if (src != null) src.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private AudioClip GetOverrideOrProcedural(string id)
        {
            if (id == "shot_quiet" && overrideShotQuiet != null) return overrideShotQuiet;
            if (id == "shot_heavy" && overrideShotHeavy != null) return overrideShotHeavy;
            if (id == "bolt_cycle" && overrideBoltCycle != null) return overrideBoltCycle;
            if (id == "explosion" && overrideExplosion != null) return overrideExplosion;
            return EnsureClip(id);
        }

        private static readonly string[] DeferredClipIds =
        {
            "shot_quiet",
            "shot_heavy",
            "bolt_cycle",
            "helmet_ping",
            "explosion",
            "spark_zap",
            "cargo_crash",
            "alert_sting",
            "enemy_shot",
            "dry_fire",
            "reload_mag",
            "stone_clink",
            "tag_ping",
            "bomber_mask",
            "bandage_heal",
            "ammo_pickup",
            "hit_flesh",
            "enemy_pain",
            "enemy_death",
            "rifle_drop",
            "explosion_big",
            "ricochet",
            "tire_pop",
            "bush_rustle",
            "footstep_grass",
            "footstep_concrete",
            "footstep_wood",
            "footstep_metal",
            "vault_whoosh",
            "ladder_step",
            "generator_overload",
            "vehicle_stall"
        };

        private void BuildEssentialClips()
        {
            EnsureClip("typewriter");
            EnsureClip("stamp_slam");
            EnsureClip("footstep");
            EnsureClip("hit_confirm");
        }

        private IEnumerator BuildRemainingClipsGradually()
        {
            for (int i = 0; i < DeferredClipIds.Length; i++)
            {
                EnsureClip(DeferredClipIds[i]);
                if (i % 2 == 1) yield return null;
            }
        }

        private AudioClip EnsureClip(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (_clips.TryGetValue(id, out AudioClip existing) && existing != null) return existing;

            AudioClip created = null;
            switch (id)
            {
                case "shot_quiet": created = CreateRealisticRifleShot("shot_quiet", dur: 0.72f, punch: 0.72f, baseFreq: 112f, crackLevel: 0.22f, tailGain: 0.30f, seed: 1943); break;
                case "shot_heavy": created = CreateRealisticRifleShot("shot_heavy", dur: 1.32f, punch: 0.98f, baseFreq: 78f, crackLevel: 0.68f, tailGain: 0.56f, seed: 1944); break;
                case "bolt_cycle": created = CreateBoltCycle(); break;
                case "helmet_ping": created = CreateHelmetPing(); break;
                case "hit_confirm": created = CreateHitConfirm(); break;
                case "explosion": created = CreateExplosion(); break;
                case "spark_zap": created = CreateSparkZap(); break;
                case "cargo_crash": created = CreateCargoCrash(); break;
                case "stamp_slam": created = CreateStampSlam(); break;
                case "typewriter": created = CreateTypewriter(); break;
                case "footstep": created = CreateFootstep(); break;
                case "alert_sting": created = CreateAlertSting(); break;
                case "enemy_shot": created = CreateRealisticRifleShot("enemy_shot", dur: 0.78f, punch: 0.78f, baseFreq: 98f, crackLevel: 0.62f, tailGain: 0.36f, seed: 1945); break;
                case "dry_fire": created = CreateDryFire(); break;
                case "reload_mag": created = CreateReloadMag(); break;
                case "stone_clink": created = CreateStoneClink(); break;
                case "tag_ping": created = CreateTagPing(); break;
                case "bomber_mask": created = CreateBomberMask(); break;
                case "bandage_heal": created = CreateBandageHeal(); break;
                case "ammo_pickup": created = CreateAmmoPickup(); break;
                case "hit_flesh": created = CreateHitFlesh(); break;
                case "enemy_pain": created = CreateEnemyPain(); break;
                case "enemy_death": created = CreateEnemyDeath(); break;
                case "rifle_drop": created = CreateRifleDrop(); break;
                case "explosion_big": created = CreateExplosionBig(); break;
                case "ricochet": created = CreateRicochet(); break;
                case "tire_pop": created = CreateTirePop(); break;
                case "bush_rustle": created = CreateBushRustle(); break;
                case "footstep_grass": created = CreateSurfaceFootstep("footstep_grass", 260f, 0.25f, 811); break;
                case "footstep_concrete": created = CreateSurfaceFootstep("footstep_concrete", 190f, 0.08f, 812); break;
                case "footstep_wood": created = CreateSurfaceFootstep("footstep_wood", 145f, 0.14f, 813); break;
                case "footstep_metal": created = CreateSurfaceFootstep("footstep_metal", 460f, 0.10f, 814); break;
                case "vault_whoosh": created = CreateVaultWhoosh(); break;
                case "ladder_step": created = CreateSurfaceFootstep("ladder_step", 165f, 0.18f, 815); break;
                case "generator_overload": created = CreateGeneratorOverload(); break;
                case "vehicle_stall": created = CreateVehicleStall(); break;
            }
            if (created != null) _clips[id] = created;
            return created;
        }

        private static AudioClip CreateRealisticRifleShot(
            string name, float dur, float punch, float baseFreq, float crackLevel, float tailGain, int seed)
        {
            int n = Mathf.CeilToInt(dur * SampleRate);
            var raw = new float[n];
            var rng = new System.Random(seed);

            float lpLow = 0f;
            float lpMid = 0f;
            float lpAir = 0f;
            float lastNoise = 0f;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hp = white - lastNoise;
                lastNoise = white;

                // One-pole low-pass filters for realistic acoustic body
                lpLow = lpLow + (white - lpLow) * 0.045f;
                lpMid = lpMid + (white - lpMid) * 0.16f;
                lpAir = lpAir + (white - lpAir) * 0.42f;

                // Layer 1: Mechanical Striker & Suppressor Baffle Transient (0 - 18ms)
                float striker = 0f;
                if (t < 0.025f)
                {
                    float stEnv = Mathf.Exp(-t * 210f);
                    striker = (Mathf.Sin(2f * Mathf.PI * 1950f * t) * 0.35f + hp * 0.65f) * stEnv * 0.72f;
                }

                // Layer 2: Chest Sub-Bass Gas Expansion Punch (0 - 110ms)
                float freqSweep = baseFreq + 280f * Mathf.Exp(-t * 42f);
                float subPunch = Mathf.Sin(2f * Mathf.PI * freqSweep * t) * Mathf.Exp(-t * 22f) * punch * 0.85f;
                float midBody = lpLow * Mathf.Exp(-t * 14f) * punch * 1.45f;

                // Layer 3: Supersonic Air Whip / Baffle Gas Whoosh (8 - 180ms)
                float crackEnv = Mathf.Exp(-Mathf.Max(0f, t - 0.004f) * 32f);
                float crack = (lpAir * 0.65f + hp * 0.35f) * crackEnv * crackLevel;
                float gasHiss = (lpMid - lpLow) * Mathf.Exp(-t * 10.5f) * (0.45f + 0.35f * (1f - crackLevel));

                float sample = striker + subPunch + midBody + crack + gasHiss;
                // Gentle analog soft saturation for punch without harsh digital clipping
                sample = (float)System.Math.Tanh(sample * 1.35f) * 0.86f;
                raw[i] = sample;
            }

            // Layer 4: Multi-Tap Outdoor Normandy Valley Echo & Rolling Low-Pass Tail
            int[] tapMs = { 48, 112, 198, 315, 460 };
            float[] tapGains = { 0.36f, 0.28f, 0.21f, 0.14f, 0.09f };
            var outData = new float[n];
            float tailLp = 0f;

            for (int i = 0; i < n; i++)
            {
                float s = raw[i];
                float echo = 0f;
                for (int k = 0; k < tapMs.Length; k++)
                {
                    int offset = (tapMs[k] * SampleRate) / 1000;
                    int src = i - offset;
                    if (src >= 0) echo += raw[src] * tapGains[k];
                }
                float t = i / (float)SampleRate;
                float diffuse = ((float)(rng.NextDouble() * 2.0 - 1.0)) * Mathf.Exp(-t * 3.6f) * 0.26f;
                tailLp = tailLp + ((echo + diffuse) - tailLp) * 0.08f;
                outData[i] = Mathf.Clamp(s + tailLp * tailGain, -0.95f, 0.95f);
            }

            return MakeClip(name, outData);
        }

        private static AudioClip CreateBoltCycle()
        {
            const float dur = 0.72f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(42);

            // 4-stage steel bolt: unlock snap -> pull slide -> brass casing clink -> lock slam
            float[] times = { 0.04f, 0.19f, 0.36f, 0.52f };
            float[] freqs = { 1720f, 940f, 3850f, 1360f };
            float[] decays = { 95f, 22f, 38f, 70f };
            float[] amps = { 0.72f, 0.48f, 0.32f, 0.85f };

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float s = 0f;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                for (int c = 0; c < times.Length; c++)
                {
                    float dt = t - times[c];
                    if (dt >= 0f && dt < 0.16f)
                    {
                        float env = Mathf.Exp(-dt * decays[c]);
                        float tone = Mathf.Sin(2f * Mathf.PI * freqs[c] * dt) * 0.52f +
                                     Mathf.Sin(2f * Mathf.PI * freqs[c] * 1.48f * dt) * 0.22f;
                        s += (tone + white * 0.40f) * env * amps[c];
                    }
                }
                data[i] = Mathf.Clamp((float)System.Math.Tanh(s * 1.15f) * 0.80f, -0.95f, 0.95f);
            }
            return MakeClip("bolt_cycle", data);
        }

        private static AudioClip CreateHelmetPing()
        {
            const float dur = 0.88f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(88);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float impact = white * Mathf.Exp(-t * 180f) * 0.65f;
                float pitchDrop = 1f - 0.03f * Mathf.Clamp01(t * 2f);
                float ring =
                    Mathf.Sin(2f * Mathf.PI * 2420f * pitchDrop * t) * Mathf.Exp(-t * 6.5f) * 0.50f +
                    Mathf.Sin(2f * Mathf.PI * 3890f * pitchDrop * t) * Mathf.Exp(-t * 10.5f) * 0.28f +
                    Mathf.Sin(2f * Mathf.PI * 1190f * t) * Mathf.Exp(-t * 16f) * 0.24f;
                data[i] = Mathf.Clamp(impact + ring, -0.95f, 0.95f);
            }
            return MakeClip("helmet_ping", data);
        }

        private static AudioClip CreateHitConfirm()
        {
            const float dur = 0.16f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float s = Mathf.Sin(2f * Mathf.PI * 920f * t) * Mathf.Exp(-t * 64f) * 0.48f +
                          Mathf.Sin(2f * Mathf.PI * 195f * t) * Mathf.Exp(-t * 36f) * 0.52f;
                data[i] = Mathf.Clamp(s, -0.95f, 0.95f);
            }
            return MakeClip("hit_confirm", data);
        }

        private static AudioClip CreateExplosion()
        {
            const float dur = 1.65f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(1945);
            float lp = 0f;
            float lpSub = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + (noise - lp) * 0.06f;
                lpSub = lpSub + (noise - lpSub) * 0.015f;
                float sub = Mathf.Sin(2f * Mathf.PI * (46f + 110f * Mathf.Exp(-t * 9f)) * t) * Mathf.Exp(-t * 2.8f);
                float crack = noise * Mathf.Exp(-t * 28f) * 0.65f;
                float roar = (lp * 1.4f + lpSub * 1.8f) * Mathf.Exp(-t * 2.2f);
                data[i] = Mathf.Clamp((float)System.Math.Tanh((sub * 0.72f + crack + roar * 0.78f) * 1.25f) * 0.92f, -0.95f, 0.95f);
            }
            return MakeClip("explosion", data);
        }

        private static AudioClip CreateSparkZap()
        {
            const float dur = 0.42f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(77);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float buzz = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 165f * t)) * 0.35f;
                float crack = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.60f;
                data[i] = Mathf.Clamp((buzz + crack) * Mathf.Exp(-t * 8.5f), -0.95f, 0.95f);
            }
            return MakeClip("spark_zap", data);
        }

        private static AudioClip CreateCargoCrash()
        {
            const float dur = 0.95f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(99);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                lp = lp + ((float)(rng.NextDouble() * 2.0 - 1.0) - lp) * 0.11f;
                float thud = Mathf.Sin(2f * Mathf.PI * (62f * Mathf.Exp(-t * 5.5f) + 34f) * t) * Mathf.Exp(-t * 5.2f);
                data[i] = Mathf.Clamp(thud * 0.85f + lp * Mathf.Exp(-t * 5.8f) * 0.9f, -0.95f, 0.95f);
            }
            return MakeClip("cargo_crash", data);
        }

        private static AudioClip CreateStampSlam()
        {
            const float dur = 0.25f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(303);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float thud = Mathf.Sin(2f * Mathf.PI * (115f * Mathf.Exp(-t * 24f) + 48f) * t) * Mathf.Exp(-t * 18f);
                float slap = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 48f) * 0.45f;
                data[i] = Mathf.Clamp(thud * 0.90f + slap, -0.95f, 0.95f);
            }
            return MakeClip("stamp_slam", data);
        }

        private static AudioClip CreateTypewriter()
        {
            const float dur = 0.042f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(101);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float click = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 155f);
                data[i] = Mathf.Clamp(click * 0.40f, -0.95f, 0.95f);
            }
            return MakeClip("typewriter", data);
        }

        private static AudioClip CreateFootstep()
        {
            const float dur = 0.12f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(512);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float nSample = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = lp + (nSample - lp) * 0.18f;
                float heel = Mathf.Sin(2f * Mathf.PI * 82f * t) * Mathf.Exp(-t * 48f) * 0.45f;
                float grit = lp * Mathf.Exp(-t * 26f) * 0.85f;
                data[i] = Mathf.Clamp((heel + grit) * 0.65f, -0.95f, 0.95f);
            }
            return MakeClip("footstep", data);
        }

        private static AudioClip CreateAlertSting()
        {
            const float dur = 0.42f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float tone1 = Mathf.Sin(2f * Mathf.PI * 587.3f * t) * Mathf.Exp(-t * 9f) * 0.42f;
                float tone2 = t >= 0.09f ? Mathf.Sin(2f * Mathf.PI * 880f * (t - 0.09f)) * Mathf.Exp(-(t - 0.09f) * 7.5f) * 0.50f : 0f;
                float brass = t >= 0.09f ? Mathf.Sin(2f * Mathf.PI * 1174.6f * (t - 0.09f)) * Mathf.Exp(-(t - 0.09f) * 10f) * 0.22f : 0f;
                data[i] = Mathf.Clamp((tone1 + tone2 + brass) * 0.85f, -0.95f, 0.95f);
            }
            return MakeClip("alert_sting", data);
        }

        private static AudioClip CreateDryFire()
        {
            const float dur = 0.08f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(601);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float click = Mathf.Sin(2f * Mathf.PI * 1950f * t) * Mathf.Exp(-t * 95f) * 0.55f;
                float snap = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 140f) * 0.45f;
                data[i] = Mathf.Clamp(click + snap, -0.95f, 0.95f);
            }
            return MakeClip("dry_fire", data);
        }

        private static AudioClip CreateReloadMag()
        {
            const float dur = 1.25f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(602);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float sample = 0f;
                // Stage 1: Mag release click (0.05s)
                if (t >= 0.05f && t < 0.28f)
                {
                    float dt = t - 0.05f;
                    sample += (Mathf.Sin(2f * Mathf.PI * 420f * dt) * 0.35f + noise * 0.25f) * Mathf.Exp(-dt * 28f);
                }
                // Stage 2: Mag slide & snap in (0.52s)
                if (t >= 0.52f && t < 0.80f)
                {
                    float dt = t - 0.52f;
                    sample += (Mathf.Sin(2f * Mathf.PI * 260f * dt) * 0.55f + noise * 0.35f) * Mathf.Exp(-dt * 22f);
                }
                // Stage 3: Bolt rack (0.92s)
                if (t >= 0.92f)
                {
                    float dt = t - 0.92f;
                    sample += (Mathf.Sin(2f * Mathf.PI * 1120f * dt) * 0.38f + noise * 0.42f) * Mathf.Exp(-dt * 19f);
                }
                data[i] = Mathf.Clamp(sample * 0.85f, -0.95f, 0.95f);
            }
            return MakeClip("reload_mag", data);
        }

        private static AudioClip CreateStoneClink()
        {
            const float dur = 0.32f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(603);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float hit1 = (Mathf.Sin(2f * Mathf.PI * 1480f * t) * 0.45f + noise * 0.35f) * Mathf.Exp(-t * 45f);
                float hit2 = t >= 0.11f ? (Mathf.Sin(2f * Mathf.PI * 1720f * (t - 0.11f)) * 0.28f + noise * 0.2f) * Mathf.Exp(-(t - 0.11f) * 58f) : 0f;
                data[i] = Mathf.Clamp((hit1 + hit2) * 0.8f, -0.95f, 0.95f);
            }
            return MakeClip("stone_clink", data);
        }

        private static AudioClip CreateTagPing()
        {
            const float dur = 0.22f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Exp(-t * 16f);
                float f = t < 0.06f ? 1320f : 1760f;
                data[i] = Mathf.Clamp(Mathf.Sin(2f * Mathf.PI * f * t) * env * 0.42f, -0.95f, 0.95f);
            }
            return MakeClip("tag_ping", data);
        }

        private static AudioClip CreateBomberMask()
        {
            const float dur = 4.8f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(604);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;
                float env = Mathf.Sin(Mathf.PI * u);
                env = env * env;
                // Twin-prop drone Doppler sweep
                float f1 = Mathf.Lerp(92f, 64f, u);
                float f2 = f1 * 1.49f;
                float mod = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 14f * t);
                float engine = (Mathf.Sin(2f * Mathf.PI * f1 * t) * 0.42f + Mathf.Sin(2f * Mathf.PI * f2 * t) * 0.20f) * mod;
                lp = lp + ((float)(rng.NextDouble() * 2.0 - 1.0) - lp) * 0.06f;
                data[i] = Mathf.Clamp((engine + lp * 0.65f) * env * 0.62f, -0.95f, 0.95f);
            }
            return MakeClip("bomber_mask", data);
        }

        private static AudioClip CreateBandageHeal()
        {
            const float dur = 0.65f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(605);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                lp = lp + ((float)(rng.NextDouble() * 2.0 - 1.0) - lp) * 0.14f;
                float cloth = lp * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 0.42f)) * 0.30f;
                float chime = t >= 0.22f ? Mathf.Sin(2f * Mathf.PI * 660f * (t - 0.22f)) * Mathf.Exp(-(t - 0.22f) * 8f) * 0.25f : 0f;
                data[i] = Mathf.Clamp(cloth + chime, -0.95f, 0.95f);
            }
            return MakeClip("bandage_heal", data);
        }

        private static AudioClip CreateAmmoPickup()
        {
            const float dur = 0.36f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(606);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float latch = (Mathf.Sin(2f * Mathf.PI * 520f * t) + (float)(rng.NextDouble() * 2.0 - 1.0) * 0.4f) * Mathf.Exp(-t * 32f) * 0.4f;
                float brass = t >= 0.12f ? Mathf.Sin(2f * Mathf.PI * 2400f * (t - 0.12f)) * Mathf.Exp(-(t - 0.12f) * 28f) * 0.35f : 0f;
                data[i] = Mathf.Clamp(latch + brass, -0.95f, 0.95f);
            }
            return MakeClip("ammo_pickup", data);
        }

        private static AudioClip CreateHitFlesh()
        {
            const float dur = 0.16f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(701);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float thump = Mathf.Sin(2f * Mathf.PI * (145f * Mathf.Exp(-t * 26f) + 52f) * t) * Mathf.Exp(-t * 28f);
                lp = lp + ((float)(rng.NextDouble() * 2.0 - 1.0) - lp) * 0.24f;
                float crack = lp * Mathf.Exp(-t * 46f) * 0.52f;
                data[i] = Mathf.Clamp((thump * 0.85f + crack) * 0.90f, -0.95f, 0.95f);
            }
            return MakeClip("hit_flesh", data);
        }

        private static AudioClip CreateEnemyPain()
        {
            const float dur = 0.34f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(702);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur)) * Mathf.Exp(-t * 3.8f);
                float pitch = Mathf.Lerp(175f, 118f, t / dur);
                // Low-baritone voiced grunt + slight breath grit
                float voice = Mathf.Sin(2f * Mathf.PI * pitch * t) * 0.50f
                            + Mathf.Sin(2f * Mathf.PI * pitch * 2.1f * t) * 0.22f
                            + Mathf.Sin(2f * Mathf.PI * 520f * t) * 0.14f;
                lp = lp + ((float)(rng.NextDouble() * 2.0 - 1.0) - lp) * 0.16f;
                data[i] = Mathf.Clamp((voice + lp * 0.35f) * env * 0.72f, -0.95f, 0.95f);
            }
            return MakeClip("enemy_pain", data);
        }

        private static AudioClip CreateEnemyDeath()
        {
            const float dur = 0.68f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(703);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;
                float env = Mathf.Clamp01(t / 0.04f) * Mathf.Exp(-t * 3.1f);
                float pitch = Mathf.Lerp(162f, 76f, u);
                float voice = Mathf.Sin(2f * Mathf.PI * pitch * t) * 0.45f
                            + Mathf.Sin(2f * Mathf.PI * pitch * 1.98f * t) * 0.20f;
                lp = lp + ((float)(rng.NextDouble() * 2.0 - 1.0) - lp) * 0.12f;
                float exhale = lp * Mathf.Clamp01(u * 1.6f) * 0.48f;
                data[i] = Mathf.Clamp((voice + exhale) * env * 0.74f, -0.95f, 0.95f);
            }
            return MakeClip("enemy_death", data);
        }

        private static AudioClip CreateRifleDrop()
        {
            const float dur = 0.42f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(704);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float s = 0f;
                // First wooden stock thud + metallic bolt clink
                s += (Mathf.Sin(2f * Mathf.PI * 190f * t) * 0.42f + Mathf.Sin(2f * Mathf.PI * 1650f * t) * 0.22f + noise * 0.28f) * Mathf.Exp(-t * 28f);
                // Second bounce
                if (t >= 0.16f)
                {
                    float dt = t - 0.16f;
                    s += (Mathf.Sin(2f * Mathf.PI * 240f * dt) * 0.30f + Mathf.Sin(2f * Mathf.PI * 2050f * dt) * 0.20f + noise * 0.18f) * Mathf.Exp(-dt * 36f);
                }
                data[i] = Mathf.Clamp(s * 0.75f, -0.95f, 0.95f);
            }
            return MakeClip("rifle_drop", data);
        }

        private static AudioClip CreateExplosionBig()
        {
            const float dur = 1.9f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(901);
            float lpLow = 0f;
            float lpMid = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lpLow += (white - lpLow) * 0.025f;
                lpMid += (white - lpMid) * 0.14f;

                float shock = Mathf.Sin(2f * Mathf.PI * (76f * Mathf.Exp(-t * 14f) + 28f) * t) * Mathf.Exp(-t * 4.8f) * 1.15f;
                float crack = white * Mathf.Exp(-t * 24f) * 0.65f;
                float rumble = lpLow * Mathf.Exp(-t * 1.85f) * 1.65f;
                float fire = (lpMid - lpLow) * Mathf.Exp(-t * 2.4f) * (0.55f + 0.35f * Mathf.Sin(t * 27f));
                data[i] = Mathf.Clamp((shock + crack + rumble + fire) * 0.78f, -0.96f, 0.96f);
            }
            return MakeClip("explosion_big", data);
        }

        private static AudioClip CreateRicochet()
        {
            const float dur = 0.42f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float u = t / dur;
                float freq = Mathf.Lerp(2850f, 920f, Mathf.Pow(u, 0.65f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float ping = Mathf.Sin(2f * Mathf.PI * 3400f * t) * Mathf.Exp(-t * 36f) * 0.5f;
                float whine = Mathf.Sin(phase) * Mathf.Exp(-t * 6.5f) * 0.65f;
                data[i] = Mathf.Clamp(ping + whine, -0.95f, 0.95f);
            }
            return MakeClip("ricochet", data);
        }

        private static AudioClip CreateTirePop()
        {
            const float dur = 0.38f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(902);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.28f;
                float pop = Mathf.Sin(2f * Mathf.PI * 115f * t) * Mathf.Exp(-t * 42f) * 0.95f;
                float hiss = (white - lp) * Mathf.Exp(-t * 8.5f) * 0.55f;
                data[i] = Mathf.Clamp(pop + hiss, -0.95f, 0.95f);
            }
            return MakeClip("tire_pop", data);
        }

        private static AudioClip CreateBushRustle()
        {
            const float dur = 0.34f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(903);
            float lp = 0f;
            float lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.34f;
                lp2 += (lp - lp2) * 0.14f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur));
                float mod = 0.6f + 0.4f * Mathf.Sin(t * 46f);
                data[i] = Mathf.Clamp((lp - lp2) * env * mod * 0.72f, -0.95f, 0.95f);
            }
            return MakeClip("bush_rustle", data);
        }

        private static AudioClip CreateSurfaceFootstep(string name, float toneHz, float noiseBlend, int seed)
        {
            const float dur = 0.15f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(seed);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * noiseBlend;
                float thud = Mathf.Sin(2f * Mathf.PI * toneHz * t) * Mathf.Exp(-t * 36f) * 0.55f;
                float grit = lp * Mathf.Exp(-t * 28f) * 0.65f;
                data[i] = Mathf.Clamp((thud + grit) * 0.85f, -0.95f, 0.95f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateVaultWhoosh()
        {
            const float dur = 0.28f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(904);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.20f;
                float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / dur));
                float thump = t > 0.16f ? Mathf.Sin(2f * Mathf.PI * 110f * (t - 0.16f)) * Mathf.Exp(-(t - 0.16f) * 32f) * 0.55f : 0f;
                data[i] = Mathf.Clamp(lp * env * 0.58f + thump, -0.95f, 0.95f);
            }
            return MakeClip("vault_whoosh", data);
        }

        private static AudioClip CreateGeneratorOverload()
        {
            const float dur = 1.6f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(905);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float freq = Mathf.Lerp(110f, 620f, Mathf.Clamp01(t / 0.85f));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float zap = (float)(rng.NextDouble() * 2.0 - 1.0) * (Mathf.Sin(t * 58f) > 0.6f ? 0.55f : 0.18f);
                float env = Mathf.Clamp01(t / 0.08f) * Mathf.Exp(-Mathf.Max(0f, t - 0.9f) * 3.0f);
                data[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.45f + zap * 0.55f) * env * 0.78f, -0.95f, 0.95f);
            }
            return MakeClip("generator_overload", data);
        }

        private static AudioClip CreateVehicleStall()
        {
            const float dur = 0.85f;
            int n = Mathf.CeilToInt(dur * SampleRate);
            var data = new float[n];
            var rng = new System.Random(906);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (white - lp) * 0.22f;
                float chug = Mathf.Sin(2f * Mathf.PI * (65f - 28f * t) * t) * Mathf.Clamp01(Mathf.Sin(t * 28f)) * Mathf.Exp(-t * 2.6f) * 0.65f;
                float steam = (white - lp) * Mathf.Clamp01((t - 0.25f) * 4f) * Mathf.Exp(-(t - 0.25f) * 2.5f) * 0.35f;
                data[i] = Mathf.Clamp(chug + steam, -0.95f, 0.95f);
            }
            return MakeClip("vehicle_stall", data);
        }

        private static AudioClip MakeClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
