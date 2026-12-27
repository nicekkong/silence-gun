using System.IO;
using UnityEngine;

namespace SilenceGun.Core
{
    public interface IHapticService
    {
        bool Enabled { get; set; }
        void TriggerLight();
        void TriggerHeavy();
    }

    public interface ISaveStorage
    {
        void SaveJson<T>(string key, T data);
        T LoadJson<T>(string key, T defaultValue);
        bool Exists(string key);
    }

    public sealed class EditorHapticService : IHapticService
    {
        public bool Enabled { get; set; } = true;
        public void TriggerLight() { }
        public void TriggerHeavy() { }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    public sealed class AndroidHapticService : IHapticService
    {
        public bool Enabled { get; set; } = true;

        public void TriggerLight()
        {
            if (!Enabled) return;
            VibrateOneShot(25);
        }

        public void TriggerHeavy()
        {
            if (!Enabled) return;
            VibrateOneShot(65);
        }

        private static void VibrateOneShot(long milliseconds)
        {
            try
            {
                using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (vibrator == null) return;

                using var buildVersion = new AndroidJavaClass("android.os.Build$VERSION");
                int sdkInt = buildVersion.GetStatic<int>("SDK_INT");
                if (sdkInt >= 26)
                {
                    using var vibrationEffect = new AndroidJavaClass("android.os.VibrationEffect");
                    using var effect = vibrationEffect.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, -1);
                    vibrator.Call("vibrate", effect);
                }
                else
                {
                    vibrator.Call("vibrate", milliseconds);
                }
            }
            catch
            {
                Handheld.Vibrate();
            }
        }
    }
#endif

#if UNITY_IOS && !UNITY_EDITOR
    public sealed class IOSPlaceholderHapticService : IHapticService
    {
        public bool Enabled { get; set; } = true;
        public void TriggerLight() { /* Phase 6 CoreHaptics adapter */ }
        public void TriggerHeavy()
        {
            if (Enabled) Handheld.Vibrate();
        }
    }
#endif

    public sealed class JsonSaveStorage : ISaveStorage
    {
        private string GetPath(string key) => Path.Combine(Application.persistentDataPath, $"{key}.json");

        public bool Exists(string key) => File.Exists(GetPath(key));

        public void SaveJson<T>(string key, T data)
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(GetPath(key), json);
        }

        public T LoadJson<T>(string key, T defaultValue)
        {
            string path = GetPath(key);
            if (!File.Exists(path)) return defaultValue;
            string json = File.ReadAllText(path);
            return JsonUtility.FromJson<T>(json);
        }
    }

    public static class PlatformServices
    {
        public static IHapticService Haptics { get; private set; }
        public static ISaveStorage Storage { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            Haptics = new AndroidHapticService();
#elif UNITY_IOS && !UNITY_EDITOR
            Haptics = new IOSPlaceholderHapticService();
#else
            Haptics = new EditorHapticService();
#endif
            Storage = new JsonSaveStorage();
        }
    }
}
