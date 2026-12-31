using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 메뉴를 켜 두면 Play를 눌렀을 때 첫 아침과 라이선스 구매를 건너뛰고 고른 직업의 실습에서 시작한다.
// 로비를 거치지 않아 저장 파일을 열지 않으므로 실습 결과는 Play를 멈추면 사라진다.
[InitializeOnLoad]
internal static class LicensePracticeStart
{
    private const string AllMenu = "Tools/Medieval Cleaner/Start With All Practices";
    private const string LandscapeMenu = "Tools/Medieval Cleaner/Start In Landscape Practice";
    private const string WagonMenu = "Tools/Medieval Cleaner/Start In Wagon Practice";
    private const string ForgeMenu = "Tools/Medieval Cleaner/Start In Forge Practice";
    private const string StableMenu = "Tools/Medieval Cleaner/Start In Stable Practice";
    // 시작할 라이선스 ID를 적어 둔다. 꺼 두면 비어 있다
    private const string Setting = "MedievalCleaner.StartInPractice";
    private const string MainScene = "Assets/_Project/Scenes/Main.unity";
    private const string LobbyScene = "Assets/_Project/Scenes/Lobby.unity";
    // 다섯 라이선스를 모두 산 채로 시작한다. 다른 실습은 구역 러그에서 E로 고른다
    private const string All = "ALL";
    private const string Landscape = "LC-02";
    private const string Wagon = "LC-03";
    private const string Forge = "LC-04";
    private const string Stable = "LC-05";

    private const string Launching = "MedievalCleaner.LaunchingPractice";

    // 씬의 모든 Start가 끝난 뒤에 옮긴다
    private const int StartFrame = 3;

    private static string License => EditorUserSettings.GetConfigValue(Setting) ?? "";
    private static bool Enabled => License.Length > 0;

    static LicensePracticeStart()
    {
        // 자동 검사는 직접 연 씬에서 시작해야 한다
        if (Application.isBatchMode)
        {
            return;
        }
        EditorApplication.delayCall += Apply;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        if (SessionState.GetBool(Launching, false))
        {
            EditorApplication.update += PlayWhenReady;
        }
    }

    [MenuItem(AllMenu)]
    private static void ToggleAll()
    {
        Toggle(All);
    }

    [MenuItem(LandscapeMenu)]
    private static void ToggleLandscape()
    {
        Toggle(Landscape);
    }

    [MenuItem(WagonMenu)]
    private static void ToggleWagon()
    {
        Toggle(Wagon);
    }

    [MenuItem(ForgeMenu)]
    private static void ToggleForge()
    {
        Toggle(Forge);
    }

    [MenuItem(StableMenu)]
    private static void ToggleStable()
    {
        Toggle(Stable);
    }

    [MenuItem(AllMenu, true)]
    [MenuItem(LandscapeMenu, true)]
    [MenuItem(WagonMenu, true)]
    [MenuItem(ForgeMenu, true)]
    [MenuItem(StableMenu, true)]
    private static bool ShowState()
    {
        Menu.SetChecked(AllMenu, License == All);
        Menu.SetChecked(LandscapeMenu, License == Landscape);
        Menu.SetChecked(WagonMenu, License == Wagon);
        Menu.SetChecked(ForgeMenu, License == Forge);
        Menu.SetChecked(StableMenu, License == Stable);
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    private static void Toggle(string _license)
    {
        Choose(License == _license ? "" : _license);
    }

    // Unity 실행 인수 -executeMethod로 부르면 에디터가 열리자마자 실습이 시작된다
    internal static void Launch()
    {
        Launch(Landscape);
    }

    internal static void LaunchAll()
    {
        Launch(All);
    }

    internal static void LaunchWagon()
    {
        Launch(Wagon);
    }

    internal static void LaunchForge()
    {
        Launch(Forge);
    }

    internal static void LaunchStable()
    {
        Launch(Stable);
    }

    // 실습부터 시작하기를 끄고 로비에서 전체 게임을 시작한다
    internal static void LaunchGame()
    {
        Launch("");
    }

    private static void Launch(string _license)
    {
        Choose(_license);
        EditorSceneManager.OpenScene(_license.Length > 0 ? MainScene : LobbyScene);
        SessionState.SetBool(Launching, true);
        EditorApplication.update += PlayWhenReady;
    }

    // 여는 도중 스크립트를 다시 컴파일하면 예약이 사라지므로 표시를 남겨 두고, 준비된 뒤에 시작한다
    private static void PlayWhenReady()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            return;
        }
        if (EditorApplication.isPlaying)
        {
            EditorApplication.update -= PlayWhenReady;
            SessionState.SetBool(Launching, false);
            return;
        }
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.EnterPlaymode();
        }
    }

    private static void Choose(string _license)
    {
        EditorUserSettings.SetConfigValue(Setting, _license);
        Apply();
    }

    private static void Apply()
    {
        EditorSceneManager.playModeStartScene = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(MainScene) : null;
    }

    private static void OnPlayModeChanged(PlayModeStateChange _state)
    {
        if (_state == PlayModeStateChange.EnteredPlayMode && Enabled)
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
        if (EditorApplication.isPlaying)
        {
            Enter(License);
        }
    }

    internal static void Enter(string _license)
    {
        string first = _license == All ? Landscape : _license;
        foreach (LicenseDef license in EconomyCatalog.Licenses.Values)
        {
            if ((_license == All || license.Id == first) && !Buy(license))
            {
                return;
            }
        }
        Object.FindAnyObjectByType<FirstMorning>().SendMessage("Skip");
        Object.FindAnyObjectByType<ShopVisit>().SendMessage("StartTraining", first);
    }

    private static bool Buy(LicenseDef _license)
    {
        UserManager user = UserManager.Instance;
        EconomyTest.GrantSilver(user, _license.SilverPrice);
        user.AddReputation(Mathf.Max(0, _license.Level - user.Level));
        PurchaseResult bought = StoreManager.Instance.PurchaseLicense(_license.Id);
        if (!bought.Ok)
        {
            Debug.LogError("실습을 시작하지 못했습니다: " + bought.Reason);
        }
        return bought.Ok;
    }
}
