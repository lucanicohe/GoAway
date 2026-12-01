
using System;
using UnityEngine;

public class DroidekaRig : MonoBehaviour
{
    [Serializable]
    public class Joint
    {
        public Transform pivot;

        [HideInInspector]
        public Vector3 deployedPosition;

        [HideInInspector]
        public Quaternion deployedRotation;

        [HideInInspector]
        public Vector3 foldedPosition;

        [HideInInspector]
        public Quaternion foldedRotation;

        [Range(0f, 1f)]
        public float startTime = 0f;

        [Range(0f, 1f)]
        public float endTime = 1f;

        public AnimationCurve easing =
            AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        public void CaptureDeployed()
        {
            if (!pivot) return;

            deployedPosition = pivot.localPosition;
            deployedRotation = pivot.localRotation;
        }

        public void CaptureFolded()
        {
            if (!pivot) return;

            foldedPosition = pivot.localPosition;
            foldedRotation = pivot.localRotation;
        }

        public void Apply(float progress)
        {
            if (!pivot) return;

            float t = endTime > startTime
                ? Mathf.InverseLerp(startTime, endTime, progress)
                : (progress >= startTime ? 1f : 0f);

            t = Mathf.Clamp01(easing.Evaluate(t));

            pivot.localPosition = Vector3.Lerp(
                deployedPosition,
                foldedPosition,
                t
            );

            pivot.localRotation = Quaternion.Slerp(
                deployedRotation,
                foldedRotation,
                t
            );
        }
    }

    [Header("Mechanical Joints")]
    public Joint[] joints;

    [Header("Transformation")]
    [Min(0.01f)]
    public float transformationDuration = 1.2f;

    [HideInInspector]
    public bool deployedCaptured;

    [HideInInspector]
    public bool foldedCaptured;

    [HideInInspector]
    public float progress;

    private float targetProgress;

    public bool IsFolded => progress >= 0.999f;
    public bool IsDeployed => progress <= 0.001f;

    public bool IsReady =>
        deployedCaptured && foldedCaptured;

    private void Start()
    {
        targetProgress = progress;

        if (IsReady)
            ApplyPose(progress);
    }

    private void Update()
    {
        if (!IsReady) return;

        if (Mathf.Approximately(progress, targetProgress))
            return;

        float next = Mathf.MoveTowards(
            progress,
            targetProgress,
            Time.deltaTime /
            Mathf.Max(0.01f, transformationDuration)
        );

        ApplyPose(next);
    }

    public void CaptureDeployedPose()
    {
        if (joints == null) return;

        foreach (Joint joint in joints)
            joint?.CaptureDeployed();

        deployedCaptured = true;
        progress = 0f;
    }

    public void CaptureFoldedPose()
    {
        if (joints == null) return;

        foreach (Joint joint in joints)
            joint?.CaptureFolded();

        foldedCaptured = true;
        progress = 1f;
    }

    public void ApplyPose(float value)
    {
        if (!IsReady || joints == null) return;

        progress = Mathf.Clamp01(value);

        foreach (Joint joint in joints)
            joint?.Apply(progress);
    }

    public void Fold()
    {
        targetProgress = 1f;
    }

    public void Deploy()
    {
        targetProgress = 0f;
    }

    public void Toggle()
    {
        targetProgress =
            targetProgress > 0.5f ? 0f : 1f;
    }
}
