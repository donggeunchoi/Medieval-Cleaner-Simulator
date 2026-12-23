using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// 단독 실행 시 씬의 Awake 이전에는 게임 Canvas를 그릴 수 없어 에디터 준비 상태를 표시한다.
[InitializeOnLoad]
internal static class FieldPreviewLoading
{
    private const string Pending = "FieldPreviewLoading.Pending";

    static FieldPreviewLoading()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void OnPlayModeChanged(PlayModeStateChange _state)
    {
        if (Application.isBatchMode)
        {
            return;
        }
        if (_state == PlayModeStateChange.ExitingEditMode)
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.name.EndsWith("_Test"))
            {
                return;
            }
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.activeSelf && root.TryGetComponent<FieldPreview>(out _))
                {
                    SessionState.SetBool(Pending, true);
                    EditorUtility.DisplayProgressBar("의뢰 현장 준비", scene.name, 0f);
                    return;
                }
            }
        }
        else if (SessionState.GetBool(Pending, false))
        {
            EditorUtility.ClearProgressBar();
            SessionState.EraseBool(Pending);
        }
    }
}
