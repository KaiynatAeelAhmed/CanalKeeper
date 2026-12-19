using UnityEngine;

namespace CanalKeeper
{
    public class RiverDebrisSpawner : MonoBehaviour
    {
        [Header("Canal Spawn Bounds")]
        public float spawnZ = 10.4f;
        public float spawnY = 0.16f;
        public float canalHalfWidth = 1.15f;

        private float spawnTimer = 0f;
        private float levelElapsed = 0f;

        public void ResetSpawner()
        {
            spawnTimer = 1.8f;
            levelElapsed = 0f;
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.Playing)
                return;
            if (ObjectPooler.Instance == null)
                return;

            LevelStageData stage = GameManager.Instance.GetCurrentStage();
            if (stage == null) return;

            levelElapsed += Time.deltaTime;

            // Periodic rest beat window: calm water with only occasional harmless leaves
            float restCycle = Mathf.Max(8f, stage.restBeatInterval);
            float cyclePos = levelElapsed % restCycle;
            bool inRestBeat = cyclePos >= (restCycle - stage.restBeatDuration);

            spawnTimer -= Time.deltaTime;
            if (spawnTimer > 0f) return;

            float interval = Mathf.Max(1.4f, stage.debrisSpawnInterval);
            spawnTimer = interval * Random.Range(0.82f, 1.22f);

            DebrisType chosenType = PickDebrisType(stage, inRestBeat);
            float spawnX = (chosenType == DebrisType.HeavyLogJam)
                ? Random.Range(-0.35f, 0.35f)
                : Random.Range(-canalHalfWidth, canalHalfWidth);

            ObjectPooler.Instance.GetDebris(chosenType, new Vector3(spawnX, spawnY, spawnZ));
        }

        private DebrisType PickDebrisType(LevelStageData stage, bool inRestBeat)
        {
            if (inRestBeat)
            {
                return DebrisType.Leaves;
            }

            int lvl = Mathf.Clamp(stage.levelNumber, 1, 10);
            float roll = Random.value;

            if (stage.isRestStage)
            {
                // Gentle breather levels: mostly leaves & light plastic
                if (roll < 0.62f) return DebrisType.Leaves;
                if (roll < 0.90f) return DebrisType.PlasticTrash;
                return DebrisType.OilSlick;
            }

            if (lvl <= 2)
            {
                if (roll < 0.50f) return DebrisType.Leaves;
                if (roll < 0.90f) return DebrisType.PlasticTrash;
                return DebrisType.OilSlick;
            }

            if (lvl <= 5)
            {
                if (roll < 0.32f) return DebrisType.Leaves;
                if (roll < 0.66f) return DebrisType.PlasticTrash;
                if (roll < 0.86f) return DebrisType.OilSlick;
                return DebrisType.HeavyLogJam;
            }

            // Levels 6-10: full mix of all 4 obstacle types
            if (roll < 0.22f) return DebrisType.Leaves;
            if (roll < 0.50f) return DebrisType.PlasticTrash;
            if (roll < 0.78f) return DebrisType.OilSlick;
            return DebrisType.HeavyLogJam;
        }
    }
}
