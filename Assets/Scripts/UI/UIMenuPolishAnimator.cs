using UnityEngine;

namespace CanalKeeper
{
    public enum UIPolishMotionType
    {
        SpinCoin,
        TwinkleSparkle,
        GentleBounce,
        VictoryPop,
        WobbleShake
    }

    public class UIMenuPolishAnimator : MonoBehaviour
    {
        public UIPolishMotionType motionType = UIPolishMotionType.SpinCoin;
        public float speed = 2.4f;
        public float amplitude = 0.14f;
        public float phaseOffset = 0f;

        private Vector3 baseScale = Vector3.one;
        private Vector3 baseEuler;

        private void Awake()
        {
            baseScale = transform.localScale;
            baseEuler = transform.localEulerAngles;
        }

        private void Update()
        {
            float t = Time.unscaledTime * speed + phaseOffset;

            switch (motionType)
            {
                case UIPolishMotionType.SpinCoin:
                    transform.localRotation = Quaternion.Euler(baseEuler.x, baseEuler.y + t * 85f, baseEuler.z);
                    break;

                case UIPolishMotionType.TwinkleSparkle:
                    float s = 1f + Mathf.Sin(t) * amplitude;
                    transform.localScale = baseScale * s;
                    transform.localRotation = Quaternion.Euler(baseEuler.x, baseEuler.y, baseEuler.z + Mathf.Sin(t * 0.7f) * 14f);
                    break;

                case UIPolishMotionType.GentleBounce:
                    float b = 1f + Mathf.Sin(t) * (amplitude * 0.25f);
                    transform.localScale = baseScale * b;
                    break;

                case UIPolishMotionType.VictoryPop:
                    float vp = 1f + Mathf.Sin(t * 1.4f) * (amplitude * 0.55f);
                    transform.localScale = baseScale * vp;
                    transform.localRotation = Quaternion.Euler(baseEuler.x, baseEuler.y, baseEuler.z + Mathf.Sin(t * 0.9f) * 2.5f);
                    break;

                case UIPolishMotionType.WobbleShake:
                    float ws = Mathf.Sin(t * 2.8f) * 4.5f;
                    float wScale = 1f + Mathf.Sin(t * 1.6f) * 0.03f;
                    transform.localScale = baseScale * wScale;
                    transform.localRotation = Quaternion.Euler(baseEuler.x, baseEuler.y, baseEuler.z + ws);
                    break;
            }
        }
    }
}
