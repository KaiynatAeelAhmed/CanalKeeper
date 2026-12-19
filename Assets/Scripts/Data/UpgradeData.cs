using UnityEngine;

namespace CanalKeeper
{
    public enum UpgradeType
    {
        WheelTurbineOutput,
        CanalFlowEfficiency,
        WaterPurifierFilter,
        DamValveAutomation
    }

    [CreateAssetMenu(fileName = "NewUpgradeData", menuName = "CanalKeeper/Upgrade Data")]
    public class UpgradeData : ScriptableObject
    {
        public string upgradeId = "turbine_power";
        public string upgradeName = "Turbine Blades";
        [TextArea] public string description = "Increases base $/s output of all water wheels.";
        public UpgradeType upgradeType = UpgradeType.WheelTurbineOutput;
        public int baseCost = 100;
        public float costGrowth = 1.5f;
        public float valuePerLevel = 4f;
        public int maxLevel = 10;

        public int GetCostAtLevel(int currentLevel)
        {
            return Mathf.RoundToInt(baseCost * Mathf.Pow(costGrowth, currentLevel));
        }

        public float GetBonusAtLevel(int currentLevel)
        {
            return currentLevel * valuePerLevel;
        }
    }
}
