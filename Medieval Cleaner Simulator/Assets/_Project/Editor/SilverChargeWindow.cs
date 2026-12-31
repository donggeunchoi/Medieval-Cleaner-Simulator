using UnityEditor;
using UnityEngine;

public sealed class SilverChargeWindow : EditorWindow
{
    private int amount = 1000000000;
    private int targetLevel = 10;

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

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("레벨 올리기", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("현재보다 높은 목표 레벨을 입력하세요. 남은 경험치는 유지됩니다.", MessageType.Info);
        EditorGUILayout.LabelField("현재 레벨", user == null ? "게임 시작 후 확인 가능" : user.Level.ToString("N0"));
        targetLevel = EditorGUILayout.IntField("목표 레벨", targetLevel);
        using (new EditorGUI.DisabledScope(user == null))
        {
            if (GUILayout.Button("레벨 올리기"))
            {
                string error = user.RaiseLevelForEditor(targetLevel);
                EditorUtility.DisplayDialog("레벨 올리기", error ?? $"레벨 변경 완료 · 현재 레벨 {user.Level:N0}", "확인");
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("게임 데이터 초기화", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("Lobby에서 Play한 뒤 초기화하세요. 진행 상황과 음량·언어 설정이 기본값으로 바뀝니다.", MessageType.Warning);
        if (GUILayout.Button("게임 데이터 초기화"))
        {
            Core.Managers.LobbyUIManagers lobby = EditorApplication.isPlaying ? Object.FindFirstObjectByType<Core.Managers.LobbyUIManagers>() : null;
            if (lobby == null)
            {
                EditorUtility.DisplayDialog("게임 데이터 초기화", "Lobby 씬을 열고 Play한 뒤 다시 시도하세요.", "확인");
            }
            else if (EditorUtility.DisplayDialog("게임 데이터 초기화", "진행 상황과 음량·언어 설정을 초기화할까요? 기존 진행은 새 게임 데이터로 덮어쓰입니다.", "초기화", "취소"))
            {
                string error = lobby.ResetGameDataForEditor();
                EditorUtility.DisplayDialog("게임 데이터 초기화", error ?? "게임 진행과 음량·언어 설정을 초기화했습니다.", "확인");
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("가방 확인용 물품", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("귀중품을 종류마다 하나씩 가방에 담습니다. 저장에 남으므로 시험용 진행에서만 사용하세요.", MessageType.Info);
        using (new EditorGUI.DisabledScope(user == null || InventoryManager.Instance == null))
        {
            if (GUILayout.Button("귀중품 담기"))
            {
                int added = 0;
                foreach (ItemDef item in EconomyCatalog.Valuables)
                {
                    added += InventoryManager.Instance.Acquire(item.Id) ? 1 : 0;
                }
                EditorUtility.DisplayDialog("가방 확인용 물품", $"{added}개를 담았습니다.", "확인");
            }
        }
    }

    private void OnInspectorUpdate()
    {
        Repaint();
    }
}
