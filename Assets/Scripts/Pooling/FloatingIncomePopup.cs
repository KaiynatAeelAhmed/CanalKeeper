using System;
using UnityEngine;
using UnityEngine.UI;

namespace CanalKeeper
{
    public class FloatingIncomePopup : MonoBehaviour
    {
        [SerializeField] private Text labelText;
        private float timer;
        private float duration = 0.85f;
        private Action<FloatingIncomePopup> onFinished;
        private RectTransform rectTransform;
        private Camera mainCam;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (labelText == null) labelText = GetComponent<Text>();
            mainCam = Camera.main;
        }

        public void Activate(Vector3 worldPos, string text, Color color, Action<FloatingIncomePopup> returnCallback)
        {
            if (mainCam == null) mainCam = Camera.main;
            onFinished = returnCallback;
            timer = 0f;
            if (labelText != null)
            {
                labelText.text = text;
                labelText.color = color;
            }
            if (mainCam != null && rectTransform != null)
            {
                rectTransform.position = mainCam.WorldToScreenPoint(worldPos + Vector3.up * 1.2f);
            }
            transform.localScale = Vector3.one * 0.7f;
        }

        private void Update()
        {
            timer += Time.unscaledDeltaTime;
            if (rectTransform != null)
            {
                rectTransform.position += Vector3.up * (75f * Time.unscaledDeltaTime);
            }
            float t = Mathf.Clamp01(timer / duration);
            float scale = t < 0.25f ? Mathf.Lerp(0.7f, 1.15f, t / 0.25f) : Mathf.Lerp(1.15f, 0.9f, (t - 0.25f) / 0.75f);
            transform.localScale = Vector3.one * scale;

            if (timer >= duration)
            {
                onFinished?.Invoke(this);
            }
        }
    }
}
