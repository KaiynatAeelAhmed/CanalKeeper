using System;
using UnityEngine;

namespace CanalKeeper
{
    public enum DebrisType
    {
        Leaves = 0,
        PlasticTrash = 1,
        OilSlick = 2,
        HeavyLogJam = 3
    }

    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(Rigidbody))]
    public class RiverDebris : MonoBehaviour
    {
        [Header("Debris Configuration")]
        public DebrisType debrisType = DebrisType.Leaves;
        public float baseSpeed = 2.4f;
        public float qualityPenaltyOnContact = 0f;
        public float continuousQualityDrain = 0f;
        public double clearRewardMoney = 10.0;
        public float clearQualityBonus = 0f;

        private Action<RiverDebris> onReturnCallback;
        private bool isJammed = false;
        private bool hasAppliedContactPenalty = false;
        private float bobPhase = 0f;
        private float baseY = 0.16f;
        private Rigidbody rb;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        public void Activate(Vector3 spawnPosition, Action<RiverDebris> returnCallback)
        {
            onReturnCallback = returnCallback;
            transform.position = spawnPosition;
            baseY = spawnPosition.y;
            bobPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            isJammed = false;
            hasAppliedContactPenalty = false;

            ConfigureStatsForType();
        }

        private void ConfigureStatsForType()
        {
            switch (debrisType)
            {
                case DebrisType.Leaves:
                    baseSpeed = 2.8f;
                    qualityPenaltyOnContact = 0f;
                    continuousQualityDrain = 0f;
                    clearRewardMoney = 10.0;
                    clearQualityBonus = 1.0f;
                    break;

                case DebrisType.PlasticTrash:
                    baseSpeed = 2.3f;
                    qualityPenaltyOnContact = 5.5f;
                    continuousQualityDrain = 0.6f;
                    clearRewardMoney = 14.0;
                    clearQualityBonus = 2.0f;
                    break;

                case DebrisType.OilSlick:
                    baseSpeed = 1.9f;
                    qualityPenaltyOnContact = 11.0f;
                    continuousQualityDrain = 2.6f;
                    clearRewardMoney = 20.0;
                    clearQualityBonus = 3.5f;
                    break;

                case DebrisType.HeavyLogJam:
                    baseSpeed = 1.45f;
                    qualityPenaltyOnContact = 4.0f;
                    continuousQualityDrain = 1.0f;
                    clearRewardMoney = 28.0;
                    clearQualityBonus = 2.5f;
                    break;
            }
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
                return;

            LevelStageData stage = GameManager.Instance.GetCurrentStage();
            float stageFlow = stage != null ? Mathf.Max(0.5f, stage.flowSpeed) : 1f;
            float damFlowMult = GameManager.Instance.IsDamClosed ? 0.35f : 1.0f;

            // Subtle floating bob & drift
            bobPhase += Time.deltaTime * 3.2f;
            Vector3 pos = transform.position;

            if (!isJammed)
            {
                float moveSpeed = baseSpeed * stageFlow * damFlowMult;
                pos.z -= moveSpeed * Time.deltaTime;
                pos.y = baseY + Mathf.Sin(bobPhase) * 0.03f;
                transform.position = pos;

                if (debrisType == DebrisType.Leaves || debrisType == DebrisType.PlasticTrash)
                {
                    transform.Rotate(Vector3.up, 28f * Time.deltaTime, Space.World);
                }

                // Heavy log jams snag near the dam/wheel channel until clicked or flushed
                if (debrisType == DebrisType.HeavyLogJam && pos.z <= 4.1f && pos.z >= -2.5f && !isJammed)
                {
                    StartLogJam();
                }
            }
            else
            {
                // Slight vibration while wedged in the canal
                pos.y = baseY + Mathf.Sin(bobPhase * 2f) * 0.015f;
                transform.position = pos;
            }

            // Continuous pollution drain for Oil Slick / Plastic / Jammed Logs
            if (continuousQualityDrain > 0f)
            {
                GameManager.Instance.ApplyWaterQualityDelta(-continuousQualityDrain * Time.deltaTime);
            }

            // Despawn cleanly past the downstream exit
            if (pos.z < -10.8f)
            {
                ReleaseToPool();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
                return;

            bool hitWheel = other.GetComponent<WaterWheelSlot>() != null;
            bool hitDam = other.gameObject.name.Contains("Dam");

            if (!hitWheel && !hitDam)
                return;

            if (debrisType == DebrisType.HeavyLogJam && !isJammed)
            {
                StartLogJam();
            }

            if (!hasAppliedContactPenalty && qualityPenaltyOnContact > 0f)
            {
                hasAppliedContactPenalty = true;
                GameManager.Instance.ApplyWaterQualityDelta(-qualityPenaltyOnContact);
                if (ObjectPooler.Instance != null)
                {
                    string warn = debrisType == DebrisType.OilSlick ? "OIL SPILL!" : "POLLUTION!";
                    ObjectPooler.Instance.GetPopup(transform.position + Vector3.up * 0.6f, warn, new Color(1f, 0.35f, 0.25f));
                }
            }
        }

        private void OnMouseDown()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
                return;

            ClearByPlayer(true);
        }

        public void OnDamFlowSurge(bool strongFlush)
        {
            if (!gameObject.activeInHierarchy) return;

            if (isJammed)
            {
                if (strongFlush)
                {
                    ClearByPlayer(false);
                }
                return;
            }

            if (debrisType == DebrisType.Leaves || (strongFlush && debrisType == DebrisType.PlasticTrash))
            {
                ClearByPlayer(false);
            }
        }

        private void StartLogJam()
        {
            if (isJammed) return;
            isJammed = true;
            GameManager.Instance?.RegisterLogJam(this);
            if (ObjectPooler.Instance != null)
            {
                ObjectPooler.Instance.GetPopup(transform.position + Vector3.up * 0.8f, "LOG JAM! CLICK!", new Color(1f, 0.68f, 0.2f));
            }
        }

        public void ClearByPlayer(bool clickedDirectly)
        {
            if (isJammed)
            {
                isJammed = false;
                GameManager.Instance?.UnregisterLogJam(this);
            }

            if (GameManager.Instance != null)
            {
                double reward = clickedDirectly ? clearRewardMoney : Math.Floor(clearRewardMoney * 0.6);
                if (reward > 0)
                {
                    GameManager.Instance.AddBonusRunMoney(reward);
                }
                if (clearQualityBonus > 0f)
                {
                    GameManager.Instance.ApplyWaterQualityDelta(clearQualityBonus);
                }
            }

            if (ObjectPooler.Instance != null)
            {
                Color popCol = debrisType == DebrisType.Leaves
                    ? new Color(0.55f, 1f, 0.55f)
                    : new Color(0.35f, 0.95f, 1f);
                string label = clickedDirectly
                    ? $"+${NumberFormatter.Format(clearRewardMoney)}"
                    : "FLUSHED!";
                ObjectPooler.Instance.GetPopup(transform.position + Vector3.up * 0.5f, label, popCol);
            }

            if (AudioManager.Instance != null)
            {
                if (debrisType == DebrisType.HeavyLogJam) AudioManager.Instance.PlayBuild();
                else AudioManager.Instance.PlayCoin();
            }

            ReleaseToPool();
        }

        public void ForceCleanup()
        {
            if (isJammed)
            {
                isJammed = false;
                GameManager.Instance?.UnregisterLogJam(this);
            }
            ReleaseToPool();
        }

        private void ReleaseToPool()
        {
            if (isJammed)
            {
                isJammed = false;
                GameManager.Instance?.UnregisterLogJam(this);
            }
            onReturnCallback?.Invoke(this);
        }
    }
}
