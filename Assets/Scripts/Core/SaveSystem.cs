using System;
using System.IO;
using UnityEngine;

namespace CanalKeeper
{
    [Serializable]
    public class GameSaveData
    {
        public const int TotalLevels = 10;

        public double metaCoins = 150.0;
        public int unlockedLevel = 1;
        public int[] levelStars = new int[TotalLevels];
        public double[] bestScores = new double[TotalLevels];
        public int turbineUpgradeLevel = 0;
        public int flowUpgradeLevel = 0;
        public int filterUpgradeLevel = 0;
        public int valveUpgradeLevel = 0;
        public float masterVolume = 0.85f;
        public float sfxVolume = 0.9f;
        public bool sfxMuted = false;
        public string lastSaveUtcTicks = "";
        public double lastSavedIncomeRate = 0.0;
    }

    public static class SaveSystem
    {
        private const string PrefsKey = "CanalKeeper_SaveJson_v4";
        public const string PrefMasterVolume = "CK_MasterVolume";
        public const string PrefSfxVolume = "CK_SfxVolume";
        public const string PrefSfxMuted = "CK_SfxMuted";
        public const string PrefHighestUnlockedLevel = "CK_HighestUnlockedLevel";
        private static GameSaveData cachedData;

        public static GameSaveData Data
        {
            get
            {
                if (cachedData == null) Load();
                return cachedData;
            }
        }

        public static void Load()
        {
            if (PlayerPrefs.HasKey(PrefsKey))
            {
                string json = PlayerPrefs.GetString(PrefsKey);
                cachedData = JsonUtility.FromJson<GameSaveData>(json);
            }

            if (cachedData == null)
            {
                cachedData = new GameSaveData();
                cachedData.lastSaveUtcTicks = DateTime.UtcNow.Ticks.ToString();
                Save();
            }

            if (cachedData.levelStars == null || cachedData.levelStars.Length < GameSaveData.TotalLevels)
            {
                int[] resized = new int[GameSaveData.TotalLevels];
                if (cachedData.levelStars != null)
                    Array.Copy(cachedData.levelStars, resized, cachedData.levelStars.Length);
                cachedData.levelStars = resized;
            }
            if (cachedData.bestScores == null || cachedData.bestScores.Length < GameSaveData.TotalLevels)
            {
                double[] resized = new double[GameSaveData.TotalLevels];
                if (cachedData.bestScores != null)
                    Array.Copy(cachedData.bestScores, resized, cachedData.bestScores.Length);
                cachedData.bestScores = resized;
            }

            // Load dedicated PlayerPrefs keys for Audio settings & Highest Unlocked Level
            if (PlayerPrefs.HasKey(PrefMasterVolume))
                cachedData.masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolume, cachedData.masterVolume));
            if (PlayerPrefs.HasKey(PrefSfxVolume))
                cachedData.sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVolume, cachedData.sfxVolume));
            if (PlayerPrefs.HasKey(PrefSfxMuted))
                cachedData.sfxMuted = PlayerPrefs.GetInt(PrefSfxMuted, 0) == 1;
            if (PlayerPrefs.HasKey(PrefHighestUnlockedLevel))
                cachedData.unlockedLevel = Mathf.Clamp(
                    Mathf.Max(cachedData.unlockedLevel, PlayerPrefs.GetInt(PrefHighestUnlockedLevel, 1)),
                    1, GameSaveData.TotalLevels);
        }

        public static void Save()
        {
            if (cachedData == null) return;
            cachedData.lastSaveUtcTicks = DateTime.UtcNow.Ticks.ToString();
            string json = JsonUtility.ToJson(cachedData, true);
            PlayerPrefs.SetString(PrefsKey, json);
            PlayerPrefs.SetFloat(PrefMasterVolume, Mathf.Clamp01(cachedData.masterVolume));
            PlayerPrefs.SetFloat(PrefSfxVolume, Mathf.Clamp01(cachedData.sfxVolume));
            PlayerPrefs.SetInt(PrefSfxMuted, cachedData.sfxMuted ? 1 : 0);
            PlayerPrefs.SetInt(PrefHighestUnlockedLevel, Mathf.Clamp(cachedData.unlockedLevel, 1, GameSaveData.TotalLevels));
            PlayerPrefs.Save();

            try
            {
                string filePath = Path.Combine(Application.persistentDataPath, "canalkeeper_save.json");
                File.WriteAllText(filePath, json);
            }
            catch { }
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(PrefsKey);
            cachedData = new GameSaveData();
            Save();
        }
    }
}
