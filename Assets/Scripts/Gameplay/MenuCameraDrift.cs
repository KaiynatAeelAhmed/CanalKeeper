using UnityEngine;

namespace CanalKeeper
{
    /// <summary>
    /// Gently drifts/pans the camera over the live 3D riverside village during Splash and Main Menu,
    /// then smoothly returns to the exact gameplay camera pose when Play is pressed.
    /// Works cleanly on CanalCinemachineCam without interfering with Cinemachine Impulse shakes.
    /// </summary>
    public class MenuCameraDrift : MonoBehaviour
    {
        [Header("Menu Drift Settings")]
        public Vector3 focusTarget = new Vector3(-0.3f, 1.35f, 2.5f);
        public float horizontalDriftAmplitude = 1.45f;
        public float verticalDriftAmplitude = 0.32f;
        public float depthDriftAmplitude = 0.65f;
        public float driftSpeed = 0.24f;
        public float returnLerpSpeed = 4.5f;

        private Vector3 gameplayPosition;
        private Quaternion gameplayRotation;
        private float driftTime = 0f;
        private bool initialized = false;

        private void Awake()
        {
            CaptureGameplayPose();
        }

        public void CaptureGameplayPose()
        {
            gameplayPosition = transform.position;
            gameplayRotation = transform.rotation;
            initialized = true;
        }

        private void LateUpdate()
        {
            if (!initialized) CaptureGameplayPose();

            bool isMenuOrSplash = GameManager.Instance == null
                || GameManager.Instance.CurrentFlowState == GameFlowState.Menu;

            if (isMenuOrSplash)
            {
                driftTime += Time.unscaledDeltaTime * driftSpeed;
                float xOff = Mathf.Sin(driftTime) * horizontalDriftAmplitude;
                float yOff = Mathf.Sin(driftTime * 1.35f + 0.6f) * verticalDriftAmplitude;
                float zOff = Mathf.Cos(driftTime * 0.85f) * depthDriftAmplitude;

                Vector3 targetPos = gameplayPosition + new Vector3(xOff, yOff, zOff);
                Quaternion targetRot = Quaternion.LookRotation((focusTarget - targetPos).normalized, Vector3.up);

                float step = Time.unscaledDeltaTime * 2.2f;
                transform.position = Vector3.Lerp(transform.position, targetPos, step);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, step);
            }
            else
            {
                float step = Time.unscaledDeltaTime * returnLerpSpeed;
                if ((transform.position - gameplayPosition).sqrMagnitude > 0.0001f
                    || Quaternion.Angle(transform.rotation, gameplayRotation) > 0.02f)
                {
                    transform.position = Vector3.Lerp(transform.position, gameplayPosition, step);
                    transform.rotation = Quaternion.Slerp(transform.rotation, gameplayRotation, step);
                }
                else
                {
                    transform.position = gameplayPosition;
                    transform.rotation = gameplayRotation;
                }
            }
        }
    }
}
