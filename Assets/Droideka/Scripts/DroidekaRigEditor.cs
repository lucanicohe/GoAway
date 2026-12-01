
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

[CustomEditor(typeof(DroidekaRig))]
public class DroidekaRigEditor : Editor
{
    private bool isAnimating;
    private float targetProgress;
    private double lastUpdateTime;
    private DroidekaRig animatedRig;

    private void OnDisable()
    {
        StopAnimation();
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        DroidekaRig rig = (DroidekaRig)target;

        EditorGUILayout.Space(15);

        EditorGUILayout.LabelField(
            "Pose Capture",
            EditorStyles.boldLabel
        );

        using (new EditorGUI.DisabledScope(isAnimating))
        {
            if (GUILayout.Button(
                "Capture Deployed Pose",
                GUILayout.Height(30)))
            {
                RecordChanges(rig, "Capture Deployed Pose");
                rig.CaptureDeployedPose();
                SaveChanges(rig);
            }

            EditorGUILayout.LabelField(
                rig.deployedCaptured
                    ? "Deployed pose saved"
                    : "Deployed pose not captured"
            );

            if (GUILayout.Button(
                "Capture Folded Pose",
                GUILayout.Height(30)))
            {
                RecordChanges(rig, "Capture Folded Pose");
                rig.CaptureFoldedPose();
                SaveChanges(rig);
            }

            EditorGUILayout.LabelField(
                rig.foldedCaptured
                    ? "Folded pose saved"
                    : "Folded pose not captured"
            );
        }

        EditorGUILayout.Space(15);

        EditorGUILayout.LabelField(
            "Transformation Preview",
            EditorStyles.boldLabel
        );

        if (!rig.IsReady)
        {
            EditorGUILayout.HelpBox(
                "Capture both poses to enable preview.",
                MessageType.Info
            );
        }

        using (new EditorGUI.DisabledScope(!rig.IsReady))
        {
            EditorGUI.BeginChangeCheck();

            float value = EditorGUILayout.Slider(
                "Progress",
                rig.progress,
                0f,
                1f
            );

            if (EditorGUI.EndChangeCheck())
            {
                StopAnimation();
                Preview(rig, value);
            }

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button(
                "Deploy",
                GUILayout.Height(30)))
            {
                AnimateTo(rig, 0f);
            }

            if (GUILayout.Button(
                "Fold",
                GUILayout.Height(30)))
            {
                AnimateTo(rig, 1f);
            }

            EditorGUILayout.EndHorizontal();

            if (isAnimating)
            {
                if (GUILayout.Button("Stop Animation"))
                    StopAnimation();

                EditorGUILayout.HelpBox(
                    targetProgress > 0.5f
                        ? "Folding..."
                        : "Deploying...",
                    MessageType.Info
                );
            }
        }
    }

    private void AnimateTo(
        DroidekaRig rig,
        float destination)
    {
        // Use the existing runtime animation in Play mode.
        if (Application.isPlaying)
        {
            if (destination > 0.5f)
                rig.Fold();
            else
                rig.Deploy();

            return;
        }

        // Record Undo only once, before animation begins.
        if (!isAnimating)
        {
            RecordChanges(
                rig,
                "Animate Transformation",
                true
            );
        }

        animatedRig = rig;
        targetProgress = destination;
        lastUpdateTime = EditorApplication.timeSinceStartup;

        isAnimating = true;

        // Prevent duplicate subscriptions.
        EditorApplication.update -= UpdateAnimation;
        EditorApplication.update += UpdateAnimation;
    }

    private void UpdateAnimation()
    {
        if (!animatedRig ||
            EditorApplication.isPlayingOrWillChangePlaymode)
        {
            StopAnimation();
            return;
        }

        double currentTime =
            EditorApplication.timeSinceStartup;

        float deltaTime =
            (float)(currentTime - lastUpdateTime);

        lastUpdateTime = currentTime;

        float duration = Mathf.Max(
            0.01f,
            animatedRig.transformationDuration
        );

        float nextProgress = Mathf.MoveTowards(
            animatedRig.progress,
            targetProgress,
            deltaTime / duration
        );

        animatedRig.ApplyPose(nextProgress);

        SceneView.RepaintAll();
        Repaint();

        if (Mathf.Approximately(
            nextProgress,
            targetProgress))
        {
            animatedRig.ApplyPose(targetProgress);
            StopAnimation();
        }
    }

    private void StopAnimation()
    {
        EditorApplication.update -= UpdateAnimation;

        if (isAnimating && animatedRig)
            SaveChanges(animatedRig);

        isAnimating = false;
        animatedRig = null;
    }

    private void Preview(
        DroidekaRig rig,
        float value)
    {
        RecordChanges(
            rig,
            "Preview Transformation"
        );

        rig.ApplyPose(value);
        SaveChanges(rig);

        SceneView.RepaintAll();
    }

    private void RecordChanges(
        DroidekaRig rig,
        string action,
        bool complete = false)
    {
        List<Object> objects = new List<Object>();

        objects.Add(rig);

        if (rig.joints != null)
        {
            foreach (var joint in rig.joints)
            {
                if (joint != null && joint.pivot)
                    objects.Add(joint.pivot);
            }
        }

        if (complete)
        {
            Undo.RegisterCompleteObjectUndo(
                objects.ToArray(),
                action
            );
        }
        else
        {
            Undo.RecordObjects(
                objects.ToArray(),
                action
            );
        }
    }

    private void SaveChanges(DroidekaRig rig)
    {
        EditorUtility.SetDirty(rig);

        PrefabUtility
            .RecordPrefabInstancePropertyModifications(rig);

        if (rig.joints != null)
        {
            foreach (var joint in rig.joints)
            {
                if (joint == null || !joint.pivot)
                    continue;

                EditorUtility.SetDirty(joint.pivot);

                PrefabUtility
                    .RecordPrefabInstancePropertyModifications(
                        joint.pivot
                    );
            }
        }

        if (!Application.isPlaying &&
            rig.gameObject.scene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(
                rig.gameObject.scene
            );
        }
    }

    public override bool RequiresConstantRepaint()
    {
        return isAnimating || Application.isPlaying;
    }
}
