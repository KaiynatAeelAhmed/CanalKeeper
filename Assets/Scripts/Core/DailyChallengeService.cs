using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace CanalKeeper
{
    public class DailyChallengeService : MonoBehaviour
    {
        public static DailyChallengeService Instance { get; private set; }

        [Header("REST Endpoint Configuration")]
        [Tooltip("Configurable public JSON REST endpoint fetched on startup (5s timeout).")]
        public string endpointUrl = "https://jsonplaceholder.typicode.com/todos/1";
        public int requestTimeoutSeconds = 5;

        public bool IsOnline { get; private set; } = false;
        public bool HasCompletedFetch { get; private set; } = false;
        public float IncomeMultiplier { get; private set; } = 1.0f;
        public string BannerText { get; private set; } = "Checking Daily Challenge...";

        public event Action OnChallengeUpdated;

        [Serializable]
        private class DailyChallengeResponse
        {
            public int id;
            public int userId;
            public string title;
            public int bonusPercent;
            public bool completed;
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(gameObject); return; }
        }

        private void Start()
        {
            StartCoroutine(FetchDailyChallengeRoutine());
        }

        public void RefreshDailyChallenge()
        {
            StartCoroutine(FetchDailyChallengeRoutine());
        }

        private IEnumerator FetchDailyChallengeRoutine()
        {
            if (string.IsNullOrWhiteSpace(endpointUrl) || Application.internetReachability == NetworkReachability.NotReachable)
            {
                ApplyOfflineFallback("No network connection detected");
                yield break;
            }

            using (UnityWebRequest request = UnityWebRequest.Get(endpointUrl))
            {
                request.timeout = Mathf.Max(1, requestTimeoutSeconds);
                request.SetRequestHeader("Accept", "application/json");

                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    ApplyOfflineFallback($"Request failed ({request.result})");
                    yield break;
                }

                string json = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
                if (string.IsNullOrWhiteSpace(json))
                {
                    ApplyOfflineFallback("Empty response");
                    yield break;
                }

                try
                {
                    DailyChallengeResponse payload = JsonUtility.FromJson<DailyChallengeResponse>(json);
                    int bonusPercent = ResolveDailyBonusPercent(payload);

                    IsOnline = true;
                    HasCompletedFetch = true;
                    IncomeMultiplier = 1f + (bonusPercent / 100f);
                    BannerText = $"Daily Bonus: +{bonusPercent}% Income";
                    Debug.Log($"[CanalKeeper DailyChallenge] Online REST fetch succeeded -> {BannerText}");
                    OnChallengeUpdated?.Invoke();
                }
                catch
                {
                    ApplyOfflineFallback("JSON parse fallback");
                }
            }
        }

        private int ResolveDailyBonusPercent(DailyChallengeResponse payload)
        {
            if (payload != null && payload.bonusPercent >= 5 && payload.bonusPercent <= 100)
            {
                return payload.bonusPercent;
            }

            // Deterministic daily bonus (+15%, +20%, or +25%) seeded by UTC day + REST payload id
            int seed = DateTime.UtcNow.DayOfYear + (payload != null ? payload.id : 1);
            int[] tiers = { 15, 20, 25 };
            return tiers[Mathf.Abs(seed) % tiers.Length];
        }

        private void ApplyOfflineFallback(string reason)
        {
            IsOnline = false;
            HasCompletedFetch = true;
            IncomeMultiplier = 1.0f;
            BannerText = "Offline mode — playing standard rules";
            Debug.Log($"[CanalKeeper DailyChallenge] {reason}. Continuing gracefully in offline mode.");
            OnChallengeUpdated?.Invoke();
        }
    }
}
