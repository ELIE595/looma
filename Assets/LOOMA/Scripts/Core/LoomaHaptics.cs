using UnityEngine;

namespace Looma
{
    /// <summary>
    /// Vibrations légères (amélioration n° 72) : toucher l'eau, vague, découverte, niveau réussi.
    /// Android : vibreur du système, impulsion courte et douce (API 26+, sinon durée seule).
    /// iPhone : retour haptique natif (Plugins/iOS/LoomaHaptics.mm, UIImpactFeedbackGenerator).
    /// Navigateur : navigator.vibrate (Android Chrome ; ignoré par Safari, sans erreur).
    /// Réglage « Vibrations » dans les Réglages (activé par défaut). Une seule vibration toutes les 70 ms au plus.
    /// </summary>
    public static class LoomaHaptics
    {
        public enum Strength { Light, Medium, Success }

        public const string Key = "looma_haptics";
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        static float _last = -1f;

        public static void Light() => Play(Strength.Light);
        public static void Medium() => Play(Strength.Medium);
        public static void Success() => Play(Strength.Success);

        public static void Play(Strength s)
        {
            if (!Enabled || Application.isEditor) return;
            float now = Time.unscaledTime;
            if (now - _last < 0.07f && s != Strength.Success) return;
            _last = now;
            int ms = s == Strength.Light ? 12 : s == Strength.Medium ? 25 : 40;
            int amp = s == Strength.Light ? 60 : s == Strength.Medium ? 130 : 200;
#if UNITY_ANDROID && !UNITY_EDITOR
            Android(ms, amp);
#elif UNITY_IOS && !UNITY_EDITOR
            LoomaHapticImpact((int)s);
#elif UNITY_WEBGL && !UNITY_EDITOR
            LoomaWebVibrate(s == Strength.Success ? 30 : ms);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject _vibrator;
        static int _sdk = -1;

        static void Android(int ms, int amp)
        {
            try
            {
                if (_vibrator == null)
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    using (var ver = new AndroidJavaClass("android.os.Build$VERSION")) _sdk = ver.GetStatic<int>("SDK_INT");
                }
                if (_vibrator == null) return;
                if (_sdk >= 26)
                {
                    using (var effect = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var e = effect.CallStatic<AndroidJavaObject>("createOneShot", (long)ms, amp))
                        _vibrator.Call("vibrate", e);
                }
                else _vibrator.Call("vibrate", (long)ms);
            }
            catch (System.Exception) { Enabled = false; } // appareil sans vibreur : on n'insiste pas
        }
#endif

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void LoomaHapticImpact(int strength);
#endif
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern void LoomaWebVibrate(int ms);
#endif

#if UNITY_ANDROID // Handheld n'existe pas dans la version navigateur
        /// <summary>Jamais appelée : sa présence fait ajouter la permission VIBRATE au manifeste Android par Unity.</summary>
        [UnityEngine.Scripting.Preserve]
        static void KeepVibratePermission() { Handheld.Vibrate(); }
#endif
    }
}
