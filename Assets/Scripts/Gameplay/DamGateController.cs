using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace CanalKeeper
{
    public enum DamGateState
    {
        Open,
        Moving,
        Closed
    }

    public class DamGateController : MonoBehaviour
    {
        [Header("Animator & Physics Gate")]
        public Animator gateAnimator;
        public Transform sluiceGateTransform;
        public Rigidbody sluiceGateBody;

        [Header("Spillway Waterfall VFX")]
        public ParticleSystem spillwayWaterfallVfx;

        [Header("Cinemachine Impulse")]
        public CinemachineImpulseSource impulseSource;

        [Header("Gate Motion Settings")]
        public float openLocalY = 0.72f;
        public float closedLocalY = -0.10f;
        public float moveDuration = 0.42f;

        public DamGateState CurrentGateState { get; private set; } = DamGateState.Open;

        private static readonly int IsClosedHash = Animator.StringToHash("IsClosed");
        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private Coroutine moveRoutine;

        private void Awake()
        {
            if (gateAnimator == null) gateAnimator = GetComponent<Animator>();
            if (impulseSource == null) impulseSource = GetComponent<CinemachineImpulseSource>();
            if (sluiceGateTransform != null && sluiceGateBody == null)
                sluiceGateBody = sluiceGateTransform.GetComponent<Rigidbody>();
        }

        private void Start()
        {
            ApplyImmediateState(false);
        }

        public void ApplyImmediateState(bool closed)
        {
            if (moveRoutine != null)
            {
                StopCoroutine(moveRoutine);
                moveRoutine = null;
            }

            CurrentGateState = closed ? DamGateState.Closed : DamGateState.Open;
            if (gateAnimator != null)
            {
                gateAnimator.SetBool(IsMovingHash, false);
                gateAnimator.SetBool(IsClosedHash, closed);
            }

            SetGateLocalY(closed ? closedLocalY : openLocalY);
            UpdateSpillwayVfx(closed, false);
        }

        public void SetGateClosed(bool closed)
        {
            if (moveRoutine != null) StopCoroutine(moveRoutine);
            moveRoutine = StartCoroutine(AnimateGateRoutine(closed));
        }

        private IEnumerator AnimateGateRoutine(bool targetClosed)
        {
            CurrentGateState = DamGateState.Moving;
            if (gateAnimator != null)
            {
                gateAnimator.SetBool(IsClosedHash, targetClosed);
                gateAnimator.SetBool(IsMovingHash, true);
            }

            UpdateSpillwayVfx(targetClosed, true);

            float startY = sluiceGateTransform != null ? sluiceGateTransform.localPosition.y : (targetClosed ? openLocalY : closedLocalY);
            float endY = targetClosed ? closedLocalY : openLocalY;
            float elapsed = 0f;

            while (elapsed < moveDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / moveDuration));
                SetGateLocalY(Mathf.Lerp(startY, endY, t));
                yield return null;
            }

            SetGateLocalY(endY);
            CurrentGateState = targetClosed ? DamGateState.Closed : DamGateState.Open;

            if (gateAnimator != null)
            {
                gateAnimator.SetBool(IsMovingHash, false);
                gateAnimator.SetBool(IsClosedHash, targetClosed);
            }

            UpdateSpillwayVfx(targetClosed, false);

            // Fire Cinemachine impulse on gate slam / release
            if (impulseSource != null)
            {
                float force = targetClosed ? 0.55f : 0.35f;
                impulseSource.GenerateImpulseWithForce(force);
            }

            moveRoutine = null;
        }

        private void SetGateLocalY(float localY)
        {
            if (sluiceGateTransform == null) return;
            Vector3 lp = sluiceGateTransform.localPosition;
            lp.y = localY;
            if (sluiceGateBody != null && sluiceGateBody.isKinematic)
            {
                Vector3 worldPos = transform.TransformPoint(lp);
                sluiceGateBody.MovePosition(worldPos);
            }
            sluiceGateTransform.localPosition = lp;
        }

        private void UpdateSpillwayVfx(bool closed, bool moving)
        {
            if (spillwayWaterfallVfx == null) return;

            var emission = spillwayWaterfallVfx.emission;
            var main = spillwayWaterfallVfx.main;

            if (moving)
            {
                emission.rateOverTime = 26f;
                main.startSpeed = 2.4f;
                if (!spillwayWaterfallVfx.isPlaying) spillwayWaterfallVfx.Play();
            }
            else if (closed)
            {
                emission.rateOverTime = 2f;
                main.startSpeed = 0.8f;
            }
            else
            {
                emission.rateOverTime = 52f;
                main.startSpeed = 3.6f;
                if (!spillwayWaterfallVfx.isPlaying) spillwayWaterfallVfx.Play();
            }
        }
    }
}
