using System.Collections.Generic;
using UnityEngine;

namespace CanalKeeper
{
    public class ObjectPooler : MonoBehaviour
    {
        public static ObjectPooler Instance { get; private set; }

        [Header("Floating Popup Pool")]
        [SerializeField] private GameObject floatingTextPrefab;
        [SerializeField] private int initialPoolSize = 15;

        [Header("River Debris Pools (4 Types)")]
        [SerializeField] private GameObject leavesPrefab;
        [SerializeField] private GameObject plasticPrefab;
        [SerializeField] private GameObject oilSlickPrefab;
        [SerializeField] private GameObject logJamPrefab;
        [SerializeField] private Transform debrisContainer;
        [SerializeField] private int debrisPoolSizePerType = 6;

        private readonly Queue<FloatingIncomePopup> textPool = new Queue<FloatingIncomePopup>();
        private readonly Dictionary<DebrisType, Queue<RiverDebris>> debrisPools = new Dictionary<DebrisType, Queue<RiverDebris>>();
        private readonly List<RiverDebris> activeDebris = new List<RiverDebris>();

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); return; }

            EnsureDebrisPoolDictionaries();
        }

        private void Start()
        {
            // Warm pools at runtime if templates exist (or create runtime fallbacks cleanly)
            EnsureDebrisRuntimeReady();
        }

        private void EnsureDebrisPoolDictionaries()
        {
            foreach (DebrisType dt in System.Enum.GetValues(typeof(DebrisType)))
            {
                if (!debrisPools.ContainsKey(dt))
                    debrisPools[dt] = new Queue<RiverDebris>();
            }
        }

        public void InitializePool(GameObject prefab, Transform parentContainer)
        {
            floatingTextPrefab = prefab;
            for (int i = 0; i < initialPoolSize; i++)
            {
                GameObject obj = Instantiate(floatingTextPrefab, parentContainer);
                obj.SetActive(false);
                FloatingIncomePopup popup = obj.GetComponent<FloatingIncomePopup>();
                if (popup != null) textPool.Enqueue(popup);
            }
        }

        public void InitializeDebrisPools(
            GameObject leavesTemplate,
            GameObject plasticTemplate,
            GameObject oilTemplate,
            GameObject logJamTemplate,
            Transform parentContainer)
        {
            leavesPrefab = leavesTemplate;
            plasticPrefab = plasticTemplate;
            oilSlickPrefab = oilTemplate;
            logJamPrefab = logJamTemplate;
            debrisContainer = parentContainer;

            EnsureDebrisPoolDictionaries();
            PrewarmDebrisType(DebrisType.Leaves, leavesPrefab);
            PrewarmDebrisType(DebrisType.PlasticTrash, plasticPrefab);
            PrewarmDebrisType(DebrisType.OilSlick, oilSlickPrefab);
            PrewarmDebrisType(DebrisType.HeavyLogJam, logJamPrefab);
        }

        private void EnsureDebrisRuntimeReady()
        {
            EnsureDebrisPoolDictionaries();
            if (debrisContainer == null)
            {
                GameObject c = new GameObject("PooledDebris");
                debrisContainer = c.transform;
            }

            // Collect any pre-created inactive children under debrisContainer
            foreach (RiverDebris rd in debrisContainer.GetComponentsInChildren<RiverDebris>(true))
            {
                if (rd.gameObject == leavesPrefab || rd.gameObject == plasticPrefab
                    || rd.gameObject == oilSlickPrefab || rd.gameObject == logJamPrefab)
                    continue;

                if (!rd.gameObject.activeSelf && !debrisPools[rd.debrisType].Contains(rd))
                {
                    debrisPools[rd.debrisType].Enqueue(rd);
                }
            }
        }

        private void PrewarmDebrisType(DebrisType type, GameObject template)
        {
            if (template == null || debrisContainer == null) return;
            for (int i = 0; i < debrisPoolSizePerType; i++)
            {
                GameObject obj = Instantiate(template, debrisContainer);
                obj.name = $"Debris_{type}_{i + 1}";
                obj.SetActive(false);
                RiverDebris rd = obj.GetComponent<RiverDebris>();
                if (rd != null)
                {
                    rd.debrisType = type;
                    debrisPools[type].Enqueue(rd);
                }
            }
        }

        public RiverDebris GetDebris(DebrisType type, Vector3 spawnPosition)
        {
            EnsureDebrisPoolDictionaries();
            Queue<RiverDebris> queue = debrisPools[type];

            RiverDebris item = null;
            while (queue.Count > 0 && item == null)
            {
                item = queue.Dequeue();
            }

            if (item == null)
            {
                GameObject template = GetDebrisTemplate(type);
                Transform parent = debrisContainer != null ? debrisContainer : transform;
                if (template != null)
                {
                    GameObject obj = Instantiate(template, parent);
                    item = obj.GetComponent<RiverDebris>();
                }
                else
                {
                    item = CreateFallbackDebris(type, parent);
                }
            }

            if (item != null)
            {
                item.debrisType = type;
                item.gameObject.SetActive(true);
                item.Activate(spawnPosition, ReturnDebris);
                if (!activeDebris.Contains(item)) activeDebris.Add(item);
            }

            return item;
        }

        public void ReturnDebris(RiverDebris debris)
        {
            if (debris == null) return;
            EnsureDebrisPoolDictionaries();
            activeDebris.Remove(debris);
            debris.gameObject.SetActive(false);
            if (!debrisPools[debris.debrisType].Contains(debris))
            {
                debrisPools[debris.debrisType].Enqueue(debris);
            }
        }

        public void ReturnAllActiveDebris()
        {
            for (int i = activeDebris.Count - 1; i >= 0; i--)
            {
                RiverDebris d = activeDebris[i];
                if (d != null) d.ForceCleanup();
            }
            activeDebris.Clear();
        }

        public void TriggerDamFlowSurge(bool strongFlush)
        {
            for (int i = activeDebris.Count - 1; i >= 0; i--)
            {
                RiverDebris d = activeDebris[i];
                if (d != null && d.gameObject.activeInHierarchy)
                {
                    d.OnDamFlowSurge(strongFlush);
                }
            }
        }

        private GameObject GetDebrisTemplate(DebrisType type)
        {
            switch (type)
            {
                case DebrisType.Leaves: return leavesPrefab;
                case DebrisType.PlasticTrash: return plasticPrefab;
                case DebrisType.OilSlick: return oilSlickPrefab;
                case DebrisType.HeavyLogJam: return logJamPrefab;
                default: return leavesPrefab;
            }
        }

        private RiverDebris CreateFallbackDebris(DebrisType type, Transform parent)
        {
            PrimitiveType prim = type == DebrisType.HeavyLogJam ? PrimitiveType.Cylinder
                : (type == DebrisType.OilSlick ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            GameObject go = GameObject.CreatePrimitive(prim);
            go.name = $"Debris_{type}_Runtime";
            go.transform.SetParent(parent, false);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && urpLit != null)
            {
                Material m = new Material(urpLit);
                switch (type)
                {
                    case DebrisType.Leaves:
                        go.transform.localScale = new Vector3(0.45f, 0.08f, 0.45f);
                        m.color = new Color(0.25f, 0.72f, 0.22f);
                        break;
                    case DebrisType.PlasticTrash:
                        go.transform.localScale = new Vector3(0.48f, 0.30f, 0.42f);
                        m.color = new Color(0.92f, 0.35f, 0.25f);
                        break;
                    case DebrisType.OilSlick:
                        go.transform.localScale = new Vector3(1.15f, 0.04f, 1.15f);
                        m.color = new Color(0.12f, 0.10f, 0.16f);
                        break;
                    case DebrisType.HeavyLogJam:
                        go.transform.localScale = new Vector3(0.42f, 1.15f, 0.42f);
                        go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                        m.color = new Color(0.42f, 0.25f, 0.12f);
                        break;
                }
                r.sharedMaterial = m;
            }

            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            Collider col = go.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            RiverDebris rd = go.AddComponent<RiverDebris>();
            rd.debrisType = type;
            return rd;
        }

        public FloatingIncomePopup GetPopup(Vector3 worldPosition, string text, Color color)
        {
            FloatingIncomePopup item = null;
            while (textPool.Count > 0 && item == null)
            {
                item = textPool.Dequeue();
            }

            if (item == null && floatingTextPrefab != null)
            {
                GameObject obj = Instantiate(floatingTextPrefab, transform);
                item = obj.GetComponent<FloatingIncomePopup>();
            }

            if (item != null)
            {
                item.gameObject.SetActive(true);
                item.Activate(worldPosition, text, color, ReturnPopup);
            }
            return item;
        }

        public void ReturnPopup(FloatingIncomePopup popup)
        {
            if (popup == null) return;
            popup.gameObject.SetActive(false);
            textPool.Enqueue(popup);
        }
    }
}
