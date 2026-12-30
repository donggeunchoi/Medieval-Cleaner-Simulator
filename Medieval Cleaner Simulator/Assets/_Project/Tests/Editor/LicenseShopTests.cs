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

// 라이선스 구매 조건과 장비 판매 규칙, 상인에게서 산 라이선스로 야외 길드 훈련장에서 실습해 자격을 얻는 과정을 확인한다.
public sealed class LicenseShopTests
{
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const string Managers = "Assets/_Project/Prefabs/Managers/EconomyManagers.prefab";
    private const string Manager = "LC-01";
    private const string Gardener = "LC-02";
    private const string Wheelwright = "LC-03";
    private const string Blacksmith = "LC-04";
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

    [TestCase(null)]
    [TestCase("")]
    [TestCase("LC-unknown")]
    public void UnknownTrainingCannotModifyProgress(string _license)
    {
        CreateManagers();
        Assert.IsFalse(user.CompleteTrainingStep(_license, 0));
        Assert.IsFalse(user.OwnsLicense(_license));
        Assert.IsFalse(user.IsStepTrained(_license, 0));
        Assert.AreEqual(0, user.TrainedSteps(_license));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("unknown-id")]
    public void InvalidCatalogIdsLeaveBalancesAndLedgerUntouched(string _id)
    {
        CreateManagers();
        int gold = user.Gold;
        int silver = user.Silver;
        int entries = store.Ledger.Count;
        Assert.IsFalse(store.Purchase(_id).Ok);
        Assert.IsFalse(store.PurchaseLicense(_id).Ok);
        Assert.IsFalse(store.Sell(_id));
        Assert.AreEqual(gold, user.Gold);
        Assert.AreEqual(silver, user.Silver);
        Assert.AreEqual(entries, store.Ledger.Count);
    }

    [Test]
    public void InvalidTrainingDoesNotTeachControls()
    {
        CreateManagers();
        var record = typeof(UserManager).GetMethod("RecordTraining", BindingFlags.Instance | BindingFlags.NonPublic);
        record.Invoke(user, new object[] { Manager, 0, "unowned-control" });
        Assert.IsFalse(user.KnowsControl("unowned-control"));
        Assert.IsFalse(user.HasLicense(Manager));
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

    private static IEnumerator Click(string _name)
    {
        RectTransform target = Find(_name);
        PointerEventData pointer = new PointerEventData(EventSystem.current);
        List<RaycastResult> hits = new List<RaycastResult>();
        // 화면이 처음 그려질 때만 잠시 기다린다. 다른 버튼이 가렸다면 바로 실패한다.
        float limit = Time.realtimeSinceStartup + 1f;
        while (true)
        {
            Canvas.ForceUpdateCanvases();
            pointer.position = target.TransformPoint(target.rect.center);
            EventSystem.current.RaycastAll(pointer, hits);
            if (hits.Count > 0 || Time.realtimeSinceStartup >= limit)
            {
                break;
            }
            yield return null;
        }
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
        yield return Click("Card-RK-01");
        Assert.AreEqual("필요 자격 보기", Find("BuyButton").GetComponentInChildren<Text>().text);
        yield return null;
        yield return Click("BuyButton");
        Assert.AreEqual("조경 라이선스", TextOf("DetailName"));
        Assert.IsFalse(Find("BuyButton").GetComponent<Button>().interactable, "실습이 없는 라이선스는 사지 못한다");

        // 확인창에서 취소하면 그대로다
        yield return null;
        yield return Click("Card-LC-01");
        yield return null;
        yield return Click("BuyButton");
        StringAssert.Contains("구매 후 100 은화", TextOf("ConfirmText"));
        yield return null;
        yield return Click("CancelButton");
        Assert.AreEqual(400, member.Silver);
        yield return null;
        yield return Click("BuyButton");
        yield return null;
        yield return Click("ConfirmButton");
        Assert.AreEqual(100, member.Silver);
        Assert.AreEqual("관리인 자격", TextOf("DetailName"));
        Assert.AreEqual("실습 시작", Find("BuyButton").GetComponentInChildren<Text>().text);
        yield return null;
        yield return Click("BuyButton");
        Assert.IsFalse(screen.IsOpen);
        yield return WaitForControl(player);
        yield return WaitForControl(player);

        // 관리인도 야외 길드 훈련장에서 시작한다
        var data = new SerializedObject(entrance);
        Assert.AreEqual("야외 길드 훈련장", ((Text)data.FindProperty("placeName").objectReferenceValue).text);
        var training = Object.FindAnyObjectByType<LicenseTraining>();
        var panel = training.transform.Find("Panel");
        Assert.IsTrue(training.Running);
        Assert.IsTrue(panel.gameObject.activeSelf);
        Assert.AreNotEqual("", panel.Find("Hint").GetComponent<Text>().text, "처음 쓰는 도구를 안내한다");
        string progress = panel.Find("Progress").GetComponent<Text>().text;
        Assert.AreEqual("먼지  0/5     쓰레기  0/5     얼룩  0/3", progress);
        Clean("Dust", "Broom");
        yield return null;
        Assert.AreEqual(1, member.TrainedSteps(Manager));

        // 훈련장을 나가면 중단되고, 돌아와 이어하면 마친 단계는 건너뛴다
        Call(entrance, "BeginCrossing", ExitOf(entrance));
        yield return WaitForControl(player);
        Assert.IsFalse(training.Running);
        Assert.IsNull(Running());
        Assert.IsFalse(panel.gameObject.activeSelf);
        visit.OpenLicense(Manager);
        Assert.AreEqual("이어하기", Find("BuyButton").GetComponentInChildren<Text>().text);
        yield return null;
        yield return Click("BuyButton");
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
        StringAssert.Contains("쓰레기  0/5", panel.Find("Progress").GetComponent<Text>().text, "수거함에 넣어야 센다");
        Call(Running().GetComponentInChildren<LitterBin>(), "Receive", litter.Length);
        yield return null;
        Assert.AreEqual(2, member.TrainedSteps(Manager));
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
        yield return Click("BuyButton");
        yield return WaitForControl(player);
        yield return WaitForControl(player);
        Assert.IsTrue(training.Running);
        StringAssert.StartsWith("먼지  0/5", panel.Find("Progress").GetComponent<Text>().text);
        StoreManager.Instance.StartNewGame();
        Assert.IsFalse(training.Running, "새 게임에서는 실습을 버린다");
        Assert.IsFalse(member.OwnsLicense(Manager));
        yield return new ExitPlayMode();
    }

    [Test]
    public void FiveStationsShareOneOpenYardAndHaveWalkableEntrances()
    {
        var roots = EditorSceneManager.OpenScene(Main).GetRootGameObjects();
        var entrance = roots.SelectMany(_root => _root.GetComponentsInChildren<HomeEntrance>(true)).Single();
        var data = new SerializedObject(entrance);
        var hall = (GameObject)data.FindProperty("hall").objectReferenceValue;
        var stations = data.FindProperty("stations");
        Assert.AreEqual(5, stations.arraySize);
        Assert.IsFalse(hall.activeSelf);
        hall.SetActive(true);
        Physics.SyncTransforms();
        var ids = new HashSet<string>();
        for (int i = 0; i < stations.arraySize; i++)
        {
            var station = stations.GetArrayElementAtIndex(i);
            var source = (TrainingCourse)station.FindPropertyRelative("course").objectReferenceValue;
            var arrival = (Transform)station.FindPropertyRelative("arrival").objectReferenceValue;
            Assert.IsTrue(ids.Add(source.LicenseId));
            Assert.AreEqual(EPlace.GuildHall, source.Place);
            Assert.IsTrue(source.transform.IsChildOf(hall.transform));
            Assert.IsTrue(arrival.IsChildOf(hall.transform));
            Vector3 skyCheck = source.transform.position + Vector3.up * 2.5f;
            Assert.IsFalse(Physics.Raycast(skyCheck, Vector3.up, 15f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore), source.LicenseId + " 실습 구역 위가 막혔습니다");
            Assert.IsFalse(source.gameObject.activeSelf);
            Assert.IsTrue(Physics.Raycast(arrival.position + Vector3.up, Vector3.down, 1.2f));
            Assert.IsFalse(Physics.CheckCapsule(arrival.position + Vector3.up * 0.35f,
                arrival.position + Vector3.up * 1.6f, 0.28f), source.LicenseId);
        }
        CollectionAssert.AreEquivalent(new[] { Manager, Gardener, Wheelwright, Blacksmith, "LC-05" }, ids);
    }

    // 실습 대상이 가구에 가려지지 않고 모두 관리인 구역 바닥에 놓여 있어야 한다
    [Test]
    public void TrainingTargetsLieOnTheOpenHallFloor()
    {
        var roots = EditorSceneManager.OpenScene(Main).GetRootGameObjects();
        var course = roots.SelectMany(_root => _root.GetComponentsInChildren<TrainingCourse>(true)).Single(_course => _course.LicenseId == Manager);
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
        Assert.IsNotNull(course.GetComponentInChildren<LitterBin>(true));
    }

    private static HomeEntrance SkipMorning()
    {
        Object.FindAnyObjectByType<FirstMorning>().enabled = false;
        var entrance = Object.FindAnyObjectByType<HomeEntrance>(FindObjectsInactive.Include);
        entrance.gameObject.SetActive(true);
        return entrance;
    }

    private static string PlaceName(HomeEntrance _entrance)
    {
        return ((Text)new SerializedObject(_entrance).FindProperty("placeName").objectReferenceValue).text;
    }

    private static T Read<T>(object _target, string _property)
    {
        return (T)_target.GetType().GetProperty(_property, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(_target);
    }

    // 요구 레벨에 닿으면 한 번 알리고, 정원에서 네 단계를 마치면 조경 자격을 얻는다
    [UnityTest]
    public IEnumerator LandscapingIsTrainedInTheGarden()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        yield return WaitForControl(player);
        var entrance = SkipMorning();
        yield return null;
        yield return null;
        var member = UserManager.Instance;
        var training = Object.FindAnyObjectByType<LicenseTraining>();
        var notice = training.transform.Find("Notice").gameObject;
        EconomyTest.GrantSilver(member, 600);
        member.AddReputation(3);
        Assert.IsFalse(notice.activeSelf, "레벨 4");
        member.AddReputation(1);
        Assert.IsTrue(notice.activeSelf);
        Assert.AreEqual("레벨 5 · 조경 라이선스를 살 수 있습니다", notice.GetComponentInChildren<Text>().text);
        notice.SetActive(false);
        member.AddReputation(1);
        Assert.IsFalse(notice.activeSelf, "같은 라이선스는 다시 알리지 않는다");

        var visit = Object.FindAnyObjectByType<ShopVisit>();
        visit.Open();
        yield return null;
        yield return Click("Tab-라이선스");
        yield return null;
        GameObject badge = Find("Card-LC-02").Find("New").gameObject;
        Assert.IsTrue(badge.activeSelf, "새로 살 수 있는 라이선스를 표시한다");
        yield return Click("Card-LC-02");
        yield return null;
        yield return Click("Tab-라이선스");
        Assert.IsFalse(badge.activeSelf, "상세 화면을 열면 표시가 사라진다");
        Assert.IsTrue(StoreManager.Instance.PurchaseLicense(Gardener).Ok);
        visit.OpenLicense(Gardener);
        yield return null;
        yield return Click("BuyButton");
        yield return WaitForControl(player);
        yield return WaitForControl(player);
        Assert.AreEqual("야외 길드 훈련장", PlaceName(entrance));
        Assert.IsTrue(training.Running);
        var progress = training.transform.Find("Panel/Progress").GetComponent<Text>();
        Assert.AreEqual("잡초  0/10     잔디  0%     가지  0/9     모종  0/3", progress.text);

        AssertOutlinesAreDrawable();
        // 서서 조준하면 다른 것에 가리지 않는다
        Physics.SyncTransforms();
        PracticeTarget[] all = Running().GetComponentsInChildren<PracticeTarget>();
        foreach (PracticeTarget target in all)
        {
            Vector3 center = target.GetComponent<Collider>().bounds.center;
            Vector3 eye = new Vector3(center.x, Running().transform.position.y + 1.6f, center.z - 1f);
            Assert.IsTrue(Physics.Raycast(eye, center - eye, out RaycastHit hit, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide), target.name);
            // 풀 포기는 촘촘해서 앞 포기가 대신 잡혀도 된다
            string wanted = target.name.StartsWith("Grass") ? "Grass" : target.name;
            StringAssert.StartsWith(wanted, hit.collider.name);
        }

        // 남겨 둘 식물은 안내만 하고 진행되지 않는다
        var tools = Object.FindAnyObjectByType<PracticeTools>();
        var aimed = typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic);
        PracticeTarget lavender = FindTarget("Lavender 1");
        tools.enabled = false;
        aimed.SetValue(tools, lavender);
        Call(tools, "Work", true, 5f);
        StringAssert.Contains("남겨 둡니다", Read<string>(tools, "Message"));
        Assert.IsTrue(lavender.GetComponentInChildren<Renderer>().enabled);

        for (int i = 1; i <= 10; i++)
        {
            aimed.SetValue(tools, FindTarget("Weed " + i));
            Call(tools, "Work", true, 5f);
        }
        yield return null;
        StringAssert.StartsWith("잡초  10/10", progress.text);
        Assert.AreEqual(1, member.TrainedSteps(Gardener));

        // 훈련장 문으로 나가면 상점으로 돌아오고, 이어하면 뽑은 잡초는 없다
        Call(entrance, "BeginCrossing", ExitOf(entrance));
        yield return WaitForControl(player);
        Assert.AreEqual("도구 상점", PlaceName(entrance));
        Assert.IsFalse(training.Running);
        visit.OpenLicense(Gardener);
        yield return null;
        yield return Click("BuyButton");
        yield return WaitForControl(player);
        yield return WaitForControl(player);
        Assert.IsTrue(training.Running);
        StringAssert.StartsWith("잡초  10/10", progress.text);
        Assert.IsTrue(Read<bool>(FindTarget("Weed 1"), "IsDone"));

        // 낫은 주변도 함께 베고, 90%를 넘으면 단계를 마친다
        tools.enabled = false;
        aimed.SetValue(tools, FindTarget("Grass 17"));
        Call(tools, "Work", true, 5f);
        int cut = Enumerable.Range(1, 42).Count(_index => Read<bool>(FindTarget("Grass " + _index), "IsDone"));
        Assert.Greater(cut, 1);
        for (int i = 1; i <= 42 && member.TrainedSteps(Gardener) < 2; i++)
        {
            if (!Read<bool>(FindTarget("Grass " + i), "IsDone"))
            {
                Call(FindTarget("Grass " + i), "CompleteWork");
            }
        }
        Assert.AreEqual(2, member.TrainedSteps(Gardener));
        Assert.IsTrue(Enumerable.Range(1, 42).Any(_index => !Read<bool>(FindTarget("Grass " + _index), "IsDone")), "조금 남아도 마친다");
        for (int i = 1; i <= 9; i++)
        {
            aimed.SetValue(tools, FindTarget("Twig " + i));
            Call(tools, "Work", true, 5f);
        }
        Assert.AreEqual(3, member.TrainedSteps(Gardener));

        // 모종은 심고 물을 줘야 한다
        for (int i = 1; i <= 3; i++)
        {
            PracticeTarget spot = FindTarget("Plant spot " + i);
            aimed.SetValue(tools, spot);
            Call(tools, "Work", true, 5f);
            Assert.IsFalse(Read<bool>(spot, "IsDone"), "물을 주기 전");
            Assert.IsFalse(member.HasLicense(Gardener));
            Call(tools, "Work", true, 5f);
        }
        Assert.IsTrue(member.HasLicense(Gardener));
        yield return null;
        yield return null;
        Assert.IsFalse(training.Running);
        Assert.AreEqual("조경 자격을 얻었습니다", progress.text);
        Assert.IsTrue(StoreManager.Instance.Purchase("RK-01").Ok, "조경 장비를 살 수 있다");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SwitchStationsInsideHallWithoutLosingProgress()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        yield return WaitForControl(player);
        var entrance = SkipMorning();
        yield return null;
        yield return null;
        var member = UserManager.Instance;
        EconomyTest.GrantSilver(member, 3800);
        member.AddReputation(19);
        foreach (string id in new[] { Manager, Gardener, Wheelwright, Blacksmith, "LC-05" })
        {
            Assert.IsTrue(StoreManager.Instance.PurchaseLicense(id).Ok, id);
        }

        Object.FindAnyObjectByType<ShopVisit>().OpenLicense(Manager);
        yield return null;
        yield return Click("BuyButton");
        yield return WaitForControl(player);
        yield return WaitForControl(player);
        Clean("Dust", "Broom");
        yield return null;
        Assert.AreEqual(1, member.TrainedSteps(Manager));

        var data = new SerializedObject(entrance);
        var body = (CharacterController)data.FindProperty("body").objectReferenceValue;
        var stations = data.FindProperty("stations");
        foreach (int i in new[] { 1, 2, 3, 4, 0 })
        {
            var entry = stations.GetArrayElementAtIndex(i);
            var arrival = (Transform)entry.FindPropertyRelative("arrival").objectReferenceValue;
            var target = (TrainingCourse)entry.FindPropertyRelative("course").objectReferenceValue;
            body.enabled = false;
            body.transform.SetPositionAndRotation(arrival.position, arrival.rotation);
            body.enabled = true;
            Assert.AreSame(arrival, Call(entrance, "AimedExit"));
            Call(entrance, "BeginCrossing", arrival);
            yield return null;
            yield return Click("BuyButton");
            yield return WaitForControl(player);
            yield return WaitForControl(player);
            Assert.AreEqual("야외 길드 훈련장", PlaceName(entrance));
            Assert.AreEqual(target.LicenseId, Running().LicenseId);
            Assert.AreEqual(1, Object.FindObjectsByType<TrainingCourse>(FindObjectsInactive.Exclude).Length);
            Assert.IsNull(Call(entrance, "AimedExit"));
        }
        Assert.AreEqual(1, member.TrainedSteps(Manager));
        Assert.IsFalse(member.HasLicense(Manager));
        yield return new ExitPlayMode();
    }

    // 조준한 대상에 시간을 넉넉히 주어 작업 하나를 마친다
    private static void WorkOn(PracticeTools _tools, string _target)
    {
        typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_tools, FindTarget(_target));
        Call(_tools, "Work", true, 5f);
        Call(_tools, "Work", false, 0f);
    }

    // 플레이어가 설 수 있는 곳에서 가리지 않고 조준할 수 있는지 확인한다
    private static void AssertReachable(string _target, Vector3 _stand, string _group = null)
    {
        Physics.SyncTransforms();
        PracticeTarget target = FindTarget(_target);
        Transform course = Running().transform;
        Vector3 center = target.GetComponent<Collider>().bounds.center;
        Vector3 eye = course.TransformPoint(new Vector3(_stand.x, 1.6f, _stand.z));
        Assert.IsFalse(Physics.CheckCapsule(eye + Vector3.down * 1.2f, eye, 0.25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), _target + " 앞에 설 자리가 없다");
        Assert.IsTrue(Physics.Raycast(eye, center - eye, out RaycastHit hit, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide), _target);
        // 촘촘한 대상은 같은 무리가 대신 잡혀도 함께 작업된다
        StringAssert.StartsWith(_group ?? _target, hit.collider.name);
    }

    // 조준 테두리는 게임 창에 포커스가 있을 때만 그린다. 배치 검사에서도 오류가 드러나도록 대상마다 직접 그려 본다
    private static void AssertOutlinesAreDrawable()
    {
        var hands = Object.FindAnyObjectByType<PlayerHands>();
        var camera = hands.GetComponent<Camera>();
        var aimed = typeof(PlayerHands).GetField("mess", BindingFlags.Instance | BindingFlags.NonPublic);
        var parts = typeof(PracticeTarget).GetField("parts", BindingFlags.Instance | BindingFlags.NonPublic);
        var picture = new RenderTexture(64, 64, 24);
        camera.targetTexture = picture;
        foreach (PracticeTarget target in Running().GetComponentsInChildren<PracticeTarget>(true).Where(_target => !Read<bool>(_target, "MustKeep")))
        {
            var renderers = (Renderer[])parts.GetValue(target);
            Assert.IsNotEmpty(renderers, target.name + ": 테두리를 그릴 모습이 없다");
            Assert.Less(Vector3.Distance(renderers[0].bounds.center, target.transform.position), 1.3f, target.name);
            aimed.SetValue(hands, target);
            camera.Render();
        }
        aimed.SetValue(hands, null);
        camera.targetTexture = null;
        Object.Destroy(picture);
    }

    // 순서를 지켜 마차를 고친다. 잘못된 바퀴를 고르면 장착 단계만 처음부터 다시 한다
    [UnityTest]
    public IEnumerator WagonIsRepairedInOrder()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        yield return WaitForControl(player);
        var entrance = SkipMorning();
        yield return null;
        yield return null;
        var member = UserManager.Instance;
        EconomyTest.GrantSilver(member, 800);
        member.AddReputation(8);
        Assert.AreEqual(EPurchaseFailReason.Level, StoreManager.Instance.PurchaseLicense(Wheelwright).Reason, "레벨 9");
        member.AddReputation(1);
        Assert.IsTrue(StoreManager.Instance.PurchaseLicense(Wheelwright).Ok);
        Object.FindAnyObjectByType<ShopVisit>().OpenLicense(Wheelwright);
        yield return null;
        yield return Click("BuyButton");
        yield return WaitForControl(player);
        yield return WaitForControl(player);
        Assert.AreEqual("야외 길드 훈련장", PlaceName(entrance));
        var training = Object.FindAnyObjectByType<LicenseTraining>();
        var progress = training.transform.Find("Panel/Progress").GetComponent<Text>();
        var hint = training.transform.Find("Panel/Hint").GetComponent<Text>();
        var tools = Object.FindAnyObjectByType<PracticeTools>();
        tools.enabled = false;
        Assert.AreEqual("찾기  0/2     세척  0%     분리  0/2     차축  0/1     장착  0/4", progress.text);

        AssertOutlinesAreDrawable();
        // 멀쩡한 부품은 안내만 하고, 뒤 단계의 대상은 아직 조준되지 않는다
        AssertReachable("Front wheel", new Vector3(0.78f, 0f, -2f));
        WorkOn(tools, "Front wheel");
        StringAssert.Contains("멀쩡합니다", Read<string>(tools, "Message"));
        Assert.IsFalse(FindTarget("Mud 1").GetComponent<Collider>().enabled);
        AssertReachable("Find wheel", new Vector3(-0.78f, 0f, -2f));
        AssertReachable("Find board", new Vector3(0.1f, 0f, -1.7f));
        var hands = Object.FindAnyObjectByType<PlayerHands>();
        Transform eyes = hands.transform;
        Vector3 position = eyes.position;
        Quaternion rotation = eyes.rotation;
        eyes.position = Running().transform.TransformPoint(new Vector3(-0.78f, 1.6f, -2.7f));
        PracticeTarget wheel = FindTarget("Find wheel");
        eyes.LookAt(wheel.GetComponent<Collider>().bounds.center);
        Assert.AreSame(wheel, Call(hands, "FindMess"), "2m 밖의 실습 대상도 테두리를 표시한다");
        eyes.SetPositionAndRotation(position, rotation);
        WorkOn(tools, "Find wheel");
        WorkOn(tools, "Find board");
        Assert.AreEqual(1, member.TrainedSteps(Wheelwright));

        // 진흙은 90%만 닦으면 된다
        for (int i = 1; i <= 10; i++)
        {
            float side = i <= 6 ? 0f : i <= 8 ? -1f : 1f;
            Vector3 mud = Running().transform.InverseTransformPoint(FindTarget("Mud " + i).transform.position);
            AssertReachable("Mud " + i, side == 0f ? new Vector3(mud.x, 0f, -1.75f) : new Vector3(side * 2.45f, 0f, side > 0f ? -0.95f : mud.z));
        }
        for (int i = 1; i <= 9; i++)
        {
            WorkOn(tools, "Mud " + i);
        }
        Assert.AreEqual(2, member.TrainedSteps(Wheelwright));

        // 받침대 없이는 바퀴를 뺄 수 없다
        AssertReachable("Remove wheel", new Vector3(-0.78f, 0f, -2f));
        WorkOn(tools, "Remove wheel");
        StringAssert.Contains("받침대를 먼저", ReadBlocked("Remove wheel"));
        Assert.IsFalse(Read<bool>(FindTarget("Remove wheel"), "IsDone"));
        AssertReachable("Place jack", new Vector3(-2.1f, 0f, -2.4f));
        WorkOn(tools, "Place jack");
        WorkOn(tools, "Remove wheel");
        Assert.AreEqual(3, member.TrainedSteps(Wheelwright));

        // 차축은 닦고 나서 윤활유를 바른다
        AssertReachable("Axle", new Vector3(-0.78f, 0f, -1.8f));
        WorkOn(tools, "Axle");
        Assert.IsFalse(Read<bool>(FindTarget("Axle"), "IsDone"));
        WorkOn(tools, "Axle");
        Assert.AreEqual(4, member.TrainedSteps(Wheelwright));
        StringAssert.Contains("세척  90%", progress.text);
        training.Begin(Wheelwright);
        tools.enabled = false;
        yield return null;
        StringAssert.Contains("세척  90%", progress.text, "이어하기에서도 세척 비율을 유지한다");

        // 바퀴를 끼운 뒤에도 잘못된 바퀴를 고르면 장착을 처음부터 다시 한다
        AssertReachable("Spare wheel", new Vector3(1.1f, 0f, 2.7f));
        AssertReachable("Small spare", new Vector3(-1.1f, 0f, 2.7f));
        AssertReachable("Warped spare", new Vector3(0f, 0f, 2.7f));
        StringAssert.Contains("맞는 바퀴를 먼저", ReadBlocked("Mount wheel"));
        WorkOn(tools, "Spare wheel");
        WorkOn(tools, "Mount wheel");
        Transform course = Running().transform;
        Assert.IsTrue(course.Find("Mounted wheel").gameObject.activeSelf);
        Assert.IsFalse(course.Find("Chosen wheel").gameObject.activeSelf);
        FieldInfo aimed = typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic);
        aimed.SetValue(tools, FindTarget("Small spare"));
        Call(tools, "Work", true, 0.1f);
        Call(tools, "Work", true, 1f);
        PracticeTarget spare = FindTarget("Spare wheel");
        aimed.SetValue(tools, spare);
        Call(tools, "Work", true, 0.1f);
        Assert.AreEqual(0f, Read<float>(spare, "Progress"), "계속 누르는 동안 재시도 금지");
        aimed.SetValue(tools, null);
        Call(tools, "Work", false, 0f);
        aimed.SetValue(tools, spare);
        Call(tools, "Work", true, 0.1f);
        Assert.Greater(Read<float>(spare, "Progress"), 0f, "허공에서 놓은 뒤 다시 클릭");
        Call(tools, "Work", false, 0f);
        yield return null;
        yield return null;
        StringAssert.Contains("바퀴가 작아", hint.text);
        Assert.IsFalse(course.Find("Mounted wheel").gameObject.activeSelf);
        Assert.IsFalse(course.Find("Chosen wheel").gameObject.activeSelf);
        Assert.IsTrue(course.Find("Spare WheelGood").gameObject.activeSelf, "맞는 바퀴는 걸이로 돌아간다");
        StringAssert.EndsWith("차축  1/1     장착  0/4", progress.text);
        Assert.AreEqual(4, member.TrainedSteps(Wheelwright), "앞 단계는 그대로다");

        WorkOn(tools, "Spare wheel");
        WorkOn(tools, "Mount wheel");
        WorkOn(tools, "Mount wheel");
        StringAssert.Contains("모두 고정한 뒤", ReadBlocked("Check wheel"));
        AssertReachable("Replace board", new Vector3(0.1f, 0f, -1.7f));
        for (int i = 0; i < 3; i++)
        {
            WorkOn(tools, "Replace board");
        }
        Assert.IsFalse(member.HasLicense(Wheelwright));
        AssertReachable("Check wheel", new Vector3(-0.78f, 0f, -2f));
        WorkOn(tools, "Check wheel");
        Assert.IsTrue(member.HasLicense(Wheelwright));
        yield return null;
        yield return null;
        Assert.AreEqual("마차 정비사 자격을 얻었습니다", progress.text);
        AssertExitWorks(entrance);
        yield return WaitForControl(player);
        Assert.AreEqual("도구 상점", PlaceName(entrance));
        yield return new ExitPlayMode();
    }

    private static void SetHeat(HeatedPiece _piece, float _temperature)
    {
        typeof(HeatedPiece).GetProperty("Temperature", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_piece, _temperature);
    }

    // 누르고 있다가 손을 뗀다. 온도를 올리는 작업은 누른 시간만큼 달군다
    private static void HoldAndRelease(PracticeTools _tools, string _target, float _seconds)
    {
        typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_tools, FindTarget(_target));
        Call(_tools, "Work", true, _seconds);
        Call(_tools, "Work", false, 0f);
    }

    // 쇠를 달구고 두드려 고친다. 온도가 맞지 않으면 달구는 일부터 다시 한다
    [UnityTest]
    public IEnumerator IronIsForgedAtTheRightHeat()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        yield return WaitForControl(player);
        var entrance = SkipMorning();
        yield return null;
        yield return null;
        var member = UserManager.Instance;
        EconomyTest.GrantSilver(member, 1000);
        member.AddReputation(14);
        Assert.IsTrue(StoreManager.Instance.PurchaseLicense(Blacksmith).Ok, "다른 자격이 없어도 레벨 15면 산다");
        Object.FindAnyObjectByType<ShopVisit>().OpenLicense(Blacksmith);
        yield return null;
        yield return Click("BuyButton");
        yield return WaitForControl(player);
        yield return WaitForControl(player);
        Assert.AreEqual("야외 길드 훈련장", PlaceName(entrance));
        var training = Object.FindAnyObjectByType<LicenseTraining>();
        var progress = training.transform.Find("Panel/Progress").GetComponent<Text>();
        var hint = training.transform.Find("Panel/Hint").GetComponent<Text>();
        var gauge = training.transform.Find("Heat").gameObject;
        var tools = Object.FindAnyObjectByType<PracticeTools>();
        tools.enabled = false;
        var piece = Running().GetComponent<HeatedPiece>();
        Transform course = Running().transform;
        Assert.AreEqual("찾기  0/2  녹  0%  가열  0/2  단조  0/6  냉각  0/3  연마  0%", progress.text);
        AssertOutlinesAreDrawable();

        AssertReachable("Find crack", new Vector3(-3.4f, 0f, -0.9f));
        AssertReachable("Find rust", new Vector3(-3.4f, 0f, -1.1f));
        WorkOn(tools, "Handle");
        StringAssert.Contains("멀쩡합니다", Read<string>(tools, "Message"));
        WorkOn(tools, "Find crack");
        WorkOn(tools, "Find rust");
        Assert.AreEqual(1, member.TrainedSteps(Blacksmith));

        // 녹은 95%를 없애야 한다
        for (int i = 1; i <= 20; i++)
        {
            AssertReachable("Rust " + i, new Vector3(-3.4f, 0f, -0.9f), "Rust ");
        }
        for (int i = 1; i <= 19; i++)
        {
            Assert.AreEqual(1, member.TrainedSteps(Blacksmith), "95%가 되기 전");
            Call(FindTarget("Rust " + i), "CompleteWork");
        }
        Assert.AreEqual(2, member.TrainedSteps(Blacksmith));

        // 너무 달구면 식은 상태로 돌아가고, 적정 온도에서 손을 떼야 넘어간다
        Assert.IsTrue(gauge.activeSelf);
        StringAssert.Contains("먼저 화로에", ReadBlocked("Heat"));
        AssertReachable("Bench pick", new Vector3(-3.4f, 0f, -0.9f));
        WorkOn(tools, "Bench pick");
        AssertReachable("Heat", new Vector3(-1.7f, 0f, 1f));
        HoldAndRelease(tools, "Heat", 1f);
        Assert.IsTrue(Read<bool>(piece, "IsCold"));
        Assert.IsFalse(Read<bool>(FindTarget("Heat"), "IsDone"), "아직 차갑다");
        HoldAndRelease(tools, "Heat", 10f);
        yield return null;
        yield return null;
        StringAssert.Contains("너무 달궈", hint.text);
        Assert.Less(Read<float>(piece, "Temperature"), 0.05f);
        HoldAndRelease(tools, "Heat", 3.6f);
        Assert.IsTrue(Read<bool>(piece, "IsReady"));
        Assert.AreEqual(3, member.TrainedSteps(Blacksmith));

        // 모루로 옮기기 전과 쇠가 식은 뒤에는 두드릴 수 없다
        StringAssert.Contains("화로에 있습니다", ReadBlocked("Strike 1"));
        AssertReachable("Forge pick", new Vector3(-1.7f, 0f, 1f));
        WorkOn(tools, "Forge pick");
        for (int i = 1; i <= 5; i++)
        {
            AssertReachable("Strike " + i, new Vector3(-1.4f, 0f, -1.1f));
        }
        SetHeat(piece, 0.7f);
        WorkOn(tools, "Strike 1");
        WorkOn(tools, "Strike 2");
        SetHeat(piece, 0.4f);
        StringAssert.Contains("식었습니다", ReadBlocked("Strike 3"));
        WorkOn(tools, "Strike 3");
        Assert.IsFalse(Read<bool>(FindTarget("Strike 3"), "IsDone"));

        // 다시 달구면 앞서 두드린 횟수는 남는다
        AssertReachable("Reheat", new Vector3(-1.7f, 0f, 1f));
        WorkOn(tools, "Reheat");
        Assert.IsTrue(course.Find("Share in the forge").gameObject.activeSelf);
        Assert.IsFalse(course.Find("Share on the anvil").gameObject.activeSelf);
        HoldAndRelease(tools, "Reheat", 1.8f);
        Assert.IsTrue(course.Find("Share on the anvil").gameObject.activeSelf);
        Assert.IsFalse(course.Find("Share in the forge").gameObject.activeSelf);
        Assert.IsTrue(Read<bool>(piece, "IsReady"));
        StringAssert.Contains("단조  3/6", progress.text);
        for (int i = 3; i <= 5; i++)
        {
            WorkOn(tools, "Strike " + i);
        }
        Assert.AreEqual(4, member.TrainedSteps(Blacksmith));

        // 기름, 재, 물 순서로만 식힌다
        StringAssert.Contains("재 속에서", ReadBlocked("Water trough"));
        StringAssert.Contains("기름통", ReadBlocked("Ash box"));
        AssertReachable("Oil bath", new Vector3(2.8f, 0f, 0.9f));
        WorkOn(tools, "Oil bath");
        AssertReachable("Ash box", new Vector3(2.8f, 0f, -0.6f));
        WorkOn(tools, "Ash box");
        AssertReachable("Water trough", new Vector3(2.6f, 0f, -2.6f));
        WorkOn(tools, "Water trough");
        WorkOn(tools, "Water trough");
        Assert.AreEqual(0f, Read<float>(piece, "Temperature"));
        Assert.IsTrue(course.Find("Share on the grindstone").gameObject.activeSelf);
        Assert.AreEqual(5, member.TrainedSteps(Blacksmith));
        Assert.IsFalse(gauge.activeSelf);

        // 완성도 90%에서 마친다
        AssertReachable("Grindstone edge", new Vector3(3.7f, 0f, 1.7f));
        HoldAndRelease(tools, "Grindstone edge", 4f);
        StringAssert.EndsWith("연마  80%", progress.text);
        Assert.IsFalse(member.HasLicense(Blacksmith));
        HoldAndRelease(tools, "Grindstone edge", 0.6f);
        Assert.IsTrue(member.HasLicense(Blacksmith));
        yield return null;
        yield return null;
        Assert.AreEqual("대장장이 자격을 얻었습니다", progress.text);
        Call(entrance, "BeginCrossing", ExitOf(entrance));
        yield return WaitForControl(player);
        Assert.AreEqual("도구 상점", PlaceName(entrance));
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StableTrainingResumesAndGrantsLicenseAfterSevenSteps()
    {
        const string license = "LC-05";
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        yield return WaitForControl(player);
        var entrance = SkipMorning();
        yield return null;
        yield return null;
        var member = UserManager.Instance;
        EconomyTest.GrantSilver(member, 1200);
        member.AddReputation(19);
        Assert.IsTrue(StoreManager.Instance.PurchaseLicense(license).Ok);
        var visit = Object.FindAnyObjectByType<ShopVisit>();
        string[] order = { "AssessFoal", "CalmFoal", "CleanCoat", "GroomCoat", "PickHoof", "FeedFoal", "CallFoal" };
        for (int visitIndex = 0; visitIndex < 2; visitIndex++)
        {
            visit.OpenLicense(license);
            yield return null;
            yield return Click("BuyButton");
            yield return WaitForControl(player);
            yield return WaitForControl(player);
            Assert.AreEqual("야외 길드 훈련장", PlaceName(entrance));
            Assert.AreEqual(EPlace.GuildHall, Running().Place);
            var tools = Object.FindAnyObjectByType<PracticeTools>();
            tools.enabled = false;
            int first = visitIndex == 0 ? 0 : 3;
            int end = visitIndex == 0 ? 3 : order.Length;
            Assert.AreEqual(first, member.TrainedSteps(license));
            for (int i = first; i < end; i++)
            {
                Assert.IsFalse(member.HasLicense(license));
                var current = FindTarget(order[i]);
                Assert.AreSame(current, Running().GetComponentsInChildren<PracticeTarget>()
                    .Single(_target => _target.GetComponent<Collider>().enabled));
                Assert.IsTrue(current.transform.GetChild(0).gameObject.activeInHierarchy);
                AssertReachable(order[i], i == 5 ? new Vector3(1.25f, 0f, -0.4f) : Vector3.zero);
                WorkOn(tools, order[i]);
                Assert.AreEqual(i + 1, member.TrainedSteps(license));
            }
            yield return null;
            yield return null;
            Assert.AreEqual(visitIndex == 1, member.HasLicense(license));
            Call(entrance, "BeginCrossing", ExitOf(entrance));
            yield return WaitForControl(player);
            Assert.AreEqual("도구 상점", PlaceName(entrance));
        }
        yield return new ExitPlayMode();
    }

    private static string ReadBlocked(string _target)
    {
        return Read<string>(FindTarget(_target), "Blocked");
    }

    private static void AssertExitWorks(HomeEntrance _entrance)
    {
        Call(_entrance, "BeginCrossing", ExitOf(_entrance));
    }

    private static Transform ExitOf(HomeEntrance _entrance)
    {
        return (Transform)new SerializedObject(_entrance).FindProperty("hallExit").objectReferenceValue;
    }

    private static PracticeTarget FindTarget(string _name)
    {
        return Running().GetComponentsInChildren<PracticeTarget>().Single(_target => _target.name == _name);
    }

    // 자격이 필요한 의뢰서는 수락 대신 필요한 라이선스를 열고, 자격을 모두 얻으면 수락한다
    [UnityTest]
    public IEnumerator LockedLetterOpensItsLicense()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        yield return WaitForControl(player);
        SkipMorning();
        yield return null;
        yield return null;
        var quest = QuestManager.Instance;
        var member = UserManager.Instance;
        Assert.IsTrue(quest.Letters.All(_letter => _letter.Licenses.Count == 0), "지금 있는 의뢰는 모두 기본 의뢰다");
        QuestLetter letter = quest.Letters.First(_letter => _letter.Id == "13");
        typeof(QuestLetter).GetProperty("Licenses").GetSetMethod(true).Invoke(letter, new object[] { new[] { Manager, Gardener } });
        Assert.AreEqual("관리인 · 조경 자격 필요", quest.CheckAccept("13").Errors.Single());
        Assert.IsFalse(quest.Accept("13").Ok);

        var view = Object.FindAnyObjectByType<VillageInteractionView>();
        Call(view, "OpenLetter");
        var popup = Object.FindAnyObjectByType<QuestDetails>();
        var accept = (Button)new SerializedObject(popup).FindProperty("accept").objectReferenceValue;
        Assert.IsTrue(accept.interactable);
        Assert.AreEqual("필요 자격   [E]", accept.GetComponentInChildren<Text>().text);
        Call(view, "AcceptLetter");
        Assert.IsFalse(popup.gameObject.activeSelf);
        Assert.IsTrue(Object.FindAnyObjectByType<ShopScreen>().IsOpen);
        Assert.AreEqual("관리인 라이선스", TextOf("DetailName"));
        Object.FindAnyObjectByType<ShopScreen>().Close();
        yield return WaitForControl(player);

        EconomyTest.GrantSilver(member, 800);
        member.AddReputation(4);
        foreach (string id in new[] { Manager, Gardener })
        {
            Assert.AreEqual(id, quest.MissingLicense("13"));
            Assert.IsTrue(StoreManager.Instance.PurchaseLicense(id).Ok);
            for (int i = 0; i < EconomyCatalog.Licenses[id].Steps.Count; i++)
            {
                member.CompleteTrainingStep(id, i);
            }
        }
        Assert.IsNull(quest.MissingLicense("13"));
        Assert.IsTrue(quest.Accept("13").Ok);
        yield return new ExitPlayMode();
    }
}
