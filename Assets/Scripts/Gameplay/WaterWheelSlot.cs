using System;
using UnityEngine;
using UnityEngine.UI;

namespace CanalKeeper
{
    public class WaterWheelSlot : MonoBehaviour
    {
        [Header("Wheel Upgrade Curve")]
        [SerializeField] private double baseCost = 50.0;
        [SerializeField] private double costMultiplier = 1.5;
        [SerializeField] private double baseOutputPerSec = 12.0;
        [SerializeField] private double outputIncreasePerLevel = 3.0;

        [Header("Evolution Visuals")]
        [SerializeField] private GameObject tier1WheelVisual;
        [SerializeField] private GameObject tier2TurbineVisual;
        [SerializeField] private GameObject tier3HydroVisual;
        [SerializeField] private ParticleSystem splashParticles;
        [SerializeField] private Text worldLabel;

        private bool isBuilt = false;
        private int currentLevel = 0;
        private float spinSpeed = 95f;
        private float punchTimer = 0f;
        private Vector3 baseScale = Vector3.one;

        public bool IsBuilt => isBuilt;
        public int CurrentLevel => currentLevel;

        public void SetupVisuals(GameObject t1, GameObject t2, GameObject t3, ParticleSystem ps, Text label)
        {
            tier1WheelVisual = t1;
            tier2TurbineVisual = t2;
            tier3HydroVisual = t3;
            splashParticles = ps;
            worldLabel = label;
            ResetSlot();
        }

        public void ResetSlot()
        {
            isBuilt = false;
            currentLevel = 0;
            UpdateEvolutionModel();
            RefreshLabel();
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
                return;

            if (isBuilt)
            {
                float speedMult = GameManager.Instance.IsDamClosed ? 1.6f : 1.0f;
                speedMult *= GameManager.Instance.GetWheelSpinMultiplier();
                if (tier1WheelVisual != null && tier1WheelVisual.activeSelf)
                    tier1WheelVisual.transform.Rotate(Vector3.right * (spinSpeed * speedMult * Time.deltaTime));
                if (tier2TurbineVisual != null && tier2TurbineVisual.activeSelf)
                    tier2TurbineVisual.transform.Rotate(Vector3.right * (spinSpeed * 1.25f * speedMult * Time.deltaTime));
                if (tier3HydroVisual != null && tier3HydroVisual.activeSelf)
                    tier3HydroVisual.transform.Rotate(Vector3.right * (spinSpeed * 1.6f * speedMult * Time.deltaTime));
            }

            if (punchTimer > 0f)
            {
                punchTimer -= Time.deltaTime;
                float s = 1f + Mathf.Sin((punchTimer / 0.25f) * Mathf.PI) * 0.22f;
                transform.localScale = baseScale * s;
                if (punchTimer <= 0f) transform.localScale = baseScale;
            }
        }

        private void OnMouseDown()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
                return;
            OnSlotClicked();
        }

        public void OnSlotClicked()
        {
            if (GameManager.Instance == null) return;

            double cost = GetNextActionCost();
            if (GameManager.Instance.TrySpendRunMoney(cost))
            {
                if (!isBuilt)
                {
                    isBuilt = true;
                    currentLevel = 1;
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayBuild();
                }
                else
                {
                    currentLevel++;
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayUpgrade();
                }

                punchTimer = 0.25f;
                if (splashParticles != null) splashParticles.Play();
                GameManager.Instance.TriggerCameraShake(0.14f);
                UpdateEvolutionModel();
                RefreshLabel();
            }
        }

        private void UpdateEvolutionModel()
        {
            if (tier1WheelVisual != null) tier1WheelVisual.SetActive(isBuilt && currentLevel < 3);
            if (tier2TurbineVisual != null) tier2TurbineVisual.SetActive(isBuilt && currentLevel >= 3 && currentLevel < 5);
            if (tier3HydroVisual != null) tier3HydroVisual.SetActive(isBuilt && currentLevel >= 5);
        }

        public double GetNextActionCost()
        {
            if (!isBuilt) return baseCost;
            return Math.Round(baseCost * Math.Pow(costMultiplier, currentLevel));
        }

        public double GetCurrentOutput()
        {
            if (!isBuilt) return 0.0;
            float metaBonus = GameManager.Instance != null ? GameManager.Instance.GetMetaTurbineBonus() : 0f;
            return (baseOutputPerSec + metaBonus) + (currentLevel - 1) * outputIncreasePerLevel;
        }

        public string GetEvolutionTierName()
        {
            if (currentLevel >= 5) return "GOLDEN TURBINE";
            if (currentLevel >= 3) return "IRON WHEEL";
            return "WOOD WHEEL";
        }

        public void RefreshLabel()
        {
            if (worldLabel == null) return;
            if (!isBuilt)
            {
                worldLabel.text = $"BUILD WHEEL\n<color=#FFE680>${NumberFormatter.Format(GetNextActionCost())}</color>";
            }
            else
            {
                worldLabel.text = $"{GetEvolutionTierName()} LVL {currentLevel}\n<color=#FFE680>+${NumberFormatter.Format(GetCurrentOutput())}/s | UPG: ${NumberFormatter.Format(GetNextActionCost())}</color>";
            }
        }
    }
}
