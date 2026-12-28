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
        Assert.AreNotEqual("", panel.Find("Hint").GetComponent<Text>().text, "처음 쓰는 도구를 안내한다");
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
        Click("Tab-라이선스");
        yield return null;
        GameObject badge = Find("Card-LC-02").Find("New").gameObject;
        Assert.IsTrue(badge.activeSelf, "새로 살 수 있는 라이선스를 표시한다");
        Click("Card-LC-02");
        yield return null;
        Click("Tab-라이선스");
        Assert.IsFalse(badge.activeSelf, "상세 화면을 열면 표시가 사라진다");
        Assert.IsTrue(StoreManager.Instance.PurchaseLicense(Gardener).Ok);
        visit.OpenLicense(Gardener);
        yield return null;
        Click("BuyButton");
        yield return WaitForControl(player);
        yield return WaitForControl(player);
        Assert.AreEqual("조경 실습장", PlaceName(entrance));
        Assert.IsTrue(training.Running);
        var progress = training.transform.Find("Panel/Progress").GetComponent<Text>();
        Assert.AreEqual("잡초  0/10     잔디  0%     가지  0/9     모종  0/3", progress.text);

        // 서서 조준하면 다른 것에 가리지 않는다
        Physics.SyncTransforms();
        GardenTarget[] all = Running().GetComponentsInChildren<GardenTarget>();
        foreach (GardenTarget target in all)
        {
            Vector3 center = target.GetComponent<Collider>().bounds.center;
            Vector3 eye = new Vector3(center.x, Running().transform.position.y + 1.6f, center.z - 1f);
            Assert.IsTrue(Physics.Raycast(eye, center - eye, out RaycastHit hit, 2.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide), target.name);
            // 풀 포기는 촘촘해서 앞 포기가 대신 잡혀도 된다
            string wanted = target.name.StartsWith("Grass") ? "Grass" : target.name;
            StringAssert.StartsWith(wanted, hit.collider.name);
        }

        // 남겨 둘 식물은 안내만 하고 진행되지 않는다
        var tools = Object.FindAnyObjectByType<GardenTools>();
        var aimed = typeof(GardenTools).GetField("aimed", BindingFlags.Instance | BindingFlags.NonPublic);
        GardenTarget lavender = FindTarget("Lavender 1");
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

        // 정원 문으로 나가면 상점으로 돌아오고, 이어하면 뽑은 잡초는 없다
        Call(entrance, "BeginCrossing", (Transform)new SerializedObject(entrance).FindProperty("gardenGate").objectReferenceValue);
        yield return WaitForControl(player);
        Assert.AreEqual("도구 상점", PlaceName(entrance));
        Assert.IsFalse(training.Running);
        visit.OpenLicense(Gardener);
        yield return null;
        Click("BuyButton");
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
            GardenTarget spot = FindTarget("Plant spot " + i);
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

    private static GardenTarget FindTarget(string _name)
    {
        return Running().GetComponentsInChildren<GardenTarget>().Single(_target => _target.name == _name);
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
