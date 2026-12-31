using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml.Linq;
using NUnit.Framework;
using UniRx;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// 가방 12칸의 획득·사용·판매·저장과 I 키로 여는 화면을 확인한다.
public sealed class InventoryTests
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string Managers = "Assets/_Project/Prefabs/Managers/EconomyManagers.prefab";
    private const string Screen = "Assets/_Project/Prefabs/Inventory/InventoryUI.prefab";
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const string Cleaner = "CL-01";
    private const string Ring = "VA-05";
    private const string Coin = "VA-01";
    private const int Capacity = 12;

    private GameObject root;
    private UserManager user;
    private StoreManager store;
    private QuestManager quest;
    private InventoryManager inventory;
    private string directory;

    [TearDown]
    public void TearDown()
    {
        if (Application.isPlaying)
        {
            return;
        }
        Close();
        if (directory != null && Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
        directory = null;
    }

    [UnityTearDown]
    public IEnumerator LeavePlayMode()
    {
        if (Application.isPlaying)
        {
            yield return new ExitPlayMode();
        }
    }

    // ---------- 획득 ----------

    [Test]
    public void ConsumablesStackAndValuablesTakeOneSlotEach()
    {
        Create();
        Assert.IsTrue(inventory.Acquire(Cleaner, 7));
        AssertSlots((0, Cleaner, 5), (1, Cleaner, 2));
        Assert.IsTrue(inventory.Acquire(Ring, 2));
        AssertSlots((0, Cleaner, 5), (1, Cleaner, 2), (2, Ring, 1), (3, Ring, 1));
        Assert.IsTrue(inventory.Acquire(Cleaner, 3));
        AssertSlots((0, Cleaner, 5), (1, Cleaner, 5), (2, Ring, 1), (3, Ring, 1));
        Assert.AreEqual(4, inventory.Used);
        Assert.AreEqual(10, user.CountOf(Cleaner));
    }

    [Test]
    public void FullBagRejectsWithNoticeButStillStacks()
    {
        Create();
        var notices = new List<string>();
        using (inventory.Notices.Subscribe(notices.Add))
        {
            Assert.IsTrue(inventory.Acquire(Cleaner, 3));
            Assert.IsTrue(inventory.Acquire(Ring, Capacity - 1));
            Assert.AreEqual(Capacity, inventory.Used);
            Assert.IsEmpty(notices);
            Assert.IsFalse(inventory.Acquire(Coin));
            CollectionAssert.AreEqual(new[] { "인벤토리 공간이 부족합니다." }, notices);
            Assert.IsTrue(inventory.Acquire(Cleaner, 2), "빈칸이 없어도 겹칠 수 있으면 담는다");
            Assert.IsFalse(inventory.Acquire(Cleaner));
        }
        Assert.AreEqual(5, user.CountOf(Cleaner));
        Assert.AreEqual(Capacity - 1, user.CountOf(Ring));
        Assert.AreEqual(0, user.CountOf(Coin));
    }

    // 여러 개 가운데 일부만 들어가는 일이 없다
    [Test]
    public void AcquiringManyIsAllOrNothing()
    {
        Create();
        Assert.IsTrue(inventory.Acquire(Ring, Capacity - 1));
        Assert.IsFalse(inventory.Acquire(Ring, 2));
        Assert.AreEqual(Capacity - 1, user.CountOf(Ring));
        Assert.IsFalse(inventory.Acquire(Cleaner, 6));
        Assert.AreEqual(0, user.CountOf(Cleaner));
        Assert.IsTrue(inventory.Acquire(Cleaner, 5));
    }

    [TestCase("BR-02")]
    [TestCase("BED")]
    [TestCase("CART")]
    [TestCase("LC-01")]
    [TestCase("unknown")]
    [TestCase(null)]
    public void OtherGoodsCannotEnterTheBag(string _id)
    {
        Create();
        Assert.IsFalse(inventory.Acquire(_id));
        Assert.AreEqual(0, inventory.Used);
        Assert.IsFalse(inventory.Acquire(Cleaner, 0));
        Assert.IsFalse(inventory.Acquire(Cleaner, -1));
    }

    // ---------- 상점과 판매 ----------

    [Test]
    public void PurchaseFillsTheBagAndFullBagKeepsMoney()
    {
        Create();
        SetSilver(100);
        int depot = user.DepotUsed;
        Assert.IsTrue(store.Purchase(Cleaner).Ok);
        AssertSlots((0, Cleaner, 1));
        Assert.AreEqual(90, user.Silver);
        Assert.AreEqual(depot, user.DepotUsed, "소모품은 거점 보관 칸을 쓰지 않는다");
        Assert.IsTrue(store.Sell(Cleaner));
        Assert.IsTrue(inventory.Acquire(Ring, Capacity));
        int silver = user.Silver;
        int rows = store.Ledger.Count;
        PurchaseResult result = store.Purchase(Cleaner);
        Assert.AreEqual(EPurchaseFailReason.Storage, result.Reason);
        Assert.AreEqual("인벤토리 공간이 부족합니다.", result.Message);
        Assert.AreEqual(silver, user.Silver);
        Assert.AreEqual(rows, store.Ledger.Count);
        Assert.IsFalse(store.Purchase(Ring).Ok, "귀중품은 상점에서 살 수 없다");
        Assert.IsTrue(store.Purchase("SB-01").Ok, "장비는 가방이 가득 차도 산다");
    }

    [Test]
    public void ShopPricesAndCleanerLimitAreUnchanged()
    {
        Create();
        SetSilver(100);
        for (int i = 0; i < EconomyConfig.CleanerStack; i++)
        {
            Assert.IsTrue(store.Purchase(Cleaner).Ok);
        }
        Assert.AreEqual(50, user.Silver);
        Assert.AreEqual(EPurchaseFailReason.Limit, store.Purchase(Cleaner).Reason);
        Assert.AreEqual((0, 5), StoreManager.SaleValue(EconomyCatalog.Items[Cleaner]));
        Assert.AreEqual((0, 30), StoreManager.SaleValue(EconomyCatalog.Items["BR-02"]));
        CollectionAssert.IsEmpty(EconomyCatalog.ItemList.Where(_item => _item.Kind == EItemKind.Valuable));
    }

    [Test]
    public void SellingPaysTheShownPriceFromTheChosenSlotOnce()
    {
        Create();
        Assert.IsTrue(inventory.Acquire(Ring));
        Assert.IsTrue(inventory.Acquire(Coin));
        Assert.IsTrue(inventory.Acquire(Ring));
        foreach (ItemDef item in EconomyCatalog.Valuables)
        {
            Assert.AreEqual((item.Price, item.SilverPrice), StoreManager.SaleValue(item));
        }
        int silver = user.Silver;
        Assert.IsTrue(SellSlot(0, Ring));
        AssertSlots((1, Coin, 1), (2, Ring, 1));
        Assert.AreEqual(silver + 500, user.Silver);
        LedgerRow row = store.Ledger.Single();
        Assert.AreEqual((Ring, 500, user.Silver), (row.Item, row.Delta, row.After));
        // 같은 칸을 다시 팔거나 그사이 다른 물품이 된 칸을 팔지 않는다
        Assert.IsFalse(SellSlot(0, Ring));
        Assert.IsFalse(SellSlot(1, Ring));
        Assert.AreEqual(silver + 500, user.Silver);
        Assert.AreEqual(1, store.Ledger.Count);
        Assert.AreEqual(2, inventory.Used);
    }

    [Test]
    public void SaleIsOnlyAvailableAtTheBase()
    {
        Create();
        Assert.IsTrue(inventory.Acquire(Ring));
        Assert.IsTrue(store.CanSell(Ring));
        quest.SetFields(new[] { "13" });
        Assert.IsTrue(quest.Accept("13").Ok);
        Assert.IsTrue(quest.BeginWork());
        Assert.IsFalse(store.CanSell(Ring));
        Assert.IsFalse(SellSlot(0, Ring));
        Assert.AreEqual(1, user.CountOf(Ring));
        Assert.IsEmpty(store.Ledger);
    }

    // ---------- 사용 ----------

    [Test]
    public void UsingTheLastCleanerEmptiesItsSlot()
    {
        Create();
        Assert.IsTrue(inventory.Acquire(Ring));
        Assert.IsTrue(inventory.Acquire(Cleaner, 2));
        quest.SetFields(new[] { "13" });
        Assert.IsTrue(quest.Accept("13").Ok);
        Assert.IsTrue(quest.BeginWork());
        FieldInfo residue = typeof(FloorDirt).GetField("residue", Hidden);
        FloorDirt[] stains = AssetDatabase.FindAssets("Field t:GameObject", new[] { "Assets/_Project/Prefabs/Quest/Resources/QuestFields" })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(_path => _path).Select(AssetDatabase.LoadAssetAtPath<GameObject>)
            .Select(_field => _field.GetComponentsInChildren<FloorDirt>(true).Where(_dirt => residue.GetValue(_dirt).ToString() == "Crust").Take(2).ToArray())
            .First(_found => _found.Length == 2);
        GameObject first = Object.Instantiate(stains[0].gameObject);
        GameObject second = Object.Instantiate(stains[1].gameObject);
        first.SetActive(true);
        second.SetActive(true);
        try
        {
            Assert.IsFalse(UseCleaner(null));
            AssertSlots((0, Ring, 1), (1, Cleaner, 2));
            Assert.IsTrue(UseCleaner(first.GetComponent<FloorDirt>()));
            AssertSlots((0, Ring, 1), (1, Cleaner, 1));
            Assert.IsTrue(UseCleaner(second.GetComponent<FloorDirt>()));
            AssertSlots((0, Ring, 1));
        }
        finally
        {
            Object.DestroyImmediate(first);
            Object.DestroyImmediate(second);
        }
    }

    // ---------- 현장 귀중품 ----------

    // 줍는 순간 가방에 저장되고 의뢰는 계속된다
    [Test]
    public void PickingFindsSavesThemAtOnceAndKeepsWorking()
    {
        Open();
        PrepareFind(5, 2);
        int silver = user.Silver;
        for (int i = 0; i < 2; i++)
        {
            Assert.IsTrue(PickFind(i));
            Assert.IsFalse(PickFind(i), "한 번만 줍는다");
            Assert.AreEqual(i + 1, inventory.Used);
            Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
            Assert.AreEqual(i + 1, XElement.Load(ProgressPath).Element("user").Element("inventory").Elements("slot").Count(), "의뢰를 마치기 전에 저장된다");
        }
        Assert.AreEqual(silver, user.Silver);
        Assert.IsTrue(quest.Settle().Ok);
        Assert.AreEqual(2, inventory.Used, "완료할 때 다시 담지 않는다");
        Assert.AreEqual(silver + Reward13, user.Silver);
        Assert.AreEqual(0, store.Ledger[1].Delta);
        StringAssert.Contains("가방에 보관", store.Ledger[1].Note);
    }

    [Test]
    public void FullBagLeavesTheFindOnTheFloor()
    {
        Create();
        Assert.IsTrue(inventory.Acquire(Ring, Capacity));
        PrepareFind(1, 1);
        var notices = new List<string>();
        using (inventory.Notices.Subscribe(notices.Add))
        {
            Assert.IsFalse(PickFind(0));
        }
        CollectionAssert.AreEqual(new[] { "인벤토리 공간이 부족합니다." }, notices);
        Assert.AreEqual(1, Finds("Waiting"));
        Assert.AreEqual(0, user.CountOf(Coin));
        // 줍지 못해도 두고 마칠 수 있고, 두고 온 것은 장부에 적지 않는다
        Assert.IsTrue(quest.Settle().Ok);
        Assert.AreEqual(1, store.Ledger.Count);
    }

    // 찾은 것만 돌려준다. 못 찾은 것이 있는지는 알려 주지 않는다
    [Test]
    public void ReturningTakesOnlyPickedFindsOutOfTheBag()
    {
        Create();
        Assert.IsTrue(inventory.Acquire(Coin));
        object finds = PrepareFind(5, 2);
        int reputation = user.Reputation;
        Assert.AreEqual(0, Finds("Reputation"));
        Assert.IsTrue(PickFind(0));
        int expected = (int)Finds("Reputation");
        Assert.Greater(expected, 0);
        StringAssert.DoesNotContain("남음", (string)Finds("Choice"));
        finds.GetType().GetProperty("Settlement", Hidden).SetValue(finds, EFindSettlement.Return);
        Assert.IsTrue(quest.Settle().Ok);
        AssertSlots((0, Coin, 1));
        Assert.AreEqual(expected, store.Ledger[1].RepDelta);
        Assert.AreEqual(reputation + expected, user.Reputation);
    }

    // 줍고 포기하거나 게임을 껐다 켜고 다시 받아도 같은 물건이 또 나오지 않는다
    [TestCase(false)]
    [TestCase(true)]
    public void PickedFindDoesNotComeBack(bool _restart)
    {
        Open();
        string letter = quest.Letters.OrderByDescending(_letter => _letter.Level).Select(_letter => _letter.Id).First(_id =>
        {
            quest.SetFields(new[] { _id });
            bool hasFind = quest.Accept(_id).Ok && (int)Finds("Count") > 0;
            if (!hasFind && quest.Current != null)
            {
                Assert.IsTrue(quest.BeginWork());
                typeof(QuestManager).GetMethod("Abandon", Hidden).Invoke(quest, null);
            }
            return hasFind;
        });
        Assert.IsTrue(quest.BeginWork());
        ShowFinds(Current());
        int count = (int)Finds("Waiting");
        for (int i = 0; i < count; i++)
        {
            Assert.IsTrue(PickFind(i));
        }
        if (_restart)
        {
            Open();
            quest.SetFields(new[] { letter });
        }
        else
        {
            typeof(QuestManager).GetMethod("Abandon", Hidden).Invoke(quest, null);
        }
        Assert.AreEqual(count, inventory.Used);
        Assert.IsTrue(quest.Accept(letter).Ok);
        Assert.IsTrue(quest.BeginWork());
        Assert.AreEqual(count, Finds("Count"), "같은 추첨이다");
        ShowFinds(Current());
        Assert.AreEqual(0, Finds("Waiting"));
        Assert.IsFalse(PickFind(0));
        Assert.AreEqual(count, inventory.Used);
        Assert.IsTrue(quest.ReportFieldClean());
        Assert.IsTrue(quest.Settle().Ok);
        Assert.IsEmpty(user.GetType().GetMethod("PickedFinds", Hidden).Invoke(user, new object[] { letter }) as IEnumerable<int>, "마치면 다음 추첨부터 새로 줍는다");
    }

    // ---------- 저장 ----------

    [Test]
    public void SlotsAndCountsSurviveRestart()
    {
        Open();
        Assert.IsTrue(inventory.Acquire(Ring));
        Assert.IsTrue(inventory.Acquire(Cleaner, 7));
        Assert.IsTrue(inventory.Acquire(Coin));
        Assert.IsTrue(SellSlot(0, Ring));
        Open();
        AssertSlots((1, Cleaner, 5), (2, Cleaner, 2), (3, Coin, 1));
        XElement data = XElement.Load(ProgressPath).Element("user");
        Assert.IsFalse(data.Element("items").Elements("item").Any(_item => (string)_item.Attribute("id") == Cleaner), "한 곳에만 적는다");
        store.StartNewGame();
        Assert.AreEqual(0, inventory.Used);
        Open();
        Assert.AreEqual(0, inventory.Used);
    }

    [TestCase(1)]
    [TestCase(2)]
    public void OldSaveMovesCleanersOnce(int _version)
    {
        Open();
        SetSilver(60);
        Assert.IsTrue(store.Purchase("SB-01").Ok);
        WriteOldSave(_version, 3);
        Open();
        AssertSlots((0, Cleaner, 3));
        Assert.AreEqual(3, user.DepotUsed, "기본 도구 2개와 작은 솔");
        Assert.IsTrue(user.Has("SB-01"));
        user.AddEXP(1d);
        Assert.AreEqual(3, (int)XElement.Load(ProgressPath).Attribute("schemaVersion"));
        Assert.AreEqual(_version, (int)XElement.Load(ProgressPath + ".bak").Attribute("schemaVersion"), "옮기기 전 저장이 백업에 남는다");
        Open();
        AssertSlots((0, Cleaner, 3));
    }

    // 거점 보관함이 가득 찬 옛 저장은 세정제가 빠진 만큼 한 칸이 빈다
    [Test]
    public void FullDepotSaveFreesTheCleanerSlot()
    {
        Open();
        SetSilver(1000);
        foreach (string item in new[] { "BR-02", "SB-01", "LT-01" })
        {
            Assert.IsTrue(store.Purchase(item).Ok);
        }
        WriteOldSave(2, 5);
        Open();
        AssertSlots((0, Cleaner, 5));
        Assert.AreEqual(5, user.DepotUsed);
    }

    [TestCase("index", "12")]
    [TestCase("index", "1")]
    [TestCase("count", "0")]
    [TestCase("count", "100")]
    [TestCase("id", "BR-02")]
    [TestCase("id", "unknown")]
    public void BrokenSlotRestoresTheBackup(string _attribute, string _value)
    {
        Open();
        Assert.IsTrue(inventory.Acquire(Cleaner));
        Assert.IsTrue(inventory.Acquire(Coin));
        user.AddEXP(1d);
        Close();
        XElement data = XElement.Load(ProgressPath);
        data.Element("user").Element("inventory").Elements("slot").First().SetAttributeValue(_attribute, _value);
        data.Save(ProgressPath);
        Open();
        AssertSlots((0, Cleaner, 1), (1, Coin, 1));
        StringAssert.Contains("백업 복구", (string)Progress().GetType().GetProperty("Notice", Hidden).GetValue(Progress()));
    }

    // ---------- 자료와 화면 ----------

    // features/Valuables.md의 표와 같은 값이다
    [TestCase("VA-01", "왕실 문장 금화", "일반", 10)]
    [TestCase("VA-02", "비밀 금고 열쇠", "고급", 60)]
    [TestCase("VA-03", "사파이어 브로치", "희귀", 180)]
    [TestCase("VA-04", "에메랄드 펜던트", "영웅", 300)]
    [TestCase("VA-05", "귀족의 루비 반지", "전설", 500)]
    public void ValuablesFollowThePlan(string _id, string _name, string _grade, int _silver)
    {
        Create();
        Assert.AreEqual(5, EconomyCatalog.Valuables.Length);
        InventoryItemData data = inventory.DataOf(_id);
        Assert.AreEqual((_name, _grade), (data.ItemName, data.Grade));
        Assert.AreEqual((0, _silver), StoreManager.SaleValue(EconomyCatalog.Items[_id]));
        Assert.IsTrue(inventory.Acquire(_id));
        int silver = user.Silver;
        Assert.IsTrue(SellSlot(0, _id));
        Assert.AreEqual(silver + _silver, user.Silver);
    }

    [Test]
    public void EveryStorableItemHasDisplayData()
    {
        Create();
        var data = (InventoryItemData[])typeof(InventoryManager).GetField("items", Hidden).GetValue(inventory);
        IEnumerable<string> expected = EconomyCatalog.Items.Values.Where(_item => _item.Kind == EItemKind.Consumable || _item.Kind == EItemKind.Valuable).Select(_item => _item.Id);
        CollectionAssert.AreEquivalent(expected, data.Select(_item => _item.ItemId));
        foreach (InventoryItemData item in data)
        {
            Assert.IsNotNull(item.Icon, item.ItemId);
            Assert.IsNotEmpty(item.ItemName);
            Assert.IsNotEmpty(item.Description);
            Assert.IsTrue(item.CanSell);
            Assert.AreEqual(item.ItemId == Cleaner ? 5 : 1, item.MaxStack);
        }
    }

    [Test]
    public void ScreenMatchesTheRequestedLayout()
    {
        Transform panel = AssetDatabase.LoadAssetAtPath<GameObject>(Screen).transform.Find("InventoryPanel");
        foreach (string path in new[] { "BackgroundDim", "WindowFrame", "Header/TitleText", "Header/GoldText", "Header/SilverText", "Header/CloseButton", "CategoryPanel/AllButton", "CategoryPanel/ConsumableButton", "CategoryPanel/ValuableButton", "DetailPanel/ItemName", "DetailPanel/ItemType", "DetailPanel/Description", "DetailPanel/QuantityText", "DetailPanel/SellPriceText", "DetailPanel/BuyPriceRow/BuyPriceText", "DetailPanel/SellButton", "CapacityText", "TooltipPanel", "SellConfirmPopup" })
        {
            Assert.IsNotNull(panel.Find(path), path);
        }
        Assert.AreEqual(new Vector2(1100f, 720f), ((RectTransform)panel.Find("WindowFrame")).sizeDelta);
        Assert.AreEqual(new Vector2(180f, 180f), ((RectTransform)panel.Find("DetailPanel/ItemIcon")).sizeDelta);
        Assert.IsNull(panel.Find("DetailPanel/UseButton"));
        var grid = panel.Find("InventoryGrid").GetComponent<GridLayoutGroup>();
        Assert.AreEqual((GridLayoutGroup.Constraint.FixedColumnCount, 4), (grid.constraint, grid.constraintCount));
        Assert.AreEqual((new Vector2(120f, 120f), new Vector2(12f, 12f)), (grid.cellSize, grid.spacing));
        Assert.AreEqual(Capacity, grid.transform.childCount);
        for (int i = 0; i < Capacity; i++)
        {
            Transform slot = grid.transform.GetChild(i);
            Assert.AreEqual("Slot_" + (i + 1).ToString("00"), slot.name);
            Assert.IsTrue(slot.gameObject.activeSelf);
            Assert.AreEqual(new Vector2(96f, 96f), ((RectTransform)slot.Find("Icon")).sizeDelta);
        }
        var scaler = panel.GetComponentInParent<CanvasScaler>(true);
        Assert.AreEqual(new Vector2(1920f, 1080f), scaler.referenceResolution);
        Assert.IsFalse(panel.gameObject.activeSelf);
    }

    [Test]
    public void BagPopupBlocksShopAndRestoresInput()
    {
        GameObject bag = AssetDatabase.LoadAssetAtPath<GameObject>(Screen);
        GameObject shop = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Economy/ShopScreen.prefab");
        Assert.Greater(bag.GetComponent<Canvas>().sortingOrder, shop.GetComponent<Canvas>().sortingOrder);
        Transform panel = bag.transform.Find("InventoryPanel");
        var dim = (RectTransform)panel.Find("BackgroundDim");
        Assert.AreEqual(Vector2.zero, dim.anchorMin);
        Assert.AreEqual(Vector2.one, dim.anchorMax);
        Assert.IsTrue(dim.GetComponent<Image>().raycastTarget);
        Assert.AreEqual(0, dim.GetSiblingIndex());
        var frame = (RectTransform)panel.Find("WindowFrame");
        Assert.AreEqual(Vector2.one * 0.5f, frame.anchorMin);
        Assert.AreEqual(frame.anchorMin, frame.anchorMax);
        Assert.AreEqual(Vector2.zero, frame.anchoredPosition);
        Assert.IsNotNull(frame.GetComponent<Shadow>());
        var instance = Object.Instantiate(shop);
        try
        {
            var screen = instance.GetComponent<ShopScreen>();
            var group = instance.GetComponent<CanvasGroup>();
            var covered = typeof(ShopScreen).GetProperty("Covered", Hidden);
            covered.SetValue(screen, true);
            Assert.IsFalse(group.interactable);
            Assert.IsFalse(group.blocksRaycasts);
            covered.SetValue(screen, false);
            Assert.IsTrue(group.interactable);
            Assert.IsTrue(group.blocksRaycasts);
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    [UnityTest]
    public IEnumerator KeysOpenAndCloseWhileControlsStop()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return SkipMorning();
        var input = InputSystem.settings;
        InputSettings.EditorInputBehaviorInPlayMode editor = input.editorInputBehaviorInPlayMode;
        InputSettings.BackgroundBehavior background = input.backgroundBehavior;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            yield return Press(keyboard, Key.I);
            AssertOpen(true);
            yield return Press(keyboard, Key.I);
            AssertOpen(false);
            // 상인 화면 위에 연 가방은 확인창, 가방, 상점 순서로 닫힌다
            InventoryManager.Instance.Acquire(Ring);
            Object.FindAnyObjectByType<ShopVisit>().Open();
            yield return null;
            ShopBag().onClick.Invoke();
            Assert.IsTrue(View().IsOpen);
            Click("Slot_01");
            Click("DetailPanel/SellButton");
            Assert.IsTrue(Part("SellConfirmPopup").gameObject.activeSelf);
            yield return Press(keyboard, Key.Escape);
            Assert.IsFalse(Part("SellConfirmPopup").gameObject.activeSelf);
            Assert.IsTrue(View().IsOpen);
            yield return Press(keyboard, Key.Escape);
            Assert.IsFalse(View().IsOpen);
            Assert.IsTrue(Object.FindAnyObjectByType<ShopScreen>().IsOpen);
            Assert.IsFalse(Player().enabled, "상점이 열려 있는 동안 조작은 꺼져 있다");
            yield return Press(keyboard, Key.Escape);
            Assert.IsFalse(Object.FindAnyObjectByType<ShopScreen>().IsOpen);
            AssertOpen(false);
            Assert.IsFalse(Object.FindAnyObjectByType<GamePauseMenu>(FindObjectsInactive.Include).gameObject.activeSelf, "닫은 Esc가 메뉴를 열지 않는다");
            // 다른 화면이 조작을 끈 동안에는 열리지 않는다
            Player().enabled = false;
            yield return Press(keyboard, Key.I);
            Assert.IsFalse(View().IsOpen);
            Player().enabled = true;
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            input.editorInputBehaviorInPlayMode = editor;
            input.backgroundBehavior = background;
        }
    }

    [UnityTest]
    public IEnumerator ScreenFiltersShowsDetailsAndSellsOnce()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return SkipMorning();
        InventoryManager.Instance.Acquire(Ring);
        InventoryManager.Instance.Acquire(Cleaner, 3);
        InventoryManager.Instance.Acquire(Coin);
        Call("Open");
        yield return null;
        CollectionAssert.AreEqual(new[] { "", "3", "" }, Shown());
        Assert.AreEqual("보관 공간   3 / 12", TextAt("CapacityText"));
        AssertCannotSell();
        Click("ValuableButton");
        CollectionAssert.AreEqual(new[] { "", "" }, Shown());
        Click("Slot_02");
        Assert.AreEqual("왕실 문장 금화", TextAt("DetailPanel/ItemName"));
        Assert.AreEqual("귀중품 · 일반", TextAt("DetailPanel/ItemType"));
        Assert.AreEqual("10 은화", TextAt("DetailPanel/SellPriceText"));
        Assert.IsFalse(Part("DetailPanel/BuyPriceRow").gameObject.activeSelf, "귀중품은 판매가만 있다");
        AssertCannotSell();
        Click("ConsumableButton");
        CollectionAssert.AreEqual(new[] { "3" }, Shown());
        Assert.IsTrue(GameObject.Find("DetailPanel").transform.Find("EmptyHint").gameObject.activeSelf, "분류에 없는 선택은 풀린다");
        Click("Slot_01");
        Assert.AreEqual("3개", TextAt("DetailPanel/QuantityText"));
        Assert.AreEqual("5 은화", TextAt("DetailPanel/SellPriceText"));
        AssertTextIsVisible();
        Assert.IsTrue(Part("DetailPanel/BuyPriceRow").gameObject.activeSelf);
        Assert.AreEqual("10 은화", TextAt("DetailPanel/BuyPriceRow/BuyPriceText"));
        AssertCannotSell();
        Click("AllButton");
        Hover("Slot_01", true);
        Assert.AreEqual("귀족의 루비 반지", TextAt("TooltipPanel/Label"));
        Hover("Slot_01", false);
        Assert.IsFalse(View().transform.Find("InventoryPanel/TooltipPanel").gameObject.activeSelf);
        Call("Close");
        yield return null;
        yield return null;
        // 잠긴 상품에서 연 상점 화면에는 가방 판매가 없고, 상인에게서 열면 있다
        var visit = Object.FindAnyObjectByType<ShopVisit>();
        visit.OpenLicense("LC-02");
        Assert.IsFalse(ShopBag().gameObject.activeSelf);
        Object.FindAnyObjectByType<ShopScreen>().Close();
        yield return null;
        yield return null;
        visit.Open();
        Assert.IsTrue(ShopBag().gameObject.activeSelf);
        ShopBag().onClick.Invoke();
        yield return null;
        Assert.IsTrue(View().IsOpen);
        int silver = UserManager.Instance.Silver;
        Click("Slot_01");
        Assert.IsFalse(Part("DetailPanel/SellHint").gameObject.activeSelf);
        Click("DetailPanel/SellButton");
        Assert.AreEqual("귀족의 루비 반지", TextAt("SellConfirmPopup/Window/ItemName"));
        Assert.AreEqual("500 은화", TextAt("SellConfirmPopup/Window/Price"));
        AssertTextIsVisible();
        Click("SellConfirmPopup/Window/CancelButton");
        Assert.AreEqual(silver, UserManager.Instance.Silver);
        Click("DetailPanel/SellButton");
        Button sell = ButtonAt("SellConfirmPopup/Window/SellButton");
        sell.onClick.Invoke();
        sell.onClick.Invoke();
        Assert.AreEqual(silver + 500, UserManager.Instance.Silver);
        Assert.AreEqual("은화  " + (silver + 500), TextAt("Header/SilverText"));
        Assert.AreEqual("보관 공간   2 / 12", TextAt("CapacityText"));
        Assert.AreEqual(2f / Capacity, ((RectTransform)Part("CapacityText/Track/Fill")).anchorMax.x, 0.001f);
        Assert.AreEqual(1, StoreManager.Instance.Ledger.Count);
        LogAssert.NoUnexpectedReceived();
    }

    // ---------- 준비 ----------

    // 기상 연출을 건너뛰고 조작을 켠다
    private static IEnumerator SkipMorning()
    {
        yield return null;
        yield return null;
        Object.FindAnyObjectByType<FirstMorning>().enabled = false;
        for (int i = 0; i < 5; i++)
        {
            yield return null;
        }
        Player().enabled = true;
        Player().GetComponentInChildren<PlayerHands>(true).enabled = true;
        yield return null;
    }

    private static IEnumerator Press(Keyboard _keyboard, Key _key)
    {
        InputSystem.QueueStateEvent(_keyboard, new KeyboardState(_key));
        yield return null;
        InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
        yield return null;
        yield return null;
    }

    private static InventoryUI View()
    {
        return Object.FindAnyObjectByType<InventoryUI>();
    }

    private static FirstPersonPlayer Player()
    {
        return Object.FindAnyObjectByType<FirstPersonPlayer>(FindObjectsInactive.Include);
    }

    private static void AssertOpen(bool _open)
    {
        Assert.AreEqual(_open, View().IsOpen);
        Assert.AreEqual(!_open, Player().enabled, "이동과 시점");
        Assert.AreEqual(!_open, Player().GetComponentInChildren<PlayerHands>(true).enabled, "청소와 상호작용");
    }

    private static void Call(string _method)
    {
        typeof(InventoryUI).GetMethod(_method, Hidden).Invoke(View(), null);
    }

    private static Transform Part(string _path)
    {
        Transform panel = View().transform.Find("InventoryPanel");
        return panel.Find(_path) ?? panel.GetComponentsInChildren<Transform>(true).First(_part => _part.name == _path);
    }

    private static Button ButtonAt(string _path)
    {
        return Part(_path).GetComponent<Button>();
    }

    private static string TextAt(string _path)
    {
        return Part(_path).GetComponent<Text>().text;
    }

    private static void Click(string _path)
    {
        ExecuteEvents.Execute(Part(_path).gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, clickCount = 1 }, ExecuteEvents.pointerClickHandler);
    }

    private static Button ShopBag()
    {
        return Object.FindAnyObjectByType<ShopScreen>().GetComponentsInChildren<Button>(true).Single(_button => _button.name == "BagButton");
    }

    // 글자 칸이 글자보다 낮으면 글자가 통째로 잘려 보이지 않는다
    private static void AssertTextIsVisible()
    {
        foreach (Text text in View().GetComponentsInChildren<Text>().Where(_text => _text.text != ""))
        {
            var generator = new TextGenerator();
            generator.Populate(text.text, text.GetGenerationSettings(text.rectTransform.rect.size));
            Assert.GreaterOrEqual(generator.characterCountVisible, text.text.Length, text.transform.parent.name + "/" + text.name);
        }
    }

    // I 키로 연 가방에는 판매 단추 대신 안내가 있다
    private static void AssertCannotSell()
    {
        Assert.IsFalse(Part("DetailPanel/SellButton").gameObject.activeSelf);
        Assert.IsTrue(Part("DetailPanel/SellHint").gameObject.activeSelf);
        Call("AskSale");
        Assert.IsFalse(Part("SellConfirmPopup").gameObject.activeSelf);
    }

    private static void Hover(string _path, bool _inside)
    {
        var data = new PointerEventData(EventSystem.current);
        if (_inside)
        {
            ExecuteEvents.Execute(Part(_path).gameObject, data, ExecuteEvents.pointerEnterHandler);
            return;
        }
        ExecuteEvents.Execute(Part(_path).gameObject, data, ExecuteEvents.pointerExitHandler);
    }

    // 물품이 보이는 칸의 수량 글자를 순서대로 모은다
    private static string[] Shown()
    {
        return Part("InventoryGrid").Cast<Transform>().Where(_slot => _slot.Find("Icon").GetComponent<Image>().enabled).Select(_slot => _slot.Find("Count").GetComponent<Text>().text).ToArray();
    }

    private string ProgressPath => Path.Combine(directory, "user-progress.xml");

    private void Create()
    {
        Close();
        root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Managers));
        user = root.GetComponent<UserManager>();
        store = root.GetComponent<StoreManager>();
        quest = root.GetComponent<QuestManager>();
        inventory = root.GetComponent<InventoryManager>();
        typeof(QuestManager).GetMethod("Awake", Hidden).Invoke(quest, null);
        store.StartNewGame();
    }

    private void Open()
    {
        Create();
        directory ??= Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "InventoryTests-" + Guid.NewGuid().ToString("N"))).FullName;
        typeof(UserManager).GetMethod("OpenProgress", Hidden).Invoke(user, new object[] { directory, quest.Letters });
    }

    private void Close()
    {
        if (root == null)
        {
            return;
        }
        (Progress() as IDisposable)?.Dispose();
        typeof(QuestManager).GetMethod("OnDestroy", Hidden).Invoke(quest, null);
        Object.DestroyImmediate(root);
        root = null;
    }

    private object Progress()
    {
        return typeof(UserManager).GetField("progressFile", Hidden).GetValue(user);
    }

    private void SetSilver(int _amount)
    {
        typeof(UserManager).GetProperty("Silver").SetValue(user, _amount);
        user.AddEXP(0.5d);
    }

    private bool SellSlot(int _slot, string _id)
    {
        return (bool)typeof(StoreManager).GetMethod("SellSlot", Hidden).Invoke(store, new object[] { _slot, _id });
    }

    // 현장에서 작은 솔을 들고 E를 눌렀을 때와 같은 처리다
    private bool UseCleaner(FloorDirt _target)
    {
        return (bool)typeof(UserManager).GetMethod("UseFieldCleaner", Hidden).Invoke(user, new object[] { _target });
    }

    // 형식 2까지는 세정제를 장비와 함께 적고 inventory가 없었다
    private void WriteOldSave(int _version, int _cleaners)
    {
        Close();
        XElement save = XElement.Load(ProgressPath);
        save.SetAttributeValue("schemaVersion", _version);
        XElement data = save.Element("user");
        data.Element("inventory").Remove();
        data.Element("items").Add(new XElement("item", new XAttribute("id", Cleaner), new XAttribute("count", _cleaners)));
        if (_version == 1)
        {
            data.Attribute("day").Remove();
            data.Attribute("tutorial").Remove();
            data.Element("ledger").Remove();
            data.Element("completed").Remove();
        }
        save.Save(ProgressPath);
    }

    private int Reward13 => quest.Letters.First(_letter => _letter.Id == "13").RewardSilver;

    // 13번 의뢰에 정해진 난이도와 개수의 귀중품이 놓여 있고 청소를 마친 상태. 1성은 왕실 문장 금화만 나온다
    private object PrepareFind(int _level, int _count)
    {
        quest.SetFields(new[] { "13" });
        Assert.IsTrue(quest.Accept("13").Ok);
        Type type = typeof(QuestManager).Assembly.GetType("QuestValuables");
        ConstructorInfo make = type.GetConstructor(Hidden, null, new[] { typeof(int), typeof(int) }, null);
        object finds = Enumerable.Range(0, 2000).Select(_seed => make.Invoke(new object[] { _level, _seed })).First(_plan => ((int[])type.GetField("tiers", Hidden).GetValue(_plan)).Length == _count);
        typeof(QuestManager).GetProperty("Finds", Hidden).SetValue(quest, finds);
        ShowFinds(finds);
        Assert.AreEqual(_count, Finds("Waiting"));
        Assert.IsTrue(quest.BeginWork());
        Assert.IsTrue(quest.ReportFieldClean());
        return finds;
    }

    // 현장 배치는 의뢰마다 같은 구조라 13번 현장에 놓는다
    private static void ShowFinds(object _finds)
    {
        GameObject field = Object.Instantiate(Resources.Load<GameObject>("QuestFields/Field13"));
        try
        {
            typeof(QuestField).GetMethod("PrepareValuables", Hidden).Invoke(field.GetComponent<QuestField>(), new[] { _finds });
        }
        finally
        {
            Object.DestroyImmediate(field);
        }
    }

    private object Current()
    {
        return typeof(QuestManager).GetProperty("Finds", Hidden).GetValue(quest);
    }

    private object Finds(string _property)
    {
        return Current().GetType().GetProperty(_property, Hidden).GetValue(Current());
    }

    private bool PickFind(int _index)
    {
        return (bool)typeof(StoreManager).GetMethod("PickFind", Hidden).Invoke(store, new object[] { _index });
    }

    private void AssertSlots(params (int Index, string Id, int Count)[] _expected)
    {
        var actual = Enumerable.Range(0, Capacity).Where(_index => !inventory.SlotAt(_index).IsEmpty).Select(_index => (_index, inventory.SlotAt(_index).ItemId, inventory.SlotAt(_index).Count));
        CollectionAssert.AreEqual(_expected, actual);
    }
}
