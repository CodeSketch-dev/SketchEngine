#if UNITY_EDITOR

using DG.DOTweenEditor;
using UnityEditor;
using UnityEngine;

namespace SketchEngine.Utilities.Animations
{
    [CustomEditor(typeof(AnimationSequence))]
    public class AnimationSequenceInspector : UnityEditor.Editor
    {
        void OnEnable()
        {
            EditorApplication.playModeStateChanged += EditorApplication_PlayModeStateChanged;

#if UNITY_2021_1_OR_NEWER
            UnityEditor.SceneManagement.PrefabStage.prefabSaving += PrefabStage_PrefabSaving;
#else
            UnityEditor.Experimental.SceneManagement.PrefabStage.prefabSaving += PrefabStage_PrefabSaving;
#endif
        }

        void OnDisable()
        {
            EditorApplication.playModeStateChanged -= EditorApplication_PlayModeStateChanged;

#if UNITY_2021_1_OR_NEWER
            UnityEditor.SceneManagement.PrefabStage.prefabSaving -= PrefabStage_PrefabSaving;
#else
            UnityEditor.Experimental.SceneManagement.PrefabStage.prefabSaving -= PrefabStage_PrefabSaving;
#endif

            DOTweenEditorPreview.Stop(true);
        }

        public override void OnInspectorGUI()
        {
            var sequence = (AnimationSequence)target;

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Play", GUILayout.Height(25))) sequence.Play();
                if (GUILayout.Button("Backward", GUILayout.Height(25))) sequence.PlayBackward();
                if (GUILayout.Button("Forward", GUILayout.Height(25))) sequence.PlayFoward();
                if (GUILayout.Button("Stop", GUILayout.Height(25))) sequence.Stop();
                if (GUILayout.Button("Rewind", GUILayout.Height(25))) sequence.Rewind();
                if (GUILayout.Button("Complete", GUILayout.Height(25))) sequence.Complete();
            }

            DrawDefaultInspector();
        }

        void EditorApplication_PlayModeStateChanged(PlayModeStateChange stateChanged)
        {
            DOTweenEditorPreview.Stop(true);
        }

        void PrefabStage_PrefabSaving(GameObject prefab)
        {
            DOTweenEditorPreview.Stop(true);
        }
    }
}

#endif