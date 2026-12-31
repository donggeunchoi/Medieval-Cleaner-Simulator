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
        var gate = (Transform)data.FindProperty("hallArrival").objectReferenceValue;
        Assert.IsTrue(Physics.Raycast(gate.position + Vector3.up, Vector3.down, 1.2f));
        Assert.IsFalse(Physics.CheckCapsule(gate.position + Vector3.up * 0.35f, gate.position + Vector3.up * 1.6f, 0.28f), "정문 도착 지점이 막혔습니다");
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

    // 웃자란 가지는 날이 닫힐 때 흔들리고, 다 자르면 나무 옆 바닥에 떨어진다. 이어할 때는 보이지 않는다
    [UnityTest]
    public IEnumerator OvergrowthFallsToTheGroundWhenCut()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        HomeEntrance entrance = SkipMorning();
        yield return null;
        yield return null;
        var member = UserManager.Instance;
        var training = Object.FindAnyObjectByType<LicenseTraining>();
        EconomyTest.GrantSilver(member, 600);
        member.AddReputation(4);
        Assert.IsTrue(StoreManager.Instance.PurchaseLicense(Gardener).Ok);
        Call(entrance, "EnterTraining", Gardener);
        yield return WaitForControl(player);
        training.Begin(Gardener);
        yield return null;
        var tools = Object.FindAnyObjectByType<PracticeTools>();
        tools.enabled = false;
        var aimed = typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic);
        float ground = Running().transform.position.y;
        for (int i = 1; i <= 9; i++)
        {
            PracticeTarget twig = FindTarget("Twig " + i);
            Transform shape = twig.transform.Find("Overgrowth");
            Vector3 before = shape.position;
            aimed.SetValue(tools, twig);
            Call(tools, "Work", false, 0f);
            Call(tools, "Work", true, 0.3f);
            Assert.IsFalse(Read<bool>(twig, "IsDone"), "한 번에 잘리지 않는다");
            Assert.IsTrue(twig.GetComponent<CutBranch>().enabled, "날이 닫히면 흔들린다");
            yield return null;
            Call(tools, "Work", true, 1f);
            Assert.IsTrue(Read<bool>(twig, "IsDone"));
            yield return WaitForGameTime(1.2f);
            Assert.IsTrue(shape.gameObject.activeInHierarchy, "잘린 가지가 남는다");
            Assert.Less(shape.position.y, ground + 0.2f, twig.name + "가 바닥에 닿는다");
            Assert.Greater(shape.position.y, ground, twig.name + "가 바닥 위에 있다");
            Assert.Less(Vector3.Distance(new Vector3(shape.position.x, 0f, shape.position.z), new Vector3(before.x, 0f, before.z)), 1.2f);
        }
        Assert.IsTrue(member.IsStepTrained(Gardener, 2));
        Assert.IsFalse(member.HasLicense(Gardener));

        training.Begin(Gardener);
        yield return null;
        Assert.IsFalse(FindTarget("Twig 1").transform.Find("Overgrowth").gameObject.activeSelf, "이미 자른 가지는 이어할 때 없다");
        yield return new ExitPlayMode();
    }

    // 잡초는 뽑아 던지고, 풀은 쓰러지고, 모종은 자라난다. 중간에 손을 놓으면 원래 자세로 돌아간다
    [UnityTest]
    public IEnumerator GardenPlantsMoveWhenWorked()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        HomeEntrance entrance = SkipMorning();
        yield return null;
        yield return null;
        var member = UserManager.Instance;
        var training = Object.FindAnyObjectByType<LicenseTraining>();
        EconomyTest.GrantSilver(member, 600);
        member.AddReputation(4);
        Assert.IsTrue(StoreManager.Instance.PurchaseLicense(Gardener).Ok);
        Call(entrance, "EnterTraining", Gardener);
        yield return WaitForControl(player);
        training.Begin(Gardener);
        yield return null;
        var tools = Object.FindAnyObjectByType<PracticeTools>();
        tools.enabled = false;
        var aimed = typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic);

        PracticeTarget weed = FindTarget("Weed 1");
        Transform plant = Read<GameObject>(weed, "Before").transform;
        Vector3 rooted = plant.localPosition;
        aimed.SetValue(tools, weed);
        Call(tools, "Work", true, 0.75f);
        Call(tools, "Work", true, 0.05f);
        Assert.Greater(plant.localPosition.y, rooted.y, "당기면 들린다");
        Call(tools, "Work", false, 0.05f);
        Assert.AreEqual(rooted, plant.localPosition, "손을 놓으면 다시 선다");
        Call(tools, "Work", false, 1f);
        Call(tools, "Work", true, 0.2f);
        Assert.IsTrue(Read<bool>(weed, "IsDone"));
        Assert.IsTrue(plant.gameObject.activeSelf, "뽑은 잡초를 손에 든다");
        var hands = Object.FindAnyObjectByType<PlayerHands>();
        Assert.IsTrue(Read<bool>(hands, "HoldsBag"), "왼손에 보자기를 든다");
        Assert.IsTrue(Read<bool>(hands, "Kneels"), "잡초를 뽑는 동안 앉는다");
        Assert.AreEqual(0, Read<int>(hands, "LitterCount"));
        aimed.SetValue(tools, null);
        Call(tools, "Work", false, 1f);
        yield return WaitForGameTime(0.8f);
        Assert.IsFalse(plant.gameObject.activeSelf, "보자기에 넣은 잡초는 사라진다");
        Assert.IsTrue(Read<bool>(hands, "HoldsBag"), "뽑을 잡초가 남아 있으면 계속 든다");
        Assert.AreEqual(1, Field<int>(Object.FindAnyObjectByType<GardenMotions>(FindObjectsInactive.Include), "bagged"));

        Call(tools, "Work", false, 1f);
        PracticeTarget grass = FindTarget("Grass 17");
        Transform blades = Read<GameObject>(grass, "Before").transform;
        aimed.SetValue(tools, grass);
        Assert.IsFalse(Read<bool>(hands, "Kneels"));
        Call(tools, "Work", true, 1f);
        Assert.IsTrue(Read<bool>(hands, "Kneels"), "낫질하는 동안 앉는다");
        Assert.IsFalse(Read<bool>(hands, "HoldsBag"), "낫을 들면 보자기를 내려놓는다");
        yield return WaitForGameTime(0.35f);
        Assert.IsTrue(blades.gameObject.activeSelf);
        Assert.Greater(Vector3.Angle(blades.up, grass.transform.up), 60f, "벤 풀이 쓰러진다");
        yield return WaitForGameTime(0.5f);
        Assert.IsFalse(blades.gameObject.activeSelf);

        PracticeTarget spot = FindTarget("Plant spot 1");
        Transform planted = Read<GameObject>(spot, "After").transform;
        aimed.SetValue(tools, null);
        Call(tools, "Work", false, 1f);
        Assert.IsFalse(Read<bool>(hands, "Kneels"), "낫을 거두면 일어선다");
        aimed.SetValue(tools, spot);
        Call(tools, "Work", true, 2f);
        PlantBed bed = planted.GetComponent<PlantBed>();
        Transform seedling = Read<Transform>(bed, "Seedling");
        Vector3 rootedAt = seedling.localPosition;
        // 단추를 놓아도 앉아서 모종을 심는 것까지 저절로 마친다
        Call(tools, "Work", false, 0.8f);
        Assert.IsTrue(Read<bool>(hands, "Kneels"), "모종을 심는 동안 앉는다");
        Assert.IsTrue(Read<GameObject>(bed, "Hole").activeSelf, "넣기 전에는 구덩이가 보인다");
        Assert.IsTrue(seedling.gameObject.activeSelf);
        Assert.Greater(seedling.position.y, seedling.parent.TransformPoint(rootedAt).y + 0.05f, "손에 들고 구덩이 위로 가져온다");
        Assert.AreEqual(1, Read<int>(spot, "FinishedWorks"));
        Call(tools, "Work", false, 0.7f);
        Assert.IsFalse(Read<GameObject>(bed, "Hole").activeSelf, "흙으로 덮는다");
        Assert.Less(Vector3.Distance(rootedAt, seedling.localPosition), 0.001f);
        Call(tools, "Work", false, 1f);
        Assert.AreEqual(Vector3.one, Read<Transform>(bed, "Soil").localScale);
        Call(tools, "Work", false, 1f);
        Assert.IsFalse(Read<bool>(hands, "Kneels"), "다 심으면 일어선다");
        Call(tools, "Work", true, 2f);
        Assert.IsTrue(Read<bool>(spot, "IsDone"));
        yield return WaitForGameTime(0.7f);
        Assert.IsFalse(planted.gameObject.activeSelf, "젖은 모습으로 바뀐다");
        yield return new ExitPlayMode();
    }

    // 훈련장은 상점 벽의 표지판으로 오간다
    [UnityTest]
    public IEnumerator ShopSignLeadsToHallAndBack()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        HomeEntrance entrance = SkipMorning();
        yield return null;
        yield return null;
        Call(entrance, "BeginCrossing", DoorOf(entrance, "shopSign"));
        yield return WaitForControl(player);
        Assert.AreEqual("도구 상점", PlaceName(entrance));

        Transform sign = DoorOf(entrance, "hallSign");
        Transform eyes = player.GetComponentInChildren<Camera>().transform;
        Vector3 seat = eyes.localPosition;
        eyes.position = sign.position - sign.forward * 1.6f;
        Assert.IsFalse(Physics.Linecast(eyes.position, sign.position - sign.forward * 0.05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "표지판 앞이 막혀 있지 않다");
        eyes.LookAt(sign.position);
        Assert.AreSame(sign, Call(entrance, "AimedExit"));
        eyes.LookAt(DoorOf(entrance, "shopDoor").position);
        Assert.AreNotSame(sign, Call(entrance, "AimedExit"), "문을 보면 표지판이 잡히지 않는다");
        eyes.localPosition = seat;
        Assert.AreEqual("[E]  길드 훈련장으로 가기", Call(entrance, "PromptFor", sign));
        Call(entrance, "BeginCrossing", sign);
        yield return WaitForControl(player);
        Assert.AreEqual("야외 길드 훈련장", PlaceName(entrance));
        Vector3 arrived = player.transform.position;
        yield return WaitForGameTime(0.5f);
        Assert.Less(Vector3.Distance(player.transform.position, arrived), 0.3f, "바닥 위에 선다");
        eyes.LookAt(ExitOf(entrance).position);
        Assert.AreSame(ExitOf(entrance), Call(entrance, "AimedExit"), "도착 지점에서 정문을 바로 쓸 수 있다");
        Assert.AreEqual("[E]  상점으로 돌아가기", Call(entrance, "PromptFor", ExitOf(entrance)));
        AssertExitWorks(entrance);
        yield return WaitForControl(player);
        Assert.AreEqual("도구 상점", PlaceName(entrance));
        yield return new ExitPlayMode();
    }

    private static Transform DoorOf(HomeEntrance _entrance, string _door)
    {
        return (Transform)new SerializedObject(_entrance).FindProperty(_door).objectReferenceValue;
    }

    [UnityTest]
    public IEnumerator EditorStartsStraightInLandscapePractice()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        var morning = Object.FindAnyObjectByType<FirstMorning>();
        LicensePracticeStart.Enter("LC-02");
        yield return WaitForControl(player);
        Assert.AreEqual(Gardener, Read<string>(Object.FindAnyObjectByType<LicenseTraining>(), "ActiveId"));
        Assert.AreEqual(EPlace.GuildHall, Read<EPlace>(Object.FindAnyObjectByType<HomeEntrance>(), "Place"));
        Assert.IsFalse(morning.enabled);
        Assert.AreEqual(0f, Field<Image>(morning, "fade").color.a, "암전이 남지 않는다");
        Assert.IsFalse(Field<GameObject>(morning, "guide").activeSelf, "첫 아침 안내가 남지 않는다");
        Assert.Greater(Camera.main.transform.position.y - player.transform.position.y, 1.2f, "선 눈높이로 시작한다");
        Assert.IsFalse(Read<bool>(FindTarget("Twig 1"), "IsDone"));
        Assert.IsNull(Field<object>(UserManager.Instance, "progressFile"), "저장 파일을 건드리지 않는다");
        yield return new ExitPlayMode();
    }

    // 편집 모드 검사에서는 WaitForSeconds가 기다리지 않아 게임 시간을 직접 센다
    private static IEnumerator WaitForGameTime(float _seconds)
    {
        float end = Time.time + _seconds;
        while (Time.time < end)
        {
            yield return null;
        }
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

    private static T Field<T>(object _target, string _field)
    {
        return (T)_target.GetType().GetField(_field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_target);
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
        string found = hit.collider.TryGetComponent(out PracticeArea area) ? Read<PracticeTarget>(area, "Ready").name : hit.collider.name;
        StringAssert.StartsWith(_group ?? _target, found);
    }

    // 보이는 모양의 어느 점을 조준해도 그 대상이 잡히는지 확인한다
    private static void AssertWholeShapeReachable(string _target, Vector3 _stand)
    {
        PracticeTarget target = FindTarget(_target);
        MeshFilter shape = target.GetComponentInChildren<MeshFilter>();
        Vector3 eye = Running().transform.TransformPoint(new Vector3(_stand.x, 1.6f, _stand.z));
        foreach (Vector3 vertex in shape.sharedMesh.vertices)
        {
            Vector3 point = shape.transform.TransformPoint(vertex);
            Assert.IsTrue(Physics.Raycast(eye, point - eye, out RaycastHit hit, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide), _target);
            StringAssert.StartsWith("Mud", hit.collider.name, _target + " " + vertex);
        }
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
        FieldInfo aimedField = typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.AreEqual("세척  0/10     찾기  0/2     분리  0/4     차축  0/1     장착  0/14", progress.text);

        AssertOutlinesAreDrawable();
        // 세척이 먼저라 손상 부품과 멀쩡한 부품은 아직 조준되지 않는다
        Assert.IsFalse(FindTarget("Find wheel").GetComponent<Collider>().enabled);
        Assert.IsFalse(FindTarget("Front wheel").GetComponent<Collider>().enabled);
        // 진흙은 보이는 곳 어디를 조준해도 잡히고, 남김없이 닦아야 넘어간다
        for (int i = 1; i <= 10; i++)
        {
            float side = i <= 6 ? 0f : i <= 8 ? -1f : 1f;
            Vector3 mud = Running().transform.InverseTransformPoint(FindTarget("Mud " + i).transform.position);
            Vector3 stand = side == 0f ? new Vector3(mud.x, 0f, -1.75f) : new Vector3(side * 2.45f, 0f, side > 0f ? -0.95f : mud.z);
            AssertReachable("Mud " + i, stand);
            AssertWholeShapeReachable("Mud " + i, stand);
        }
        for (int i = 1; i <= 9; i++)
        {
            WorkOn(tools, "Mud " + i);
        }
        Assert.AreEqual(0, member.TrainedSteps(Wheelwright));
        Assert.IsTrue(FindTarget("Mud 10").GetComponent<Collider>().enabled, "하나가 남아도 반응한다");
        WorkOn(tools, "Mud 10");
        Assert.AreEqual(1, member.TrainedSteps(Wheelwright));

        // 멀쩡한 부품은 안내만 하고, 뒤 단계의 대상은 아직 조준되지 않는다
        AssertReachable("Front wheel", new Vector3(0.78f, 0f, -2f));
        WorkOn(tools, "Front wheel");
        StringAssert.Contains("멀쩡합니다", Read<string>(tools, "Message"));
        Assert.IsFalse(FindTarget("Place jack").GetComponent<Collider>().enabled);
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
        Assert.AreEqual(2, member.TrainedSteps(Wheelwright));

        // 받침대를 괴고 고정핀, 쇠고리, 바퀴 순서로 뺀다
        Transform course = Running().transform;
        AssertReachable("Pull linchpin", new Vector3(-0.78f, 0f, -2f));
        WorkOn(tools, "Pull linchpin");
        StringAssert.Contains("받침대를 먼저", ReadBlocked("Pull linchpin"));
        Assert.IsFalse(Read<bool>(FindTarget("Pull linchpin"), "IsDone"));
        AssertReachable("Place jack", new Vector3(-2.1f, 0f, -2.4f));
        var assembly = Read<object>(hands, "Assembly");
        WorkOn(tools, "Place jack");
        Assert.IsTrue(Read<bool>(assembly, "Active"), "부품을 고르면 시점이 붙는다");
        Assert.AreEqual(0f, Read<float>(FindTarget("Place jack"), "Progress"), "고르는 클릭으로는 작업하지 않는다");
        // 시점이 바퀴 앞에 붙고, 나가면 원래 눈높이로 돌아온다. 배치 검사에는 창 포커스가 없어 입력 쪽을 끄고 돌린다
        player.enabled = false;
        hands.enabled = false;
        Vector3 rest = eyes.localPosition;
        WorkOn(tools, "Place jack");
        Time.captureDeltaTime = 0.04f;
        Transform close = course.Find("Wheel bench/View");
        for (int i = 0; i < 600 && Vector3.Distance(eyes.position, close.position) > 0.02f; i++)
        {
            Call(assembly, "Tick", Vector2.zero, false);
            yield return null;
        }
        Assert.Less(Vector3.Distance(eyes.position, close.position), 0.03f, "가까이 붙는다");
        for (int i = 0; i < 600 && Read<bool>(assembly, "Active"); i++)
        {
            Call(assembly, "Tick", Vector2.zero, true);
            yield return null;
        }
        Time.captureDeltaTime = 0f;
        Assert.IsFalse(Read<bool>(assembly, "Active"));
        Assert.Less(Vector3.Distance(eyes.localPosition, rest), 0.001f, "나가면 원래 시점이다");
        hands.enabled = true;
        player.enabled = true;
        WorkOn(tools, "Place jack");
        WorkOn(tools, "Place jack");
        Transform pin = course.Find("Linchpin");
        Vector3 fitted = pin.position;
        Assemble(tools, "Pull linchpin", "Remove axle ring");
        AssertSettles(pin, course.Find("Assembly marks/Linchpin rest"));
        Assert.Greater(Vector3.Distance(pin.position, fitted), 0.5f);
        Transform broken = course.Find("Broken wheel");
        Vector3 hub = broken.position;
        aimedField.SetValue(tools, FindTarget("Remove wheel"));
        Call(tools, "Work", true, 1.6f);
        Assert.Greater(Vector3.Distance(broken.position, hub), 0.1f, "누른 만큼 빠진다");
        Call(tools, "Work", false, 0f);
        Assert.Greater(Vector3.Distance(broken.position, hub), 0.1f, "손을 놓으면 그 자리에 멈춘다");
        WorkOn(tools, "Remove wheel");
        AssertSettles(broken, course.Find("Assembly marks/Removed wheel"));
        Assert.AreEqual(3, member.TrainedSteps(Wheelwright));

        // 차축은 닦고 나서 윤활유를 바른다
        WorkOn(tools, "Axle");
        Assert.IsFalse(Read<bool>(FindTarget("Axle"), "IsDone"));
        WorkOn(tools, "Axle");
        Assert.AreEqual(4, member.TrainedSteps(Wheelwright));
        StringAssert.Contains("세척  10/10", progress.text);
        training.Begin(Wheelwright);
        tools.enabled = false;
        yield return null;
        StringAssert.Contains("세척  10/10", progress.text, "이어하기에서도 세척을 마친 상태다");

        // 이어하면 뺀 부품은 내려놓은 자리에 있다
        course = Running().transform;
        Assert.Less(Vector3.Distance(course.Find("Broken wheel").position, course.Find("Assembly marks/Removed wheel").position), 0.01f);
        // 새 바퀴는 고르지 않고 바로 끼운다
        Assert.IsTrue(course.Find("Axle greased/New wheel").gameObject.activeInHierarchy);
        Assert.IsFalse(course.Find("Spare wheel").gameObject.activeSelf);
        AssertReachable("Mount wheel", new Vector3(-0.78f, 0f, -2f));
        AssertReachable("Pull board peg 2", new Vector3(-0.3f, 0f, -1.7f));
        StringAssert.Contains("바퀴를 먼저", ReadBlocked("Pull board peg 2"));
        Assemble(tools, "Mount wheel", "Fit axle ring", "Drive linchpin", "Check wheel");
        AssertSettles(course.Find("Linchpin"), course.Find("Linchpin place"));
        AssertSettles(course.Find("Axle greased/New wheel"), course.Find("Mounted wheel"));
        for (int i = 1; i <= 4; i++)
        {
            AssertReachable("Pull board peg " + i, new Vector3(-0.9f + 0.6f * (i - 1), 0f, -1.7f));
            Assemble(tools, "Pull board peg " + i);
        }
        Assemble(tools, "Remove board", "Fit board");
        Assemble(tools, "Drive board peg 1", "Drive board peg 2", "Drive board peg 3");
        Assert.IsFalse(member.HasLicense(Wheelwright));
        Assemble(tools, "Drive board peg 4");
        AssertSettles(course.Find("New board"), course.Find("Board place"));
        AssertSettles(course.Find("Board peg 4"), course.Find("Board peg place 4"));
        Assert.IsFalse(course.Find("Board place").gameObject.activeSelf, "다 끼우면 반투명한 자리가 남지 않는다");
        Assert.IsTrue(member.HasLicense(Wheelwright));
        yield return null;
        yield return null;
        Assert.AreEqual("마차 정비사 자격을 얻었습니다", progress.text);
        // 고친 마차를 남겨 두고, 다시 하면 처음 상태의 새 마차로 바뀐다
        Assert.IsFalse(training.Running);
        Assert.IsTrue(Running().transform == course, "고친 마차가 남는다");
        Assert.IsFalse(Running().GetComponentsInChildren<PracticeTarget>().Any(_target => _target.GetComponent<Collider>().enabled), "마친 뒤에는 반응하는 대상이 없다");
        StringAssert.Contains("[R]", hint.text);
        training.Begin(Wheelwright);
        tools.enabled = false;
        yield return null;
        Assert.AreEqual("세척  0/10     찾기  0/2     분리  0/4     차축  0/1     장착  0/14", progress.text);
        Assert.AreEqual(1, Object.FindObjectsByType<TrainingCourse>(FindObjectsInactive.Exclude).Length);
        Assert.IsTrue(member.HasLicense(Wheelwright), "다시 해도 자격은 그대로다");
        WorkOn(tools, "Mud 1");
        Assert.IsTrue(Read<bool>(FindTarget("Mud 1"), "IsDone"));
        AssertExitWorks(entrance);
        yield return WaitForControl(player);
        Assert.AreEqual("도구 상점", PlaceName(entrance));
        Assert.IsNull(Running());
        yield return new ExitPlayMode();
    }

    // 가까이 붙은 뒤 부품마다 다시 눌러 끝까지 조립한다
    private static void Assemble(PracticeTools _tools, params string[] _parts)
    {
        var assembly = Read<object>(Object.FindAnyObjectByType<PlayerHands>(), "Assembly");
        foreach (string part in _parts)
        {
            if (!Equals(Read<object>(assembly, "Bench"), Read<object>(FindTarget(part), "Bench")))
            {
                Call(assembly, "Restore");
                WorkOn(_tools, part);
            }
            WorkOn(_tools, part);
            Assert.IsTrue(Read<bool>(FindTarget(part), "IsDone"), part);
        }
    }

    // 부품이 마지막에 놓일 자리로 옮겨지는지 끝까지 돌려 본다
    private static void AssertSettles(Transform _piece, Transform _place)
    {
        foreach (AssemblyPart part in Running().GetComponentsInChildren<AssemblyPart>(true).Where(_part => _part.enabled))
        {
            Call(part, "Settle", 1f);
        }
        Assert.Less(Vector3.Distance(_piece.position, _place.position), 0.01f, _piece.name);
    }

    private static string[] RustLeft()
    {
        return Enumerable.Range(1, 20).Select(_i => "Rust " + _i).Where(_name => !Read<bool>(FindTarget(_name), "IsDone")).ToArray();
    }

    // 이번 프레임의 마우스 움직임과 스페이스를 정해 한 번 작업한다
    private static void Drive(PracticeTools _tools, bool _use, Vector2 _hand, bool _tap, float _delta)
    {
        typeof(PracticeTools).GetField("hand", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_tools, _hand);
        typeof(PracticeTools).GetField("tap", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_tools, _tap);
        Call(_tools, "Work", _use, _delta);
        typeof(PracticeTools).GetField("hand", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_tools, Vector2.zero);
        typeof(PracticeTools).GetField("tap", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_tools, false);
    }

    // 솔에서 남은 녹까지 마우스를 움직일 각도
    private static Vector2 TowardRust(PracticeTools _tools, Transform _eyes)
    {
        Vector3 way = _eyes.InverseTransformPoint(FindTarget(RustLeft()[0]).transform.position);
        Vector2 goal = new Vector2(Mathf.Atan2(way.x, way.z), Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude)) * Mathf.Rad2Deg;
        Vector2 now = (Vector2)typeof(PracticeTools).GetField("rubAngle", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_tools);
        return Vector2.ClampMagnitude(goal - now, 3f);
    }

    // 화로 앞 여러 자리에서 숯, 화로 턱, 앞면, 풀무 막대 가운데 어디를 보아도 지금 할 작업이 잡힌다
    private static void AssertForgeAnswers(PracticeTools _tools, string _target)
    {
        Physics.SyncTransforms();
        Transform course = Running().transform;
        Transform eyes = Object.FindAnyObjectByType<PlayerHands>().transform;
        Vector3 position = eyes.position;
        Quaternion rotation = eyes.rotation;
        Vector3 lever = Read<Transform>(Running().GetComponent<ForgeStation>(), "LeverGrip").position;
        Vector3[] points = { course.TransformPoint(new Vector3(-1.7f, 1.6f, 1.95f)), course.TransformPoint(new Vector3(-1.7f, 1.3f, 1.4f)), course.TransformPoint(new Vector3(-1.4f, 0.9f, 1.4f)), lever };
        foreach (float x in new[] { -2.3f, -1.7f, -1.1f })
        {
            foreach (float z in new[] { 0.5f, 0.95f })
            {
                foreach (Vector3 point in points)
                {
                    eyes.position = course.TransformPoint(new Vector3(x, 1.6f, z));
                    eyes.LookAt(point);
                    PracticeTarget found = (PracticeTarget)Call(_tools, "Look", eyes);
                    Assert.AreSame(FindTarget(_target), found, $"{x},{z}에서 {course.InverseTransformPoint(point)}");
                }
            }
        }
        eyes.SetPositionAndRotation(position, rotation);
    }

    private static void Aim(PracticeTools _tools, string _target)
    {
        typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_tools, _target == null ? null : FindTarget(_target));
    }

    // 바늘이 _wait초만큼 움직였을 때 스페이스를 누른다
    private static void Blow(PracticeTools _tools, string _target, float _wait)
    {
        Aim(_tools, _target);
        Drive(_tools, false, Vector2.zero, false, _wait);
        Drive(_tools, false, Vector2.zero, true, 0f);
        Drive(_tools, false, Vector2.zero, false, 0.2f);
    }

    // 담갔다가 다 식은 뒤 꺼낸다
    // 단추를 놓지 않고 다음 통으로 이어 가며, 다 식으면 저절로 꺼내진다
    private static void DipInto(PracticeTools _tools, string _target, Vector3 _stand, bool _released = false)
    {
        Transform eyes = Object.FindAnyObjectByType<PlayerHands>().transform;
        Vector3 position = eyes.position;
        Aim(_tools, _target);
        // 멀면 허공에서 식지 않게 다가오라고만 알린다
        eyes.position = Running().transform.TransformPoint(new Vector3(1.6f, 1.6f, _stand.z));
        Drive(_tools, true, Vector2.zero, false, 0.5f);
        StringAssert.Contains("가까이", Read<string>(_tools, "Message"));
        Drive(_tools, true, new Vector2(0f, -30f), false, 5f);
        Assert.AreEqual(0f, Read<float>(FindTarget(_target), "Progress"), _target);
        // 누른 채 다가가면 바로 담근다
        eyes.position = Running().transform.TransformPoint(new Vector3(_stand.x, 1.6f, _stand.z));
        Drive(_tools, true, Vector2.zero, false, 0.5f);
        Drive(_tools, true, new Vector2(0f, -30f), false, 5f);
        Assert.IsFalse(Read<bool>(FindTarget(_target), "IsDone"), "꺼내야 끝난다");
        Assert.IsTrue(Read<bool>(Object.FindAnyObjectByType<PlayerHands>(), "HoldsView"));
        Drive(_tools, !_released, Vector2.zero, false, 0.5f);
        Assert.IsTrue(Read<bool>(FindTarget(_target), "IsDone"), _target);
        Assert.IsFalse(Read<bool>(Object.FindAnyObjectByType<PlayerHands>(), "HoldsView"));
        eyes.position = position;
    }

    // 누르고 있다가 손을 뗀다
    private static void HoldAndRelease(PracticeTools _tools, string _target, float _seconds)
    {
        typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_tools, FindTarget(_target));
        Call(_tools, "Work", true, _seconds);
        Call(_tools, "Work", false, 0f);
    }

    // 쟁기 날은 언제나 한 곳에만 있다
    private static void AssertHeld(Transform _course, string _place)
    {
        string[] places = { "Share on the bench", "Share in the tongs", "Share in the forge", "Share on the anvil", "Share in the hands" };
        CollectionAssert.AreEqual(new[] { _place }, places.Where(_name => _course.Find(_name).gameObject.activeSelf).ToArray());
    }

    // 녹슨 쟁기 날을 달구고 두드려 고친 뒤 쟁기에 끼운다
    [UnityTest]
    public IEnumerator ShareIsForgedAndFittedToThePlough()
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
        var tools = Object.FindAnyObjectByType<PracticeTools>();
        tools.enabled = false;
        var piece = Running().GetComponent<HeatedPiece>();
        Transform course = Running().transform;
        Assert.AreEqual("녹  0/20  가열  0/3  단조  0/7  냉각  0/4  연마  0%  조립  0/3", progress.text);
        AssertOutlinesAreDrawable();
        // 손에 드는 모형은 머리가 앞, 손잡이가 뒤에 있다
        foreach (string tool in new[] { "Wire brush", "Tongs", "Smith hammer" })
        {
            Transform held = player.GetComponentsInChildren<Transform>(true).Single(_part => _part.name == tool);
            Assert.Less(Quaternion.Angle(Quaternion.identity, held.GetComponentInChildren<MeshFilter>(true).transform.localRotation), 0.1f, tool);
        }

        for (int i = 1; i <= 20; i++)
        {
            AssertReachable("Rust " + i, new Vector3(-3.4f, 0f, -0.9f), "Rust ");
        }

        // 누르고만 있으면 그대로고, 마우스로 문지른 곳만 벗겨진다. 그동안 시점은 멈춘다
        var hands = Object.FindAnyObjectByType<PlayerHands>();
        Transform eyes = hands.transform;
        Vector3 restPosition = eyes.localPosition;
        Quaternion restRotation = eyes.localRotation;
        eyes.position = course.TransformPoint(new Vector3(-3.4f, 1.6f, -0.9f));
        eyes.LookAt(FindTarget("Rust 10").transform);
        Aim(tools, "Rust 10");
        Drive(tools, true, Vector2.zero, false, 0.05f);
        Aim(tools, null);
        for (int i = 0; i < 40; i++)
        {
            Drive(tools, true, Vector2.zero, false, 0.05f);
        }
        Assert.AreEqual(20, RustLeft().Length);
        Assert.IsTrue(Read<bool>(hands, "HoldsView"));
        for (int i = 0; i < 12; i++)
        {
            Drive(tools, true, new Vector2(i % 2 == 0 ? 3f : -3f, 0f), false, 0.05f);
        }
        int left = RustLeft().Length;
        Assert.Less(left, 20);
        Assert.Greater(left, 8, "솔이 닿지 않은 녹은 남는다");
        Drive(tools, false, Vector2.zero, false, 0.05f);
        Drive(tools, false, Vector2.zero, false, 0.05f);
        Assert.IsFalse(Read<bool>(hands, "HoldsView"), "손을 떼면 다시 둘러볼 수 있다");
        Assert.AreEqual(0, member.TrainedSteps(Blacksmith));
        // 남은 녹 쪽으로 솔을 옮기며 문지르면 모두 벗겨진다
        Aim(tools, RustLeft()[0]);
        Drive(tools, true, Vector2.zero, false, 0.05f);
        for (int i = 0; i < 80 && RustLeft().Length > 0; i++)
        {
            Drive(tools, true, TowardRust(tools, eyes) + new Vector2(i % 2 == 0 ? 2f : -2f, 0f), false, 0.05f);
        }
        Assert.IsEmpty(RustLeft());
        Assert.AreEqual(1, member.TrainedSteps(Blacksmith));
        Drive(tools, false, Vector2.zero, false, 0.05f);
        Drive(tools, false, Vector2.zero, false, 0.05f);
        eyes.localPosition = restPosition;
        eyes.localRotation = restRotation;

        // 집게로 옮긴 뒤에만 달군다. 손을 놓아도 식지 않고, 풀무질을 다 하면 저절로 넘어간다
        StringAssert.Contains("화로에 먼저", ReadBlocked("Heat"));
        AssertReachable("Bench pick", new Vector3(-3.4f, 0f, -0.9f));
        // 한 번 딸깍하면 손을 떼고 눈을 돌려도 끝까지 집는다
        Aim(tools, "Bench pick");
        Drive(tools, true, Vector2.zero, false, 0.05f);
        Aim(tools, null);
        for (int i = 0; i < 20; i++)
        {
            Drive(tools, false, Vector2.zero, false, 0.05f);
        }
        Assert.IsTrue(Read<bool>(FindTarget("Bench pick"), "IsDone"));
        AssertHeld(course, "Share in the tongs");
        AssertReachable("Forge place", new Vector3(-1.7f, 0f, 0.95f));
        WorkOn(tools, "Forge place");
        AssertHeld(course, "Share in the forge");
        AssertReachable("Heat", new Vector3(-1.7f, 0f, 0.95f));
        AssertForgeAnswers(tools, "Heat");
        // 풀무질하는 동안만 막대를 쥔 손 쪽을 보여 준다
        var worker = Object.FindAnyObjectByType<PlayerHands>();
        // 앞 동작을 마무리하는 동안에는 새 작업을 시작하지 않는다
        Drive(tools, false, Vector2.zero, false, 1f);
        Aim(tools, "Heat");
        Drive(tools, true, Vector2.zero, false, 0.05f);
        Assert.IsTrue(Read<Vector3?>(worker, "Glance").HasValue);
        Drive(tools, false, Vector2.zero, false, 0.05f);
        Assert.IsFalse(Read<Vector3?>(worker, "Glance").HasValue);
        HoldAndRelease(tools, "Heat", 1.5f);
        float warm = Read<float>(piece, "Temperature");
        Assert.Greater(warm, 0.1f);
        yield return null;
        yield return null;
        Assert.AreEqual(warm, Read<float>(piece, "Temperature"), "손을 놓아도 식지 않는다");
        Assert.IsFalse(Read<bool>(FindTarget("Heat"), "IsDone"));
        // 풀무질하던 단추를 누르고 있어도 날까지 집어 버리지 않는다
        Aim(tools, "Heat");
        Drive(tools, true, Vector2.zero, false, 5f);
        Aim(tools, "Forge pick");
        for (int i = 0; i < 30; i++)
        {
            Drive(tools, true, Vector2.zero, false, 0.05f);
        }
        Assert.AreEqual(0f, Read<float>(FindTarget("Forge pick"), "Progress"));
        Drive(tools, false, Vector2.zero, false, 0.05f);
        Assert.AreEqual(2, member.TrainedSteps(Blacksmith));

        // 모루로 옮겨 다섯 번 두드린다
        StringAssert.Contains("화로의 쇠를", ReadBlocked("Anvil place"));
        AssertReachable("Forge pick", new Vector3(-1.7f, 0f, 0.95f));
        AssertForgeAnswers(tools, "Forge pick");
        WorkOn(tools, "Forge pick");
        AssertReachable("Anvil place", new Vector3(-1.4f, 0f, -1.1f));
        WorkOn(tools, "Anvil place");
        AssertHeld(course, "Share on the anvil");
        for (int i = 1; i <= 5; i++)
        {
            AssertReachable("Strike " + i, new Vector3(-1.4f, 0f, -1.1f), "Strike ");
        }
        var shape = course.Find("Share on the anvil").GetComponentInChildren<SkinnedMeshRenderer>();
        Assert.AreEqual(100f, shape.GetBlendShapeWeight(0), 0.1f, "두드리기 전에는 휘어 있다");
        // 박자가 어긋나면 횟수에 들지 않고, 좌클릭으로는 치지 않는다
        Blow(tools, "Strike 1", 0.2f);
        Drive(tools, true, Vector2.zero, false, 0.3f);
        StringAssert.Contains("빗맞았습니다", Read<string>(tools, "Message"));
        Assert.IsFalse(Read<bool>(FindTarget("Strike 1"), "IsDone"));
        // 바늘을 처음으로 되돌린다
        Aim(tools, null);
        Drive(tools, false, Vector2.zero, false, 1f);
        // 맞힐 때마다 칸이 좁아지고, 빗맞은 것으로는 줄지 않는다
        float zone = 1f;
        foreach (int i in new[] { 1, 2, 3, 5 })
        {
            // 초록색에 맞히면 다음 자리까지 한 번에 친다. 주황색에만 들면 하나만 친다
            Blow(tools, "Strike " + i, i == 3 ? 0.6f : 0.66f);
            Assert.AreEqual(i >= 3, Read<bool>(FindTarget("Strike 4"), "IsDone"), "Strike " + i);
            Assert.Less(Read<float>(tools, "BeatZone"), zone);
            zone = Read<float>(tools, "BeatZone");
            Assert.AreEqual(i == 1 ? 0.3f : i == 5 ? 0.14f : zone, zone, 0.001f);
            Assert.IsTrue(Read<bool>(FindTarget("Strike " + i), "IsDone"), "Strike " + i);
        }
        Assert.AreEqual(3, member.TrainedSteps(Blacksmith));
        Time.captureDeltaTime = 0.04f;
        for (int i = 0; i < 60 && shape.GetBlendShapeWeight(0) > 0f; i++)
        {
            yield return null;
        }
        Time.captureDeltaTime = 0f;
        Assert.AreEqual(0f, shape.GetBlendShapeWeight(0), "다섯 번 두드리면 펴진다");

        // 집게로 집은 뒤 기름, 재, 물 순서로만 식힌다
        StringAssert.Contains("모루의 쇠를", ReadBlocked("Oil bath"));
        AssertReachable("Anvil pick", new Vector3(-1.4f, 0f, -1.1f));
        WorkOn(tools, "Anvil pick");
        StringAssert.Contains("재 속에서", ReadBlocked("Water trough"));
        StringAssert.Contains("기름통", ReadBlocked("Ash box"));
        AssertReachable("Oil bath", new Vector3(2.8f, 0f, 0.9f));
        DipInto(tools, "Oil bath", new Vector3(2.8f, 0f, 0.9f));
        AssertReachable("Ash box", new Vector3(2.8f, 0f, -0.6f));
        DipInto(tools, "Ash box", new Vector3(2.8f, 0f, -0.6f));
        AssertHeld(course, "Share in the tongs");
        AssertReachable("Water trough", new Vector3(2.9f, 0f, -2.6f));
        DipInto(tools, "Water trough", new Vector3(2.9f, 0f, -2.6f), true);
        Assert.AreEqual(0f, Read<float>(piece, "Temperature"));
        AssertHeld(course, "Share in the hands");
        Assert.AreEqual(4, member.TrainedSteps(Blacksmith));

        // 완성도 90%에서 넘어간다
        // 숫돌을 누르면 옆으로 다가가고, 그대로 누르고 있으면 갈린다
        AssertReachable("Grindstone edge", new Vector3(1.1f, 0f, -4.9f));
        AssertReachable("Grindstone edge", new Vector3(0.4f, 0f, -4.7f));
        // 담금질을 마친 손이 제자리로 돌아온 뒤에 누른다
        Drive(tools, false, Vector2.zero, false, 1f);
        Aim(tools, "Grindstone edge");
        Drive(tools, true, Vector2.zero, false, 0.05f);
        Assert.IsTrue(Read<bool>(Read<object>(Object.FindAnyObjectByType<PlayerHands>(), "Assembly"), "Active"));
        Drive(tools, true, Vector2.zero, false, 5.6f);
        Drive(tools, false, Vector2.zero, false, 0f);
        StringAssert.Contains("연마  80%", progress.text);
        Assert.AreEqual(4, member.TrainedSteps(Blacksmith));
        HoldAndRelease(tools, "Grindstone edge", 0.8f);
        Assert.AreEqual(5, member.TrainedSteps(Blacksmith));

        // 다 갈면 원래 자리로 돌아온다
        Call(Read<object>(Object.FindAnyObjectByType<PlayerHands>(), "Assembly"), "Restore");
        // 날을 끼운 뒤에만 못을 박고, 못까지 박아야 자격을 얻는다
        StringAssert.Contains("날을 먼저", ReadBlocked("Drive nail 1"));
        AssertReachable("Fit share", new Vector3(-0.8f, 0f, -4.1f));
        WorkOn(tools, "Fit share");
        Assert.AreEqual(0f, Read<float>(FindTarget("Fit share"), "Progress"), "고르는 클릭으로는 작업하지 않는다");
        WorkOn(tools, "Fit share");
        Assert.IsTrue(Read<bool>(FindTarget("Fit share"), "IsDone"));
        yield return null;
        yield return null;
        var assembly = Read<object>(Object.FindAnyObjectByType<PlayerHands>(), "Assembly");
        for (int i = 1; i <= 2; i++)
        {
            Assert.IsFalse(member.HasLicense(Blacksmith));
            AssertReachable("Drive nail " + i, new Vector3(-0.9f, 0f, -4.1f));
            if (!Read<bool>(assembly, "Active"))
            {
                WorkOn(tools, "Drive nail " + i);
            }
            WorkOn(tools, "Drive nail " + i);
        }
        Assert.IsTrue(member.HasLicense(Blacksmith));
        AssertSettles(course.Find("Plough/Fitted share"), course.Find("Plough/Share seat"));
        // 마치면 완성된 쟁기를 비춘다. 배치 모드는 커서를 잠그지 못해 다음 프레임에 시점이 풀리므로 바로 확인한다
        Call(Object.FindAnyObjectByType<LicenseTraining>(), "Finish");
        Assert.IsTrue(Read<bool>(assembly, "Active"));
        Assert.AreEqual("Finished view", Read<AssemblyBench>(assembly, "Bench").name);
        yield return null;
        yield return null;
        Assert.AreEqual("대장장이 자격을 얻었습니다", progress.text);
        Call(entrance, "BeginCrossing", ExitOf(entrance));
        yield return WaitForControl(player);
        Assert.AreEqual("도구 상점", PlaceName(entrance));
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StableTrainingResumesAndGrantsLicenseAfterSixSteps()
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
        string[][] order =
        {
            new[] { "CalmFoal" },
            Enumerable.Range(1, 8).Select(_i => "CleanCoat " + _i).ToArray(),
            Enumerable.Range(1, 4).Select(_i => "GroomCoat " + _i).ToArray(),
            Enumerable.Range(1, 4).Select(_i => "PickHoof " + _i).ToArray(),
            new[] { "LiftHay", "FeedFoal", "LiftBucket", "PourBucket" },
            new[] { "HoldFoal", "CallFoal" }
        };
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
                if (i == 0)
                {
                    AssertPenIsOpen();
                    yield return StartleFoal(player);
                }
                foreach (string name in order[i])
                {
                    if (name == "HoldFoal")
                    {
                        yield return WaitForFoalToEat();
                    }
                    // 뼈에 붙은 대상이 이번 자세로 옮겨진 뒤에 본다
                    yield return null;
                    Assert.AreEqual("", ReadBlocked(name), name);
                    List<Vector3> stands = AssertStandExists(name);
                    if (name.StartsWith("CleanCoat") || name.StartsWith("GroomCoat"))
                    {
                        AssertToolStaysOutside(tools, name, stands);
                    }
                    if (name.StartsWith("PickHoof"))
                    {
                        yield return ScrapeHoof(tools, name);
                    }
                    else if (name == "HoldFoal" || name == "CallFoal")
                    {
                        AssertCommandNeedsNoAim(tools, name);
                        WorkOn(tools, name);
                    }
                    else if (name == "LiftBucket" || name == "LiftHay")
                    {
                        LiftAtOnce(tools, name);
                    }
                    else if (name == "PourBucket")
                    {
                        PourVisibly(tools, name, stands[0]);
                    }
                    else
                    {
                        WorkOn(tools, name);
                    }
                    Assert.IsTrue(Read<bool>(FindTarget(name), "IsDone"), name);
                }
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

    // 앞쪽 울타리를 열어 두어 우리 안으로 걸어 들어갈 수 있다
    private static void AssertPenIsOpen()
    {
        Physics.SyncTransforms();
        Transform course = Running().transform;
        Vector3 from = course.TransformPoint(new Vector3(0.6f, 0.5f, -0.8f));
        Vector3 to = course.TransformPoint(new Vector3(-1.5f, 0.5f, -0.8f));
        Vector3 way = to - from;
        Assert.IsFalse(Physics.CapsuleCast(from, from + Vector3.up * 1.1f, 0.3f, way.normalized, out RaycastHit hit, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), hit.collider == null ? "" : hit.collider.name);
    }

    // 뛰어들면 놀라서 쓰다듬을 수 없고, 가만히 기다리면 다시 가라앉는다
    private static IEnumerator StartleFoal(FirstPersonPlayer _player)
    {
        Time.captureDeltaTime = 0.05f;
        _player.enabled = false;
        Transform course = Running().transform;
        _player.transform.position = course.TransformPoint(new Vector3(1.4f, 0.1f, -0.8f));
        yield return null;
        yield return null;
        Assert.AreEqual("", ReadBlocked("CalmFoal"));
        for (int i = 0; i < 6; i++)
        {
            _player.transform.position += course.TransformVector(new Vector3(-0.4f, 0f, 0f));
            yield return null;
        }
        StringAssert.Contains("천천히", ReadBlocked("CalmFoal"));
        for (int i = 0; i < 50; i++)
        {
            yield return null;
        }
        Assert.AreEqual("", ReadBlocked("CalmFoal"));
        _player.enabled = true;
        Time.captureDeltaTime = 0f;
    }

    // 먹이를 주면 여물통까지 걸어가 다 먹은 뒤에야 명령을 듣는다
    private static IEnumerator WaitForFoalToEat()
    {
        Time.captureDeltaTime = 0.05f;
        var foal = Object.FindAnyObjectByType<StableFoal>();
        Vector3 pen = foal.transform.position;
        yield return null;
        StringAssert.Contains("먹는 중", ReadBlocked("HoldFoal"));
        for (int i = 0; i < 600 && ReadBlocked("HoldFoal").Length > 0; i++)
        {
            yield return null;
        }
        Assert.Greater(Vector3.Distance(foal.transform.position, pen), 4f, "여물통까지 걸어간다");
        Time.captureDeltaTime = 0f;
    }

    // 걸어 다닐 수 있는 곳 가운데 한 군데 이상에서 대상이 가려지지 않고 조준된다
    private static List<Vector3> AssertStandExists(string _target)
    {
        Physics.SyncTransforms();
        Transform course = Running().transform;
        Collider target = FindTarget(_target).GetComponent<Collider>();
        var stands = new List<Vector3>();
        for (float x = -4f; x <= 4.4f; x += 0.2f)
        {
            for (float z = -2.6f; z <= 4f; z += 0.2f)
            {
                Vector3 eye = course.TransformPoint(new Vector3(x, 1.6f, z));
                bool standing = !Physics.CheckCapsule(eye + Vector3.down * 1.2f, eye, 0.28f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (standing && Physics.Raycast(eye, target.bounds.center - eye, out RaycastHit hit, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider == target)
                {
                    stands.Add(eye);
                }
            }
        }
        Assert.Greater(stands.Count, 3, _target + "을(를) 조준할 자리가 없다");
        return stands;
    }

    // 가장 가까이 붙어 서도 도구가 망아지 몸을 뚫지 않는다
    private static void AssertToolStaysOutside(PracticeTools _tools, string _target, List<Vector3> _stands)
    {
        Transform eyes = Object.FindAnyObjectByType<PlayerHands>().transform;
        var clearance = eyes.GetComponent<HeldItemClearance>();
        Vector3 position = eyes.position;
        Quaternion rotation = eyes.rotation;
        PracticeTarget target = FindTarget(_target);
        Vector3 center = target.GetComponent<Collider>().bounds.center;
        eyes.position = _stands.OrderBy(_stand => Vector3.Distance(_stand, center)).First();
        eyes.LookAt(center);
        typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_tools, target);
        for (int i = 0; i < 12; i++)
        {
            Call(_tools, "Work", true, 0.05f);
        }
        Call(Object.FindAnyObjectByType<FirstPersonArms>(), "LateUpdate");
        Call(clearance, "LateUpdate");
        MeshRenderer[] shown = eyes.GetComponentsInChildren<MeshRenderer>();
        Assert.IsNotEmpty(shown, _target);
        foreach (MeshRenderer part in shown)
        {
            Vector3 way = part.bounds.center - eyes.position;
            bool blocked = Physics.Raycast(eyes.position, way, out RaycastHit hit, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Assert.IsFalse(blocked, _target + ": " + part.name + "이(가) " + (blocked ? hit.collider.name : "") + "을(를) 뚫는다");
        }
        Call(clearance, "Restore");
        Call(_tools, "Work", false, 0f);
        eyes.SetPositionAndRotation(position, rotation);
    }

    // 망아지의 어디를 보든, 둘레 어느 쪽에 서든 명령할 수 있다. 부를 때만 조금 떨어져야 한다
    private static void AssertCommandNeedsNoAim(PracticeTools _tools, string _target)
    {
        PracticeTarget target = FindTarget(_target);
        Transform eyes = Object.FindAnyObjectByType<PlayerHands>().transform;
        Transform foal = Object.FindAnyObjectByType<StableFoal>().transform;
        Pose before = new Pose(eyes.position, eyes.rotation);
        MethodInfo next = typeof(PracticeTools).GetMethod("NextCommand", BindingFlags.Instance | BindingFlags.NonPublic);
        for (int angle = 0; angle < 360; angle += 45)
        {
            foreach (float far in new[] { 1.5f, 3f, 5f })
            {
                eyes.position = foal.position + Quaternion.Euler(0f, angle, 0f) * Vector3.forward * far + Vector3.up * 1.6f;
                foreach (float height in new[] { 0f, 1f, 2f })
                {
                    foreach (float along in new[] { -0.6f, 0f, 0.8f })
                    {
                        eyes.LookAt(foal.position + foal.forward * along + Vector3.up * height);
                        if (far > 2f || along == 0f)
                        {
                            Assert.AreSame(target, next.Invoke(_tools, new object[] { eyes }), $"{_target} {angle} {far} {height} {along}");
                        }
                    }
                }
                eyes.rotation = Quaternion.LookRotation(eyes.position - foal.position);
                Assert.IsNull(next.Invoke(_tools, new object[] { eyes }), "등지면 명령하지 않는다");
            }
        }
        eyes.SetPositionAndRotation(before.position, before.rotation);
    }

    // 걷는 동안 디딘 발은 미끄러지지 않고, 부르면 여물통을 돌아서 사람 앞까지 온다
    [UnityTest]
    public IEnumerator FoalWalksWithoutSlidingAndComesAroundTheTrough()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        LicensePracticeStart.Enter("LC-05");
        yield return WaitForControl(player);
        for (int i = 0; i < 300 && Object.FindAnyObjectByType<TrainingCourse>() == null; i++)
        {
            yield return null;
        }
        yield return WaitForControl(player);
        player.enabled = false;
        Object.FindAnyObjectByType<PlayerHands>().enabled = false;
        Object.FindAnyObjectByType<PracticeTools>().enabled = false;
        Transform course = Running().transform;
        Transform eyes = Object.FindAnyObjectByType<PlayerHands>().transform;
        foreach (PracticeTarget target in course.GetComponentsInChildren<PracticeTarget>())
        {
            if (target.name != "HoldFoal" && target.name != "CallFoal")
            {
                Call(target, "Finish");
            }
        }
        Time.captureDeltaTime = 0.02f;
        Transform foal = Object.FindAnyObjectByType<StableFoal>().transform;
        Transform[] hooves = foal.GetComponentsInChildren<Transform>().Where(_bone => _bone.name == "r_hoof.L" || _bone.name == "r_hoof.R" || _bone.name == "f_toe.L" || _bone.name == "f_hoof.R").ToArray();
        Assert.AreEqual(4, hooves.Length);
        var last = new Vector3[4];
        var planted = new int[4];
        int walked = 0;
        for (int i = 0; i < 400; i++)
        {
            yield return null;
            float x = course.InverseTransformPoint(foal.position).x;
            for (int leg = 0; leg < 4; leg++)
            {
                Vector3 now = hooves[leg].position;
                if (x > -0.5f && x < 1.3f && Vector3.Distance(now, last[leg]) < 0.003f)
                {
                    planted[leg]++;
                }
                last[leg] = now;
            }
            walked += x > -0.5f && x < 1.3f ? 1 : 0;
        }
        Assert.Greater(walked, 60);
        foreach (int count in planted)
        {
            Assert.Greater(count / (float)walked, 0.5f, "디딘 발은 땅에 붙어 있다");
        }

        // 여물통 너머에서 부른다
        eyes.position = course.TransformPoint(new Vector3(4.6f, 1.6f, 0.13f));
        Vector3 middle = FindTarget("FeedFoal").transform.position;
        Call(FindTarget("HoldFoal"), "Finish");
        Call(FindTarget("CallFoal"), "Finish");
        float nearest = float.MaxValue;
        for (int i = 0; i < 900 && foal != null; i++)
        {
            yield return null;
            nearest = Mathf.Min(nearest, Vector2.Distance(new Vector2(foal.position.x, foal.position.z), new Vector2(middle.x, middle.z)));
        }
        Assert.IsTrue(foal != null);
        Vector3 gap = eyes.position - foal.position;
        gap.y = 0f;
        Debug.Log($"FOAL gap {gap.magnitude} nearest {nearest} at {course.InverseTransformPoint(foal.position)}");
        Assert.Less(Vector3.Angle(foal.forward, gap), 5f, "사람을 본다");
        Assert.Less(gap.magnitude, 1.7f, "사람 앞까지 온다");
        Assert.Greater(nearest, 0.6f, "여물통을 뚫고 지나가지 않는다");
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    // 한 번 누르고 바로 떼어도 든다
    private static void LiftAtOnce(PracticeTools _tools, string _target)
    {
        PracticeTarget target = FindTarget(_target);
        typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_tools, target);
        Drive(_tools, false, Vector2.zero, false, 1f);
        Drive(_tools, true, Vector2.zero, false, 0.05f);
        Drive(_tools, false, Vector2.zero, false, 0.1f);
        Drive(_tools, false, Vector2.zero, false, 0.1f);
        Assert.IsTrue(Read<bool>(target, "IsDone"), _target);
        Drive(_tools, false, Vector2.zero, false, 1f);
    }

    // 붓는 동안 양동이에서 여물통까지 물줄기가 이어지고 물이 차오른다
    private static void PourVisibly(PracticeTools _tools, string _target, Vector3 _stand)
    {
        PracticeTarget target = FindTarget(_target);
        Transform eyes = Object.FindAnyObjectByType<PlayerHands>().transform;
        Pose before = new Pose(eyes.position, eyes.rotation);
        eyes.position = _stand;
        eyes.LookAt(target.transform.position);
        MeshRenderer stream = Object.FindAnyObjectByType<WaterStream>().GetComponent<MeshRenderer>();
        Transform water = Read<GameObject>(target, "After").transform;
        float full = water.localPosition.y;
        typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_tools, target);
        Assert.IsFalse(stream.enabled);
        Drive(_tools, true, Vector2.zero, false, 1.2f);
        Drive(_tools, true, Vector2.zero, false, 0.1f);
        Assert.IsTrue(stream.enabled, "물줄기가 보인다");
        // 먼 자리에서 부어도 끝은 여물통의 물에 닿는다
        Bounds landing = water.GetComponentInChildren<Renderer>().bounds;
        landing.Expand(0.05f);
        Vector3 low = new Vector3(target.transform.position.x, stream.bounds.min.y, target.transform.position.z);
        Assert.IsTrue(landing.Contains(low), "여물통의 물에 닿는다");
        Assert.Less(stream.bounds.SqrDistance(low), 0.001f, "여물통의 물에 닿는다");
        float level = water.localPosition.y;
        Assert.IsTrue(water.gameObject.activeSelf);
        Assert.Less(level, full);
        Drive(_tools, true, Vector2.zero, false, 0.6f);
        Drive(_tools, true, Vector2.zero, false, 0.05f);
        Assert.Greater(water.localPosition.y, level, "부을수록 차오른다");
        Drive(_tools, false, Vector2.zero, false, 0.1f);
        Assert.IsFalse(stream.enabled, "손을 놓으면 그친다");
        Drive(_tools, true, Vector2.zero, false, 5f);
        Assert.IsTrue(Read<bool>(target, "IsDone"), _target);
        Assert.IsFalse(stream.enabled);
        Assert.AreEqual(full, water.localPosition.y, 0.001f);
        Drive(_tools, false, Vector2.zero, false, 1f);
        eyes.SetPositionAndRotation(before.position, before.rotation);
    }

    // 누르면 시점이 발 앞에 붙고, 누른 채 마우스로 긁은 자리의 흙과 돌만 떨어진다
    private static IEnumerator ScrapeHoof(PracticeTools _tools, string _target)
    {
        Time.captureDeltaTime = 0.05f;
        PracticeTarget target = FindTarget(_target);
        PlayerHands hands = Object.FindAnyObjectByType<PlayerHands>();
        FirstPersonPlayer player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        bool worked = _tools.enabled;
        // 배치 모드에서는 조작 중이 아니라고 보고 시점을 되돌리므로 직접 움직인다
        hands.enabled = false;
        player.enabled = false;
        _tools.enabled = false;
        Transform eyes = hands.transform;
        Vector3 rest = eyes.localPosition;
        object assembly = Read<object>(hands, "Assembly");
        HoofDirt dirt = Read<GameObject>(target, "Before").GetComponent<HoofDirt>();
        typeof(PracticeTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_tools, target);
        Drive(_tools, false, Vector2.zero, false, 1f);
        Drive(_tools, true, Vector2.zero, false, 0.05f);
        Assert.IsTrue(Read<bool>(assembly, "Active"), _target);
        for (int i = 0; i < 24; i++)
        {
            Call(assembly, "Tick", Vector2.zero, false);
            Drive(_tools, true, Vector2.zero, false, 0.05f);
            yield return null;
        }
        Assert.IsTrue(Read<bool>(assembly, "Arrived"), _target);
        Assert.AreEqual(0f, Read<float>(dirt, "Share"), 0.001f, "움직이지 않으면 긁히지 않는다");
        Vector3 seen = eyes.InverseTransformPoint(dirt.transform.position);
        Assert.Greater(seen.z, 0.2f, _target);
        Assert.Less(new Vector2(seen.x, seen.y).magnitude, 0.05f, _target + " 발바닥이 화면 가운데에 있다");
        Assert.Greater(Vector3.Dot(Read<Vector3>(dirt, "Normal"), -eyes.forward), 0.7f, _target + " 발바닥이 보인다");
        for (int i = 0; i < 6; i++)
        {
            Drive(_tools, false, new Vector2(i % 2 == 0 ? 3f : -3f, 0f), false, 0.05f);
            yield return null;
        }
        Assert.AreEqual(0f, Read<float>(dirt, "Share"), 0.001f, "누르지 않으면 긁히지 않는다");
        // 발바닥을 위에서 아래로 훑는다
        for (int i = 0; i < 300 && !Read<bool>(target, "IsDone"); i++)
        {
            Vector2 goal = new Vector2(12f * Mathf.PingPong(i / 6f, 2f) - 12f, 12f - 24f * Mathf.PingPong(i / 40f, 1f));
            Vector2 now = (Vector2)typeof(StableMotions).GetField("scrapeAt", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Object.FindAnyObjectByType<StableMotions>()) / 0.0043f;
            Call(assembly, "Tick", Vector2.zero, false);
            Drive(_tools, true, goal - now, false, 0.05f);
            yield return null;
        }
        Assert.IsTrue(Read<bool>(target, "IsDone"), _target);
        for (int i = 0; i < 60 && Read<bool>(assembly, "Active"); i++)
        {
            Call(assembly, "Tick", Vector2.zero, false);
            Drive(_tools, true, Vector2.zero, false, 0.05f);
            yield return null;
        }
        Assert.IsFalse(Read<bool>(assembly, "Active"), "다 긁으면 시점이 돌아온다");
        Assert.Less(Vector3.Distance(rest, eyes.localPosition), 0.001f);
        Drive(_tools, false, Vector2.zero, false, 1f);
        hands.enabled = true;
        player.enabled = true;
        _tools.enabled = worked;
        Time.captureDeltaTime = 0f;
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
        Assert.IsTrue(quest.Letters.All(_letter => _letter.Licenses.Count == 0 || _letter.Id != QuestField.MapOf(_letter.Id)), "조경 의뢰 말고는 모두 기본 의뢰다");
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
