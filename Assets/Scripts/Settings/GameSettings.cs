using UnityEngine;

namespace WaterChaos.Settings
{
    /// <summary>
    /// Player options kept between sessions in PlayerPrefs (in WebGL: the browser storage):
    /// mouse sensitivity and the overall volume. Changes apply at once; <see cref="Save"/> writes them to disk.
    /// </summary>
    public static class GameSettings
    {
        /// <summary>Mouse sensitivity range and default, in degrees per mouse count (°/count).</summary>
        public const float MinSensitivity = 0.02f;
        public const float MaxSensitivity = 0.3f;
        public const float DefaultSensitivity = 0.08f;

        /// <summary>Default overall volume (0..1).</summary>
        public const float DefaultVolume = 0.8f;

        private const string SensitivityKey = "WaterChaos.MouseSensitivity";
        private const string VolumeKey = "WaterChaos.Volume";

        private static float s_sensitivity = DefaultSensitivity;
        private static float s_volume = DefaultVolume;

        /// <summary>How far the view turns per mouse count, in degrees (°/count).</summary>
        public static float MouseSensitivity
        {
            get => s_sensitivity;
            set => s_sensitivity = Mathf.Clamp(value, MinSensitivity, MaxSensitivity);
        }

        /// <summary>Overall volume of every sound and the music (0..1).</summary>
        public static float Volume
        {
            get => s_volume;
            set
            {
                s_volume = Mathf.Clamp01(value);
                AudioListener.volume = s_volume;
            }
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(SensitivityKey, s_sensitivity);
            PlayerPrefs.SetFloat(VolumeKey, s_volume);
            PlayerPrefs.Save();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            MouseSensitivity = PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity);
            Volume = PlayerPrefs.GetFloat(VolumeKey, DefaultVolume);
        }
    }
}
