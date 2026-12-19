using UnityEngine;
using UnityEngine.EventSystems;

namespace CanalKeeper
{
    public class UIButtonFeedback : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float hoverScale = 1.04f;
        [SerializeField] private float pressScale = 0.95f;
        [SerializeField] private float lerpSpeed = 14f;

        private Vector3 baseScale = Vector3.one;
        private Vector3 targetScale = Vector3.one;
        private bool isHovered = false;
        private bool isPressed = false;

        private void Awake()
        {
            baseScale = transform.localScale;
            targetScale = baseScale;
        }

        private void OnEnable()
        {
            isHovered = false;
            isPressed = false;
            targetScale = baseScale;
            transform.localScale = baseScale;
        }

        private void Update()
        {
            if ((transform.localScale - targetScale).sqrMagnitude > 0.00001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Time.unscaledDeltaTime * lerpSpeed);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            isHovered = true;
            if (!isPressed) targetScale = baseScale * hoverScale;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            isHovered = false;
            isPressed = false;
            targetScale = baseScale;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            isPressed = true;
            targetScale = baseScale * pressScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            isPressed = false;
            targetScale = isHovered ? baseScale * hoverScale : baseScale;
        }
    }
}
