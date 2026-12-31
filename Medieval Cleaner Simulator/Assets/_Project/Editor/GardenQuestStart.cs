using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 의뢰서가 게시판에 붙기 전에 조경 의뢰를 해 볼 수 있게 한다. 메뉴에서 고르면 메인씬을 Play하고 자격을 갖춘 채 바로 출발한다.
// 로비에서 연 저장 파일에는 기록하지 않도록 저장 중인 게임에서는 동작하지 않는다.
[InitializeOnLoad]
internal static class GardenQuestStart
{
    private const string Root = "Tools/Medieval Cleaner/Landscape Quest/";
    private const string License = "LC-02";
    private const string MainScene = "Assets/_Project/Scenes/Main.unity";
    // Play로 넘어가는 동안 고른 의뢰를 기억한다
    private const string Pending = "MedievalCleaner.PendingGardenQuest";
    // 씬의 모든 Start가 끝난 뒤에 출발한다
    private const int StartFrame = 3;
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static GardenQuestStart()
    {
        // 자동 검사는 직접 연 씬에서 시작해야 한다
        if (!Application.isBatchMode)
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }
    }

    // Unity 실행 인수 -executeMethod로 부르면 에디터가 열리자마자 44번 조경 의뢰가 시작된다
    internal static void Launch()
    {
        EditorApplication.delayCall += Roses;
    }

    private static void Begin(string _letterId)
    {
        if (EditorApplication.isPlaying)
        {
            Enter(_letterId);
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }
        EditorSceneManager.OpenScene(MainScene);
        SessionState.SetString(Pending, _letterId);
        EditorApplication.EnterPlaymode();
    }

    private static void OnPlayModeChanged(PlayModeStateChange _state)
    {
        if (_state == PlayModeStateChange.EnteredPlayMode && SessionState.GetString(Pending, "").Length > 0)
        {
            EditorApplication.update += WaitForScene;
        }
    }

    private static void WaitForScene()
    {
        if (EditorApplication.isPlaying && Time.frameCount < StartFrame)
        {
            return;
        }
        EditorApplication.update -= WaitForScene;
        string letterId = SessionState.GetString(Pending, "");
        SessionState.EraseString(Pending);
        if (EditorApplication.isPlaying)
        {
            Enter(letterId);
        }
    }

    [MenuItem(Root + "44 Rose Pots")]
    private static void Roses()
    {
        Begin("44G");
    }

    [MenuItem(Root + "47 Violet Pots")]
    private static void Violets()
    {
        Begin("47G");
    }

    [MenuItem(Root + "48 Falcon Trees")]
    private static void Trees()
    {
        Begin("48G");
    }

    [MenuItem(Root + "56 Balcony Ivy")]
    private static void Ivy()
    {
        Begin("56G");
    }

    [MenuItem(Root + "57 Basil Beds")]
    private static void Basil()
    {
        Begin("57G");
    }

    [MenuItem(Root + "58 Herb Harvest")]
    private static void Herbs()
    {
        Begin("58G");
    }

    [MenuItem(Root + "60 Pier Weeds")]
    private static void Weeds()
    {
        Begin("60G");
    }

    [MenuItem(Root + "70 Tall Grass")]
    private static void Grass()
    {
        Begin("70G");
    }

    [MenuItem(Root + "71 Flower Tubs")]
    private static void Tubs()
    {
        Begin("71G");
    }

    [MenuItem(Root + "44 Rose Pots", true)]
    [MenuItem(Root + "47 Violet Pots", true)]
    [MenuItem(Root + "48 Falcon Trees", true)]
    [MenuItem(Root + "56 Balcony Ivy", true)]
    [MenuItem(Root + "57 Basil Beds", true)]
    [MenuItem(Root + "58 Herb Harvest", true)]
    [MenuItem(Root + "60 Pier Weeds", true)]
    [MenuItem(Root + "70 Tall Grass", true)]
    [MenuItem(Root + "71 Flower Tubs", true)]
    private static bool CanEnter()
    {
        return !EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying && QuestManager.Instance && Object.FindAnyObjectByType<WorkCycle>() && !IsSaving();
    }

    internal static void Enter(string _letterId)
    {
        QuestManager quest = QuestManager.Instance;
        if (IsSaving() || quest.Phase != EQuestPhase.Board)
        {
            Debug.LogWarning("저장 중인 게임이거나 진행 중인 의뢰가 있어 조경 의뢰를 시작하지 않았습니다.");
            return;
        }
        Qualify();
        var open = (IEnumerable<string>)typeof(QuestManager).GetField("openFields", Hidden).GetValue(quest);
        // 첫 의뢰는 목록 맨 앞의 한 장만 열리므로 맨 앞에 둔다
        quest.SetFields(open.Prepend(_letterId).Distinct().ToArray());
        FirstMorning morning = Object.FindAnyObjectByType<FirstMorning>();
        if (morning && morning.enabled)
        {
            morning.SendMessage("Skip");
        }
        ActionResult accepted = quest.Accept(_letterId);
        if (!accepted.Ok)
        {
            Debug.LogError("조경 의뢰를 시작하지 못했습니다: " + string.Join(" / ", accepted.Errors));
            return;
        }
        Debug.Log("조경 의뢰 시험 출발: " + _letterId);
    }

    private static void Qualify()
    {
        UserManager user = UserManager.Instance;
        if (user.HasLicense(License))
        {
            return;
        }
        LicenseDef license = EconomyCatalog.Licenses[License];
        if (!user.OwnsLicense(License))
        {
            EconomyTest.GrantSilver(user, license.SilverPrice);
            user.AddReputation(Mathf.Max(0, license.Level - user.Level));
            StoreManager.Instance.PurchaseLicense(License);
        }
        for (int i = 0; i < license.Steps.Count; i++)
        {
            user.CompleteTrainingStep(License, i);
        }
    }

    private static bool IsSaving()
    {
        return typeof(UserManager).GetField("progressFile", Hidden).GetValue(UserManager.Instance) != null;
    }
}
