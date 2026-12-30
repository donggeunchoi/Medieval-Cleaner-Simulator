using UnityEditor;
using UnityEngine;

public sealed class SilverChargeWindow : EditorWindow
{
    private int amount = 1000000000;

    [MenuItem("Tools/Medieval Cleaner/Silver Charge")]
    private static void Open()
    {
        GetWindow<SilverChargeWindow>("Silver Charge");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("은화 충전", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Lobby에서 Play 후 게임을 시작하거나 이어하기를 선택하세요. 충전 금액은 현재 은화에 더해지며 저장됩니다.", MessageType.Info);
        amount = EditorGUILayout.IntField("충전 금액", amount);
        UserManager user = EditorApplication.isPlaying ? UserManager.Instance : null;
        EditorGUILayout.LabelField("현재 은화", user == null ? "게임 시작 후 확인 가능" : user.Silver.ToString("N0"));
        using (new EditorGUI.DisabledScope(user == null))
        {
            if (GUILayout.Button("은화 충전"))
            {
                string error = user.AddSilverForEditor(amount);
                EditorUtility.DisplayDialog("은화 충전", error ?? $"충전 완료 · 현재 은화 {user.Silver:N0}", "확인");
            }
        }
    }

    private void OnInspectorUpdate()
    {
        Repaint();
    }
}
