
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

[CustomEditor(typeof(DroidekaRig))]
public class DroidekaRigEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        DroidekaRig rig = (DroidekaRig)target;

        EditorGUILayout.Space(15);
        EditorGUILayout.LabelField(
            "Pose Capture",
            EditorStyles.boldLabel
        );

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
                Preview(rig, value);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Deploy"))
                Preview(rig, 0f);

            if (GUILayout.Button("Fold"))
                Preview(rig, 1f);

            EditorGUILayout.EndHorizontal();

            if (Application.isPlaying)
            {
                EditorGUILayout.Space(10);

                if (GUILayout.Button("Animate Transformation"))
                    rig.Toggle();
            }
        }
    }

    private void Preview(DroidekaRig rig, float value)
    {
        RecordChanges(rig, "Preview Transformation");
        rig.ApplyPose(value);
        SaveChanges(rig);

        SceneView.RepaintAll();
    }

    private void RecordChanges(
        DroidekaRig rig,
        string action)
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

        Undo.RecordObjects(objects.ToArray(), action);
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
}
