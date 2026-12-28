using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 라이선스 구매 조건과 장비 판매 규칙, 상인에게서 산 라이선스로 상점 안에서 실습해 자격을 얻는 과정을 확인한다.
public sealed class LicenseShopTests
{
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const string Managers = "Assets/_Project/Prefabs/Managers/EconomyManagers.prefab";
    private const string Manager = "LC-01";
    private const string Gardener = "LC-02";
    private const float Limit = 10f;

    private GameObject root;
    private UserManager user;
    private StoreManager store;

    private void CreateManagers()
    {
        root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Managers));
        user = root.GetComponent<UserManager>();
        store = root.GetComponent<StoreManager>();
        store.StartNewGame();
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null)
        {
            Object.DestroyImmediate(root);
        }
    }

    [Test]
    public void LicenseIsPaidOnceAndNeedsTraining()
    {
        CreateManagers();
        Assert.AreEqual(1, user.Level);
        EconomyTest.GrantSilver(user, 299);
        PurchaseResult poor = store.PurchaseLicense(Manager);
        Assert.AreEqual(EPurchaseFailReason.Silver, poor.Reason);
        Assert.AreEqual(1, poor.Shortfall);
        Assert.IsFalse(user.CompleteTrainingStep(Manager, 0), "사지 않은 라이선스는 실습할 수 없다");

        EconomyTest.GrantSilver(user, 101);
        Assert.IsTrue(store.PurchaseLicense(Manager).Ok);
        Assert.AreEqual(EPurchaseFailReason.Limit, store.PurchaseLicense(Manager).Reason);
        Assert.AreEqual(100, user.Silver);
        Assert.AreEqual(1, store.Ledger.Count);
        Assert.IsFalse(user.HasLicense(Manager), "구매만으로는 자격을 얻지 못한다");

        // 단계의 순서는 자유다
        Assert.IsTrue(user.CompleteTrainingStep(Manager, 2));
        Assert.IsFalse(user.CompleteTrainingStep(Manager, 2));
        Assert.IsFalse(user.CompleteTrainingStep(Manager, 3));
        Assert.IsTrue(user.CompleteTrainingStep(Manager, 0));
        Assert.IsFalse(user.HasLicense(Manager));
        Assert.IsTrue(user.CompleteTrainingStep(Manager, 1));
        Assert.IsTrue(user.HasLicense(Manager));

        store.StartNewGame();
        Assert.IsFalse(user.OwnsLicense(Manager));
        Assert.IsFalse(user.HasLicense(Manager));
    }

    [Test]
    public void UnreadyLicenseIsNotSoldAndLevelIsChecked()
    {
        CreateManagers();
        EconomyTest.GrantSilver(user, 5000);
        user.AddReputation(30);
        foreach (LicenseDef license in EconomyCatalog.LicenseList.Where(_license => !_license.Ready))
        {
            Assert.AreEqual(EPurchaseFailReason.NotReady, store.PurchaseLicense(license.Id).Reason, license.Name);
        }
        Assert.AreEqual(5000, user.Silver);

        SerializedObject settings = new SerializedObject(store);
        SerializedProperty source = settings.FindProperty("licenseData");
        TextAsset open = new TextAsset(((TextAsset)source.objectReferenceValue).text.Replace("\"false\"", "\"true\""));
        source.objectReferenceValue = open;
        settings.ApplyModifiedPropertiesWithoutUndo();
        store.StartNewGame();
        EconomyTest.GrantSilver(user, 5000);
        user.AddReputation(3);
        Assert.AreEqual(EPurchaseFailReason.Level, store.PurchaseLicense(Gardener).Reason, "레벨 4");
        user.AddReputation(1);
        Assert.IsTrue(store.PurchaseLicense(Gardener).Ok, "다른 자격이 없어도 레벨 5면 산다");
        Object.DestroyImmediate(open);
    }

    [Test]
    public void SpecialGearNeedsLicenseAndOwnedGearCanBeSold()
    {
        CreateManagers();
        EconomyTest.GrantSilver(user, 1000);
        CollectionAssert.AreEquivalent(new[] { "RK-01", "GR-01", "SH-01", "HB-01" }, EconomyCatalog.ItemList.Where(_item => store.CheckPurchase(_item.Id).Reason == EPurchaseFailReason.License).Select(_item => _item.Id));
        Assert.IsFalse(store.Purchase("RK-01").Ok);
        Assert.AreEqual(1000, user.Silver);

        Assert.IsFalse(store.CanSell("BR-01"), "기본 지급품은 팔지 않는다");
        Assert.IsFalse(store.Sell("SB-01"), "없는 장비는 팔지 않는다");
        Assert.IsTrue(store.Purchase("SB-01").Ok);
        Assert.IsTrue(store.Sell("SB-01"));
        Assert.AreEqual(1000 - 25 + 12, user.Silver);
        Assert.IsFalse(user.Has("SB-01"));
        Assert.IsFalse(store.Sell("SB-01"));
        Assert.AreEqual(987, store.Ledger.Last().After);
        Assert.IsTrue(store.Purchase("SB-01").Ok, "판 장비는 다시 살 수 있다");
        Assert.IsTrue(store.Purchase("HOME").Ok);
        Assert.IsFalse(store.CanSell("HOME"));
    }

    private static object Call(object _target, string _method, params object[] _arguments)
    {
        return _target.GetType().GetMethod(_method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_target, _arguments);
    }

    private static RectTransform Find(string _name)
    {
        return Object.FindAnyObjectByType<ShopScreen>().GetComponentsInChildren<RectTransform>().Single(_rect => _rect.name == _name);
    }

    private static string TextOf(string _name)
    {
        return Find(_name).GetComponent<Text>().text;
    }

    private static void Click(string _name)
    {
        Canvas.ForceUpdateCanvases();
        RectTransform target = Find(_name);
        PointerEventData pointer = new PointerEventData(EventSystem.current) { position = target.TransformPoint(target.rect.center) };
        List<RaycastResult> hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Assert.IsNotEmpty(hits, _name);
        GameObject clicked = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
        Assert.AreEqual(target.gameObject, clicked, _name + " 버튼이 가려져 있습니다");
        ExecuteEvents.Execute(clicked, pointer, ExecuteEvents.pointerClickHandler);
    }

    private static IEnumerator WaitForControl(FirstPersonPlayer _player)
    {
        for (int i = 0; i < 3; i++)
        {
            yield return null;
        }
        float limit = Time.realtimeSinceStartup + Limit;
        while (!_player.enabled && Time.realtimeSinceStartup < limit)
        {
            yield return null;
        }
        Assert.IsTrue(_player.enabled, "조작이 돌아온다");
        yield return null;
        yield return null;
    }

    private static TrainingCourse Running()
    {
        return Object.FindAnyObjectByType<TrainingCourse>();
    }

    private static void Clean(string _prefix, string _tool)
    {
        foreach (FloorDirt dirt in Running().GetComponentsInChildren<FloorDirt>().Where(_dirt => _dirt.name.StartsWith(_prefix)))
        {
            Call(dirt, "Clean", System.Enum.Parse(typeof(ToolWheel).GetNestedType("ETool", BindingFlags.NonPublic), _tool), 1f);
        }
    }

    // 집에서 간판 없이 연 화면으로 구매하고, 상점 안 실습을 중단했다가 이어서 마친다
    [UnityTest]
    public IEnumerator BuyTrainLeaveResumeAndEarnLicense()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        yield return WaitForControl(player);
        Object.FindAnyObjectByType<FirstMorning>().enabled = false;
        var entrance = Object.FindAnyObjectByType<HomeEntrance>(FindObjectsInactive.Include);
        entrance.gameObject.SetActive(true);
        yield return null;
        yield return null;
        var member = UserManager.Instance;
        var visit = Object.FindAnyObjectByType<ShopVisit>();
        var screen = Object.FindAnyObjectByType<ShopScreen>();
        Assert.IsFalse(screen.IsOpen);
        foreach (NpcTalk npc in Object.FindObjectsByType<NpcTalk>(FindObjectsInactive.Include))
        {
            Assert.IsTrue(npc.KeepsShop, "마을과 실내의 상인 모두 거래한다");
        }
        EconomyTest.GrantSilver(member, 400);

        // 잠긴 장비 → 필요 자격 보기
        visit.Open();
        Assert.IsTrue(screen.IsOpen);
        Assert.IsFalse(player.enabled);
        // 새로 켠 버튼은 한 번 그려진 뒤에 누를 수 있다
        yield return null;
        Click("Card-RK-01");
        Assert.AreEqual("필요 자격 보기", Find("BuyButton").GetComponentInChildren<Text>().text);
        yield return null;
        Click("BuyButton");
        Assert.AreEqual("조경 라이선스", TextOf("DetailName"));
        Assert.IsFalse(Find("BuyButton").GetComponent<Button>().interactable, "실습이 없는 라이선스는 사지 못한다");

        // 확인창에서 취소하면 그대로다
        yield return null;
        Click("Card-LC-01");
        yield return null;
        Click("BuyButton");
        StringAssert.Contains("구매 후 100 은화", TextOf("ConfirmText"));
        yield return null;
        Click("CancelButton");
        Assert.AreEqual(400, member.Silver);
        yield return null;
        Click("BuyButton");
        yield return null;
        Click("ConfirmButton");
        Assert.AreEqual(100, member.Silver);
        Assert.AreEqual("관리인 자격", TextOf("DetailName"));
        Assert.AreEqual("실습 시작", Find("BuyButton").GetComponentInChildren<Text>().text);
        yield return null;
        Click("BuyButton");
        Assert.IsFalse(screen.IsOpen);
        yield return WaitForControl(player);
        yield return WaitForControl(player);

        // 상점 밖에서 골라도 상점 안에서 시작한다
        var data = new SerializedObject(entrance);
        Assert.AreEqual("도구 상점", ((Text)data.FindProperty("placeName").objectReferenceValue).text);
        var training = Object.FindAnyObjectByType<LicenseTraining>();
        var panel = training.transform.Find("Panel");
        Assert.IsTrue(training.Running);
        Assert.IsTrue(panel.gameObject.activeSelf);
        string progress = panel.Find("Progress").GetComponent<Text>().text;
        Assert.AreEqual("먼지  0/5     쓰레기  0/5     얼룩  0/3", progress);
        Clean("Dust", "Broom");
        yield return null;
        Assert.AreEqual(1, member.TrainedSteps(Manager));

        // 상점을 나가면 중단되고, 돌아와 이어하면 마친 단계는 건너뛴다
        Call(entrance, "BeginCrossing", (Transform)data.FindProperty("shopDoor").objectReferenceValue);
        yield return WaitForControl(player);
        Assert.IsFalse(training.Running);
        Assert.IsNull(Running());
        Assert.IsFalse(panel.gameObject.activeSelf);
        visit.OpenLicense(Manager);
        Assert.AreEqual("이어하기", Find("BuyButton").GetComponentInChildren<Text>().text);
        yield return null;
        Click("BuyButton");
        yield return WaitForControl(player);
        yield return WaitForControl(player);
        Assert.IsTrue(training.Running);
        Assert.IsEmpty(Running().GetComponentsInChildren<FloorDirt>().Where(_dirt => _dirt.name.StartsWith("Dust")));
        StringAssert.StartsWith("먼지  5/5", panel.Find("Progress").GetComponent<Text>().text);

        var hands = Object.FindAnyObjectByType<PlayerHands>();
        object bag = typeof(PlayerHands).GetField("bag", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hands);
        HandItem[] litter = Running().GetComponentsInChildren<HandItem>();
        Assert.AreEqual(5, litter.Length);
        for (int i = 0; i < litter.Length; i++)
        {
            Call(bag, "Collect", litter[i], hands.transform);
            while (litter[i].gameObject.activeSelf)
            {
                Call(bag, "Tick");
                yield return null;
            }
        }
        Assert.IsFalse(member.HasLicense(Manager));
        Clean("Stain", "Mop");
        yield return null;
        yield return null;
        Assert.IsTrue(member.HasLicense(Manager));
        Assert.IsFalse(training.Running);
        Assert.AreEqual("관리인 자격을 얻었습니다", panel.Find("Progress").GetComponent<Text>().text);

        // 재교육을 중단해도 자격은 남는다
        visit.OpenLicense(Manager);
        Assert.AreEqual("재교육", Find("BuyButton").GetComponentInChildren<Text>().text);
        yield return null;
        Click("BuyButton");
        yield return WaitForControl(player);
        yield return WaitForControl(player);
        Assert.IsTrue(training.Running);
        StringAssert.StartsWith("먼지  0/5", panel.Find("Progress").GetComponent<Text>().text);
        StoreManager.Instance.StartNewGame();
        Assert.IsFalse(training.Running, "새 게임에서는 실습을 버린다");
        Assert.IsFalse(member.OwnsLicense(Manager));
        yield return new ExitPlayMode();
    }

    // 실습 대상이 가구에 가려지지 않고 모두 상점 바닥에 놓여 있어야 한다
    [Test]
    public void TrainingTargetsLieOnTheOpenShopFloor()
    {
        var roots = EditorSceneManager.OpenScene(Main).GetRootGameObjects();
        var course = roots.SelectMany(_root => _root.GetComponentsInChildren<TrainingCourse>(true)).Single();
        Assert.IsFalse(course.gameObject.activeSelf);
        var steps = new SerializedObject(course).FindProperty("steps");
        CreateManagers();
        Assert.AreEqual(EconomyCatalog.Licenses[Manager].Steps.Count, steps.arraySize);
        course.transform.parent.gameObject.SetActive(true);
        Physics.SyncTransforms();
        var targets = course.GetComponentsInChildren<Component>(true).Where(_part => _part is DirtSurface || _part is HandItem).ToArray();
        Assert.AreEqual(13, targets.Length);
        foreach (Component target in targets)
        {
            Assert.IsFalse(Physics.CheckBox(target.transform.position + Vector3.up, new Vector3(0.3f, 0.9f, 0.3f)), target.name);
        }
    }
}
