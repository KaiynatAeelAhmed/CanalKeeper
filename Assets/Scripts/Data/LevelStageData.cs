using UnityEngine;

namespace CanalKeeper
{
    [CreateAssetMenu(fileName = "NewLevelStage", menuName = "CanalKeeper/Level Stage Data")]
    public class LevelStageData : ScriptableObject
    {
        public int levelNumber = 1;
        public string stageTitle = "Stage 1: Village Brook";
        public double startingMoney = 60.0;
        public double targetMoney = 500.0;
        public float qualityDrainRate = 5.0f;
        public float qualityRecoverRate = 4.0f;
        public float minWinQuality = 50.0f;
        public int completionBonusCoins = 120;
        public float flowSpeed = 1.0f;
        public float debrisSpawnInterval = 4.2f;
        public float restBeatInterval = 20.0f;
        public float restBeatDuration = 5.0f;
        public bool isRestStage = false;
        public Color riverCleanColor = new Color(0.15f, 0.65f, 0.95f);
        public Color groundColor = new Color(0.32f, 0.68f, 0.30f);
    }
}
