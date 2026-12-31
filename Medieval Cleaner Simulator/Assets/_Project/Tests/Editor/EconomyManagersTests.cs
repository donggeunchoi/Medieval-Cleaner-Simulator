using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UniRx;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// features/acceptance.md의 경제 시험(T번호)을 UserManager와 StoreManager에 적용한다.
public sealed class EconomyManagersTests
{
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/Economy_Test.unity";

    // 기획서의 금화 검산은 판매 가격과 별도로 고정한 표로 확인한다
    private const string GoldShopCsv = "Assets/_Project/Tests/Data/GoldShopData.csv";
    private const string ShopCsv = "Assets/_Project/Data/Shop/ShopData.csv";

    private const string QuestLetterCsv = "Assets/_Project/Data/QuestLetters.csv";

    private GameObject root;
    private UserManager user;
    private StoreManager store;

    [SetUp]
    public void SetUp()
    {
        if (Application.isPlaying)
        {
            return;
        }
        root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Managers/EconomyManagers.prefab"));
        user = root.GetComponent<UserManager>();
        store = root.GetComponent<StoreManager>();
        UseShop(GoldShopCsv);
    }

    [TearDown]
    public void TearDown()
    {
        UserProgressTests.ReleaseTestDirectory();
        if (root != null)
        {
            Object.DestroyImmediate(root);
        }
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("unknown-id")]
    public void InvalidContractOrEquipmentCannotStartRun(string _id)
    {
        Assert.IsFalse(store.IsUnlocked(_id));
        Assert.IsFalse(store.CheckLoadout(_id, new string[0]).Ok);
        Assert.IsFalse(store.Accept(_id, new string[0]).Ok);
        Assert.IsFalse(store.Accept("ST-01", new[] { _id }).Ok);
        Assert.IsFalse(store.Accept("ST-01", null).Ok);
        Assert.AreEqual(EContractPhase.Base, store.Phase);
        Assert.IsNull(store.Run);
    }

    private void UseShop(string _path)
    {
        SerializedObject settings = new SerializedObject(store);
        settings.FindProperty("shopData").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(_path);
        settings.ApplyModifiedPropertiesWithoutUndo();
        store.StartNewGame();
    }

    // 시작 조건을 만들 때만 쓴다. 게임 코드에는 값을 직접 바꾸는 경로가 없다.
    private static void Inject(object _target, string _property, object _value)
    {
        _target.GetType().GetProperty(_property).GetSetMethod(true).Invoke(_target, new[] { _value });
    }

    private SettleResult Play(string _contractId, bool _withBonus = false)
    {
        ContractDef contract = EconomyCatalog.ContractById[_contractId];
        string[] equipment = contract.Tools.Select(_group => _group.First(user.Has)).Distinct().ToArray();
        ActionResult accepted = store.Accept(_contractId, equipment);
        Assert.IsTrue(accepted.Ok, _contractId + ": " + string.Join(", ", accepted.Errors));
        foreach (TargetDef target in contract.Targets.Where(_target => _target.Required || _withBonus))
        {
            Assert.IsTrue(store.ReportProgress(accepted.RunId, target.Id, target.Amount));
        }
        Assert.IsTrue(store.Settle(accepted.RunId, out SettleResult result).Ok);
        store.CloseResult();
        return result;
    }

    private void Buy(params string[] _itemIds)
    {
        foreach (string itemId in _itemIds)
        {
            PurchaseResult result = store.Purchase(itemId);
            Assert.IsTrue(result.Ok, itemId + ": " + result.Message);
        }
    }

    private void AssertStatus(int _day, int _gold, int _reputation)
    {
        Assert.AreEqual(new[] { _day, _gold, _reputation }, new[] { store.Day, user.Gold, user.Reputation });
    }

    [Test]
    public void ReputationAndExperienceGetters_ReturnCurrentValuesAndReset()
    {
        Assert.AreEqual(0, user.GetReputation());
        Assert.AreEqual(0d, user.GetEXP());
        Play("ST-01");
        Assert.AreEqual(5, user.GetReputation());
        user.AddEXP(12.5d);
        Assert.AreEqual(12.5d, user.GetEXP());
        store.StartNewGame();
        Assert.AreEqual(0, user.GetReputation());
        Assert.AreEqual(0d, user.GetEXP());
    }

    [Test]
    public void ExperienceAwardsReputationAndCarriesRemainder()
    {
        int changes = 0;
        using (user.Changed.Subscribe(_ => changes++))
        {
            user.AddEXP(90d);
            Assert.AreEqual(0, user.GetReputation());
            user.AddEXP(25d);
            Assert.AreEqual(1, user.GetReputation());
            Assert.AreEqual(15d, user.GetEXP());
            user.AddEXP(285d);
            Assert.AreEqual(4, user.GetReputation());
            Assert.AreEqual(0d, user.GetEXP());
            user.AddReputation(2);
            Assert.AreEqual(6, user.GetReputation());
            Assert.AreEqual(4, changes);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => user.AddEXP(-1d));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => user.AddEXP(double.NaN));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => user.AddReputation(-1));
            Assert.AreEqual(6, user.GetReputation());
            Assert.AreEqual(0d, user.GetEXP());
            Assert.AreEqual(4, changes);
        }
    }

    [Test]
    public void NewGameRejectsPreviousRunRequests()
    {
        string[] tools = { "BR-01" };
        ActionResult old = store.Accept("ST-01", tools);
        Assert.IsTrue(old.Ok);
        store.StartNewGame();
        ActionResult current = store.Accept("ST-01", tools);
        Assert.IsTrue(current.Ok);
        Assert.AreNotEqual(old.RunId, current.RunId);
        Assert.IsFalse(store.ReportProgress(old.RunId, "soil", 10));
        Assert.AreEqual(0, store.Run.ProgressOf("soil"));
        Assert.IsFalse(store.Abandon(old.RunId));
        Assert.IsTrue(store.ReportProgress(current.RunId, "soil", 10));
        Assert.IsTrue(store.ReportProgress(current.RunId, "straw", 1));
        Assert.IsFalse(store.Settle(old.RunId, out _).Ok);
        Assert.IsEmpty(store.Ledger);
        Assert.IsTrue(store.Settle(current.RunId, out _).Ok);
    }

    [Test]
    public void GoldAndSilverContractsAreMutuallyExclusive()
    {
        List<QuestLetter> letters = ReadLetters();
        QuestManager quest = PrepareQuests(letters);
        string[] tools = { "BR-01" };
        ActionResult gold = store.Accept("ST-01", tools);
        Assert.IsTrue(gold.Ok);
        Assert.IsFalse(quest.Accept(letters[0].Id).Ok);
        Assert.IsTrue(store.Abandon(gold.RunId));
        Assert.IsTrue(quest.Accept(letters[0].Id).Ok);
        Assert.IsFalse(store.Accept("ST-01", tools).Ok);
        Assert.IsTrue(quest.BeginWork());
        Assert.IsFalse(store.Accept("ST-01", tools).Ok);
        Assert.IsTrue(quest.ReportFieldClean());
        Assert.IsFalse(store.Accept("ST-01", tools).Ok);
        Assert.IsTrue(quest.Settle().Ok);
        Assert.IsFalse(store.Accept("ST-01", tools).Ok);
        Assert.IsNull(store.Run);
        Assert.IsTrue(quest.ReturnToBoard());
        Assert.IsTrue(store.Accept("ST-01", tools).Ok);
    }

    [TestCase(ShopCsv, "Silver")]
    [TestCase(GoldShopCsv, "Gold")]
    public void SaleRejectsOverflowBeforeChangingInventoryOrLedger(string _csv, string _currency)
    {
        UseShop(_csv);
        Inject(user, _currency, 60);
        Buy("BR-02");
        Inject(user, _currency, int.MaxValue - 29);
        int rows = store.Ledger.Count;
        Assert.IsFalse(store.CanSell("BR-02"));
        Assert.IsFalse(store.Sell("BR-02"));
        Assert.IsTrue(user.Has("BR-02"));
        Assert.AreEqual(rows, store.Ledger.Count);
        Assert.AreEqual(int.MaxValue - 29, user.Gold + user.Silver);
        Inject(user, _currency, int.MaxValue - 30);
        Assert.IsTrue(store.Sell("BR-02"));
        Assert.AreEqual(int.MaxValue, user.Gold + user.Silver);
        Assert.IsFalse(user.Has("BR-02"));
    }

    [Test]
    public void LevelStaysPositiveAtMaximumReputation()
    {
        user.AddReputation(int.MaxValue - 1);
        Assert.AreEqual(int.MaxValue, user.Level);
        user.AddReputation(1);
        Assert.AreEqual(int.MaxValue, user.Level);
        Assert.AreEqual(int.MaxValue, user.Reputation);
    }

    [TestCase("Reputation")]
    [TestCase("Gold")]
    public void ContractRewardOverflowKeepsRunAndLedger(string _property)
    {
        int id = store.Accept("ST-01", new[] { "BR-01" }).RunId;
        Assert.IsTrue(store.ReportProgress(id, "soil", 10));
        Assert.IsTrue(store.ReportProgress(id, "straw", 1));
        Inject(user, _property, int.MaxValue);
        Assert.IsFalse(store.Settle(id, out _).Ok);
        Assert.IsEmpty(store.Ledger);
        Assert.AreEqual(EContractPhase.Field, store.Phase);
        Assert.AreEqual(0, store.Day);
        Inject(user, _property, 0);
        Assert.IsTrue(store.Settle(id, out _).Ok);
    }

    [Test]
    public void RentAtMaximumBalanceUsesFullGoldAmount()
    {
        Inject(user, "Gold", int.MaxValue - 100);
        Inject(store, "Day", 27);
        SettleResult result = Play("ST-01");
        int beforeRent = int.MaxValue;
        Assert.AreEqual(beforeRent / 10, result.RentPaid);
        Assert.AreEqual(beforeRent - result.RentPaid, user.Gold);
    }

    [Test]
    public void T04_SettleTwice_PaysOnce()
    {
        int runId = store.Accept("ST-01", new[] { "BR-01" }).RunId;
        store.ReportProgress(runId, "soil", 10);
        ActionResult early = store.Settle(runId, out SettleResult _);
        Assert.AreEqual("짚 0/1", early.Errors.Single());
        store.ReportProgress(runId, "straw", 1);
        store.Settle(runId, out SettleResult first);
        store.Settle(runId, out SettleResult second);
        Assert.AreSame(first, second);
        AssertStatus(1, 100, 5);
        Assert.AreEqual(1, store.Ledger.Count);
    }

    [Test]
    public void T05_T51_GoldShortfall_ChangesNothing()
    {
        Inject(user, "Gold", 59);
        PurchaseResult result = store.Purchase("BR-02");
        Assert.AreEqual(EPurchaseFailReason.Gold, result.Reason);
        Assert.AreEqual(1, result.Shortfall);
        Assert.AreEqual(59, user.Gold);
        Assert.IsFalse(user.Has("BR-02"));
        Assert.IsEmpty(store.Ledger);
        Inject(user, "Gold", 60);
        Buy("BR-02");
        Assert.AreEqual(EPurchaseFailReason.Limit, store.Purchase("BR-02").Reason);
        Assert.AreEqual(0, user.Gold);
    }

    [Test]
    public void T06_ReputationUnlocksWorkshop()
    {
        Assert.IsFalse(store.IsUnlocked("WS-01"));
        CollectionAssert.Contains(Play("ST-01").NewlyUnlocked, "WS-01");
        Assert.IsTrue(store.Accept("WS-01", new[] { "BR-01" }).Ok);
    }

    [Test]
    public void ManorAndPalace_NeedReputationAndDepot()
    {
        Inject(user, "Reputation", 50);
        Assert.IsFalse(store.IsUnlocked("LS-01"));
        Assert.IsFalse(store.IsUnlocked("PL-01"));
        Inject(user, "Gold", 200);
        Buy("DEPOT");
        Assert.IsTrue(store.IsUnlocked("LS-01"));
        Assert.IsTrue(store.IsUnlocked("PL-01"));
        Inject(user, "Reputation", 49);
        Assert.IsFalse(store.IsUnlocked("PL-01"));
    }

    [Test]
    public void T09_CartAndDepot_ExpandOnce()
    {
        Inject(user, "Gold", 1000);
        Buy("CART", "DEPOT");
        Assert.AreEqual(6, user.CarryCapacity);
        Assert.AreEqual(12, user.DepotCapacity);
        Assert.AreEqual(EPurchaseFailReason.Limit, store.Purchase("CART").Reason);
        Assert.AreEqual(EPurchaseFailReason.Limit, store.Purchase("DEPOT").Reason);
    }

    [Test]
    public void T11_T12_WorkshopWithAndWithoutWideBroom()
    {
        Play("ST-01");
        Play("WS-01");
        AssertStatus(2, 250, 13);
        store.StartNewGame();
        Play("ST-01");
        Buy("BR-02");
        Play("WS-01");
        AssertStatus(2, 190, 13);
    }

    [Test]
    public void T34_T35_BonusOnlyWhenDone()
    {
        Play("HM-01");
        AssertStatus(1, 100, 5);
        store.StartNewGame();
        Play("HM-01", true);
        AssertStatus(1, 110, 6);
    }

    [Test]
    public void T38_LoadoutRules()
    {
        Inject(user, "Gold", 1000);
        Buy("BR-02", "RK-01", "SB-01");
        string[] four = { "BR-01", "BR-02", "RK-01", "SB-01" };
        Assert.IsFalse(store.CheckLoadout("ST-01", four).Ok);
        Assert.IsFalse(store.CheckLoadout("ST-01", new[] { "BR-01", "BR-01" }).Ok);
        Assert.IsFalse(store.CheckLoadout("ST-01", new[] { "CT-01" }).Ok);
        Assert.IsFalse(store.CheckLoadout("ST-01", new[] { "BR-01", "LT-01" }).Ok);
        Buy("CART");
        Assert.IsTrue(store.CheckLoadout("ST-01", four).Ok);
    }

    [Test]
    public void T40_FurnitureMovesWithoutCharge()
    {
        Inject(user, "Gold", 100);
        Buy("BED", "CHAIR");
        Assert.IsTrue(user.PlaceFurniture("BED", 0).Ok);
        Assert.IsFalse(user.PlaceFurniture("CHAIR", 0).Ok);
        Assert.IsTrue(user.PlaceFurniture("BED", 3).Ok);
        Assert.IsTrue(user.RetrieveFurniture("BED").Ok);
        Assert.IsFalse(user.PlaceFurniture("BED", 4).Ok);
        Assert.IsFalse(user.PlaceFurniture("TABLE", 1).Ok);
        Assert.AreEqual(10, user.Gold);
        Assert.AreEqual(2, user.DepotUsed);
    }

    [Test]
    public void T41_T43_NoWeeklyChargeByHomeTier()
    {
        Inject(store, "Day", 6);
        Play("ST-01");
        AssertStatus(7, 100, 5);
        store.StartNewGame();
        Inject(store, "Day", 6);
        Inject(user, "Gold", 240);
        Buy("HOME");
        Assert.AreEqual(28, store.Upcoming().NextRentDay);
        Play("ST-01");
        AssertStatus(7, 100, 5);
    }

    [Test]
    public void T42_T44_WeekBoundaryKeepsFullRewards()
    {
        Inject(store, "Day", 6);
        Play("ST-01");
        AssertStatus(7, 100, 5);
        Play("ST-01");
        AssertStatus(8, 200, 10);
    }

    [Test]
    public void T55_StorageFull_DepotFirst()
    {
        Inject(user, "Gold", 1000);
        Buy("BR-02", "RK-01", "HB-01", "SB-01");
        int before = user.Gold;
        Assert.AreEqual(EPurchaseFailReason.Storage, store.Purchase("GR-01").Reason);
        Assert.AreEqual(before, user.Gold);
        Buy("DEPOT", "GR-01");
        Assert.AreEqual(7, user.DepotUsed);
    }

    [Test]
    public void T56_ReachCheck()
    {
        Play("ST-01");
        Play("WS-01");
        Buy("DEPOT");
        AssertStatus(2, 50, 13);
        Play("WS-01");
        Buy("GR-01", "SH-01");
        Play("HM-01");
        Play("LS-01");
        Buy("LT-01");
        Play("BF-01");
        Buy("SB-01");
        AssertStatus(6, 625, 50);
        Play("PL-01");
        AssertStatus(7, 975, 65);
    }

    [Test]
    public void T58_OnlyRewardOnSecondWeek()
    {
        Inject(store, "Day", 13);
        Play("ST-01");
        AssertStatus(14, 100, 5);
        Assert.AreEqual(new[] { "ST-01" }, store.Ledger.Select(_row => _row.Item).ToArray());
    }

    [Test]
    public void T65_AbandonRestores_AndOldRunIsIgnored()
    {
        Inject(user, "Gold", 45);
        Inject(user, "Reputation", 15);
        Buy("SB-01", "CL-01", "CL-01");
        int first = store.Accept("PB-01", new[] { "SB-01" }, 2).RunId;
        Assert.AreEqual(EPurchaseFailReason.Place, store.Purchase("CL-01").Reason);
        Assert.IsTrue(store.UseCleaner(first));
        Assert.IsTrue(store.Abandon(first));
        AssertStatus(0, 0, 15);
        Assert.AreEqual(2, user.CountOf("CL-01"));
        int second = store.Accept("PB-01", new[] { "SB-01" }, 2).RunId;
        Assert.Greater(second, first);
        Assert.IsFalse(store.ReportProgress(first, "stain", 20));
        Assert.AreEqual(0, store.Run.ProgressOf("stain"));
        Assert.IsTrue(store.UseCleaner(second));
        foreach (TargetDef target in store.Run.Contract.Targets)
        {
            store.ReportProgress(second, target.Id, target.Amount);
        }
        store.Settle(second, out SettleResult _);
        Assert.AreEqual(1, user.CountOf("CL-01"));
    }

    [TestCase(0, 2520, 280)]
    [TestCase(1, 2520, 280)]
    public void T70_TwentyEightDays(int _homeTier, int _gold, int _rent)
    {
        Inject(user, "HomeTier", _homeTier);
        SettleResult last = null;
        for (int i = 0; i < 28; i++)
        {
            last = Play("ST-01");
        }
        Assert.AreEqual(_rent, last.RentPaid);
        AssertStatus(28, _gold, 140);
        int gold = 0;
        foreach (LedgerRow row in store.Ledger)
        {
            Assert.AreEqual(gold, row.Before);
            gold = row.After;
        }
        Assert.AreEqual(user.Gold, gold);
    }

    [Test]
    public void QuestLetters_ReadFromCsv()
    {
        List<QuestLetter> letters = ReadLetters();
        // 조경 의뢰서는 GardenQuestTests에서 확인한다
        Assert.AreEqual(9, letters.RemoveAll(_letter => _letter.Licenses.Count > 0));
        QuestLetter abbey = letters.Single(_letter => _letter.Id == "46");
        Assert.AreEqual(4, abbey.Level);
        Assert.AreEqual(49, abbey.RewardSilver);
        Assert.AreEqual(40, abbey.RewardXp);
        Assert.AreEqual(5, abbey.Objectives.Count);
        TextAsset gardening = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/QuestOptionalLandscaping.csv");
        const string planting = "물에 쓸린 안뜰 화단에 흙을 채우고 붓꽃 심기";
        Assert.AreEqual("선택 조경 · " + planting, abbey.Warning);
        StringAssert.Contains("46,4,옛 수도원 회랑," + planting, gardening.text);
        letters.Remove(abbey);
        QuestLetter rampart = letters.Single(_letter => _letter.Id == "53");
        Assert.AreEqual(5, rampart.Objectives.Count);
        Assert.AreEqual(5, rampart.Level);
        Assert.AreEqual(50, rampart.RewardXp);
        Assert.AreEqual(58, rampart.RewardSilver);
        StringAssert.Contains("깃대 옆 시신 2구", rampart.Objectives[2].Description);
        StringAssert.Contains("계단참의 시신 1구", rampart.Objectives[2].Description);
        StringAssert.Contains("수레 3대", rampart.Objectives[2].Description);
        letters.Remove(rampart);
        QuestLetter fort = letters.Single(_letter => _letter.Id == "59");
        Assert.AreEqual(5, fort.Objectives.Count);
        Assert.AreEqual(5, fort.Level);
        Assert.AreEqual(50, fort.RewardXp);
        StringAssert.Contains("시신 2구", fort.Objectives[2].Description);
        StringAssert.Contains("서문 수레 2대", fort.Objectives[2].Description);
        letters.Remove(fort);
        QuestLetter apiary = letters.Single(_letter => _letter.Id == "40");
        Assert.AreEqual(3, apiary.Objectives.Count);
        Assert.AreEqual(3, apiary.Level);
        Assert.AreEqual(30, apiary.RewardXp);
        letters.Remove(apiary);
        QuestLetter forge = letters.Single(_letter => _letter.Id == "04");
        Assert.AreEqual(5, forge.Objectives.Count);
        Assert.AreEqual(forge.Level * 10, forge.RewardXp);
        QuestLetter yard = letters.Single(_letter => _letter.Id == "07");
        Assert.AreEqual(5, yard.Objectives.Count);
        Assert.AreEqual(3, yard.Level);
        Assert.AreEqual(30, yard.RewardXp);
        letters.Remove(yard);
        // 04번은 위에서 따로 확인했으므로 아래 합계에서 제외한다.
        letters.Remove(forge);
        Assert.AreEqual(47, letters.Count);
        Assert.AreEqual(220, letters.Sum(_letter => _letter.Objectives.Count));
        foreach (QuestLetter letter in letters)
        {
            Assert.AreEqual(letter.Level * 10, letter.RewardXp, letter.Id);
        }
        Assert.AreEqual(1270, letters.Sum(_letter => _letter.RewardXp));
        QuestLetter first = letters[0];
        Assert.AreEqual(new[] { "03", "종은 한 번만 울릴 것", "22" }, new[] { first.Id, first.Title, first.RewardSilver.ToString() });
        Assert.AreEqual(new[] { "빗자루", "작은 솔" }, first.Objectives[0].Tools);
        Assert.IsTrue(first.Story.Contains("\n\n"));
    }

    [Test]
    public void QuestLetter_PaysSilverOnce_AndLeavesGold()
    {
        List<QuestLetter> letters = ReadLetters();
        QuestManager quest = PrepareQuests(letters);
        Assert.IsTrue(quest.Accept(letters[0].Id).Ok);
        Assert.IsTrue(user.AddQuestLetter(letters[1]).Ok);
        Assert.IsFalse(user.AddQuestLetter(letters[0]).Ok);
        Assert.AreEqual(new[] { "03", "07" }, user.QuestLetters.Select(_letter => _letter.Id).ToArray());
        int rewards = 0;
        using var subscription = user.RewardCompleted.Subscribe(_done =>
        {
            Assert.IsTrue(_done);
            Assert.AreEqual(EQuestPhase.Result, quest.Phase);
            Assert.IsNull(quest.Current);
            Assert.IsTrue(quest.IsCompleted("03"));
            Assert.AreEqual(1, store.Ledger.Count);
            Assert.AreEqual("07", user.QuestLetters.Single().Id);
            Assert.AreEqual(letters[0].RewardSilver, user.Silver);
            rewards++;
        });
        Assert.IsFalse(store.CompleteQuestLetter("03").Ok);
        Assert.IsTrue(quest.BeginWork());
        Assert.IsFalse(store.CompleteQuestLetter("03").Ok);
        Assert.IsTrue(quest.ReportFieldClean());
        Assert.IsFalse(store.CompleteQuestLetter("07").Ok);
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Assert.AreEqual(0, rewards);
        Assert.AreEqual(0, user.GetEXP());
        Assert.IsEmpty(store.Ledger);
        int changes = 0;
        using var changeSubscription = user.Changed.Subscribe(_ => changes++);
        Assert.IsTrue(quest.Settle().Ok);
        Assert.AreEqual(1, changes);
        Assert.IsFalse(store.CompleteQuestLetter("03").Ok);
        Assert.IsFalse(store.CompleteQuestLetter("99").Ok);
        Assert.AreEqual(1, rewards);
        Assert.AreEqual(user.Reputation, user.GetReputation());
        Assert.AreEqual(letters[0].RewardXp, user.GetEXP());
        Assert.AreEqual(22, user.Silver);
        Assert.AreEqual("07", user.QuestLetters.Single().Id);
        AssertStatus(0, 0, 0);
        LedgerRow row = store.Ledger.Single();
        Assert.AreEqual(ECurrency.Silver, row.Currency);
        Assert.AreEqual(new[] { 0, 22, 22 }, new[] { row.Before, row.Delta, row.After });
        store.StartNewGame();
        Assert.AreEqual(0, user.Silver);
        Assert.IsEmpty(user.QuestLetters);
        Assert.AreEqual(0, user.GetEXP());
    }

    [Test]
    public void QuestRewards_ApplyCsvXpOnce_AndCarryRemainder()
    {
        int total = 0;
        int notifications = 0;
        using var subscription = user.RewardCompleted.Subscribe(_done =>
        {
            Assert.IsTrue(_done);
            Assert.AreEqual(total / 100, user.GetReputation());
            Assert.AreEqual(total % 100, user.GetEXP());
            notifications++;
        });
        List<QuestLetter> letters = ReadLetters().Where(_letter => _letter.Licenses.Count == 0).ToList();
        QuestManager quest = PrepareQuests(letters);
        foreach (QuestLetter letter in letters)
        {
            Assert.IsTrue(quest.Accept(letter.Id).Ok);
            Assert.IsTrue(quest.BeginWork());
            Assert.IsTrue(quest.ReportFieldClean());
            int previous = user.GetReputation();
            total += letter.RewardXp;
            Assert.IsTrue(store.CompleteQuestLetter(letter.Id).Ok);
            Assert.IsFalse(store.CompleteQuestLetter(letter.Id).Ok);
            Assert.AreEqual(user.GetReputation() - previous, store.Ledger.Last().RepDelta);
            Assert.IsTrue(quest.ReturnToBoard());
        }
        int expectedXp = letters.Sum(_letter => _letter.Level * 10);
        Assert.AreEqual(letters.Count, notifications);
        Assert.AreEqual(expectedXp, total);
        Assert.AreEqual(expectedXp / 100, user.GetReputation());
        Assert.AreEqual(expectedXp % 100, user.GetEXP());
        store.StartNewGame();
        Assert.AreEqual(0, user.GetReputation());
        Assert.AreEqual(0, user.GetEXP());
    }

    [Test]
    public void QuestReward_OverflowLeavesClaimReady()
    {
        List<QuestLetter> letters = ReadLetters();
        QuestManager quest = PrepareQuests(letters);
        Assert.IsTrue(quest.Accept(letters[0].Id).Ok);
        Assert.IsTrue(quest.BeginWork());
        Assert.IsTrue(quest.ReportFieldClean());
        user.AddReputation(int.MaxValue);
        user.AddEXP(99.5d);
        Assert.IsFalse(quest.Settle().Ok);
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Assert.AreSame(letters[0], quest.Current);
        Assert.AreSame(letters[0], user.QuestLetters.Single());
        Assert.AreEqual(0, user.Silver);
        Assert.AreEqual(99.5d, user.GetEXP());
        Assert.IsEmpty(store.Ledger);
    }

    private QuestManager PrepareGrowth()
    {
        UseShop(ShopCsv);
        var quest = PrepareQuests(ReadLetters().Where(_letter => _letter.Id == "13" || _letter.Id == "56").OrderBy(_letter => _letter.Id).ToList());
        Assert.IsEmpty(GrowthGoalView.Describe(quest, "13", true));
        Assert.IsTrue(quest.Accept("13").Ok);
        Assert.IsTrue(quest.BeginWork());
        Assert.IsTrue(quest.ReportFieldClean());
        Assert.IsTrue(quest.Settle().Ok);
        StringAssert.Contains("45닢 부족", GrowthGoalView.Describe(quest, "13", false));
        Assert.IsTrue(quest.ReturnToBoard());
        return quest;
    }

    [Test]
    public void GrowthGoal_SaleKeepsLicenseGoalAndNewGameResetsIt()
    {
        var quest = PrepareGrowth();
        Inject(user, "Silver", 60);
        StringAssert.Contains("구매 가능", GrowthGoalView.Describe(quest, "56", true));
        Buy("BR-02");
        Assert.IsTrue(store.Sell("BR-02"));
        string goal = GrowthGoalView.Describe(quest, "56", true);
        StringAssert.Contains("조경", goal);
        StringAssert.Contains("470닢 부족", goal);
        store.StartNewGame();
        Assert.IsEmpty(GrowthGoalView.Describe(quest, "13", true));
    }

    private void TrainGardening(QuestManager _quest)
    {
        Inject(user, "Silver", 1000);
        user.AddReputation(5);
        Assert.IsTrue(store.PurchaseLicense("LC-02").Ok);
        var steps = EconomyCatalog.Licenses["LC-02"].Steps;
        for (int i = 0; i < steps.Count; i++)
        {
            StringAssert.Contains($"실습 {i}/{steps.Count}", GrowthGoalView.Describe(_quest, "56", true));
            Assert.IsTrue(user.CompleteTrainingStep("LC-02", i));
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public void GrowthGoal_TowerRemainsOptionalAndPaysBaseReward(bool _qualified)
    {
        var quest = PrepareGrowth();
        if (_qualified)
        {
            TrainGardening(quest);
            StringAssert.Contains("성장 목표 달성", GrowthGoalView.Describe(quest, "56", true));
        }
        Assert.IsTrue(quest.Accept("56").Ok);
        int before = user.Silver;
        int reward = quest.Current.RewardSilver;
        Assert.IsTrue(quest.BeginWork());
        Assert.IsTrue(quest.ReportFieldClean());
        Assert.IsTrue(quest.Settle().Ok);
        Assert.AreEqual(before + reward, user.Silver);
        if (_qualified)
        {
            StringAssert.Contains("목표 달성", GrowthGoalView.Describe(quest, "56", false));
        }
        Assert.IsTrue(quest.ReturnToBoard());
        if (!_qualified)
        {
            TrainGardening(quest);
        }
        Assert.IsEmpty(GrowthGoalView.Describe(quest, "13", true));
        StringAssert.Contains("청소 완료", GrowthGoalView.Describe(quest, "56", true));
    }

    [Test]
    public void GrowthGoal_NoTowerSuggestionForMissingField()
    {
        var quest = PrepareGrowth();
        TrainGardening(quest);
        quest.SetFields(new[] { "13" });
        Assert.IsEmpty(GrowthGoalView.Describe(quest, "13", true));
    }

    [TestCase("WorkCycle")]
    [TestCase("QuestDetails")]
    public void GrowthGoal_LabelHasDedicatedNonInteractiveSpace(string _prefab)
    {
        var rootObject = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Quest/{_prefab}.prefab");
        var component = _prefab == "WorkCycle" ? (Component)rootObject.GetComponent<WorkCycle>() : rootObject.GetComponent<QuestDetails>();
        var settings = new SerializedObject(component);
        var label = (UnityEngine.UI.Text)settings.FindProperty("growthLabel").objectReferenceValue;
        Assert.IsNotNull(label);
        Assert.IsFalse(label.supportRichText);
        Assert.IsFalse(label.raycastTarget);
        if (_prefab == "WorkCycle")
        {
            Assert.AreEqual(label.transform.parent.gameObject, settings.FindProperty("growthCard").objectReferenceValue);
        }
    }

    [TestCase("WorkCycle")]
    [TestCase("QuestDetails")]
    public void GrowthGoal_TextFitsAtMinimumSize(string _prefab)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Quest/{_prefab}.prefab");
        var label = prefab.GetComponentsInChildren<UnityEngine.UI.Text>(true).Single(_text => _text.name == "GrowthLabel");
        var size = label.rectTransform.rect.size;
        var settings = label.GetGenerationSettings(size);
        settings.resizeTextForBestFit = false;
        settings.fontSize = label.resizeTextMinSize;
        settings.verticalOverflow = VerticalWrapMode.Overflow;
        using var generator = new TextGenerator();
        var quest = PrepareGrowth();
        void Check(string _id)
        {
            string message = GrowthGoalView.Describe(quest, _id, _prefab == "QuestDetails");
            Assert.IsNotEmpty(message);
            float height = generator.GetPreferredHeight(message, settings);
            Assert.Greater(height, 0f);
            Assert.LessOrEqual(height, size.y, message);
        }

        Check("13");
        Inject(user, "Silver", 60);
        Buy("BR-02");
        Check("13");
        TrainGardening(quest);
        Check("56");
        Check("13");
    }

    [TestCase(1280, 720)]
    [TestCase(1024, 768)]
    public void GrowthGoal_CardFitsBesideParchment(int _width, int _height)
    {
        var cycle = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Quest/WorkCycle.prefab").GetComponent<WorkCycle>();
        var card = (GameObject)new SerializedObject(cycle).FindProperty("growthCard").objectReferenceValue;
        var rect = (RectTransform)card.transform;
        var scaler = cycle.GetComponent<UnityEngine.UI.CanvasScaler>();
        var reference = scaler.referenceResolution;
        float scale = Mathf.Pow(_width / reference.x, 1f - scaler.matchWidthOrHeight) * Mathf.Pow(_height / reference.y, scaler.matchWidthOrHeight);
        Assert.Greater(rect.anchoredPosition.x + rect.rect.xMin, 340f);
        Assert.LessOrEqual((rect.anchoredPosition.x + rect.rect.xMax) * scale, _width / 2f);
    }

    private QuestManager PrepareQuests(List<QuestLetter> _letters)
    {
        var quest = root.GetComponent<QuestManager>();
        Inject(quest, "Letters", _letters);
        quest.SetFields(_letters.Select(_letter => _letter.Id));
        return quest;
    }

    private static List<QuestLetter> ReadLetters()
    {
        return QuestLetterReader.Read(AssetDatabase.LoadAssetAtPath<TextAsset>(QuestLetterCsv).text);
    }

    [Test]
    public void Changed_FiresOnce_AfterBothManagersUpdated()
    {
        Inject(user, "Gold", 100);
        int count = 0;
        int ledgerRows = 0;
        user.Changed.Subscribe(_ =>
        {
            count++;
            ledgerRows = store.Ledger.Count;
        });
        Buy("CHAIR");
        Assert.AreEqual(1, count);
        Assert.AreEqual(1, ledgerRows);
        store.Purchase("CHAIR");
        Assert.AreEqual(1, count);
    }

    // 실제 게임 시작 순서: Lobby에서 새 게임 상태로 준비되고 Main에서도 같은 매니저를 쓴다
    [UnityTest]
    public IEnumerator PlayMode_LobbyStartsManagers_ForMain()
    {
        UserProgressTests.UseTestDirectory();
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/Lobby.unity");
        yield return new EnterPlayMode();
        yield return null;
        Assert.AreEqual(1, Object.FindObjectsByType<StoreManager>().Length);
        Assert.AreEqual(0, UserManager.Instance.Gold);
        Assert.IsTrue(UserManager.Instance.Has("BR-01"));
        int runId = StoreManager.Instance.Accept("ST-01", new[] { "BR-01" }).RunId;
        SceneManager.LoadScene("Main");
        yield return null;
        yield return null;
        StoreManager.Instance.ReportProgress(runId, "soil", 10);
        StoreManager.Instance.ReportProgress(runId, "straw", 1);
        Assert.IsTrue(StoreManager.Instance.Settle(runId, out SettleResult _).Ok);
        Assert.AreEqual(100, UserManager.Instance.Gold);
        // 로비로 돌아와도 로비의 새 매니저가 진행을 덮어쓰지 않는다
        SceneManager.LoadScene("Lobby");
        yield return null;
        yield return null;
        Assert.AreEqual(1, Object.FindObjectsByType<StoreManager>().Length);
        Assert.AreEqual(100, UserManager.Instance.Gold);
        Assert.AreEqual(1, StoreManager.Instance.Day);
        yield return new ExitPlayMode();
    }

    // 실제 Play: 테스트 씬의 프리팹 참조, 도달 검산, 씬 이동 뒤 유지, 중복 제거
    [UnityTest]
    public IEnumerator PlayMode_ManagersSurviveSceneChange()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        Assert.AreEqual(975, UserManager.Instance.Gold);
        Assert.AreEqual(7, StoreManager.Instance.Day);
        GameObject original = StoreManager.Instance.gameObject;
        SceneManager.LoadScene("Main");
        yield return null;
        yield return null;
        Assert.AreEqual("Main", SceneManager.GetActiveScene().name);
        Assert.AreSame(original, StoreManager.Instance.gameObject);
        Object.Instantiate(original);
        yield return null;
        Assert.AreEqual(1, Object.FindObjectsByType<StoreManager>().Length);
        Assert.AreEqual(975, UserManager.Instance.Gold);
        Assert.AreEqual(7, StoreManager.Instance.Day);
        yield return new ExitPlayMode();
    }

    [Test]
    public void ShopCsvDrivesMixedPricesAndAtomicSpending()
    {
        SerializedObject settings = new SerializedObject(store);
        SerializedProperty source = settings.FindProperty("shopData");
        TextAsset original = (TextAsset)source.objectReferenceValue;
        GameObject managers = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Managers/EconomyManagers.prefab");
        Assert.AreEqual(ShopCsv, AssetDatabase.GetAssetPath(new SerializedObject(managers.GetComponent<StoreManager>()).FindProperty("shopData").objectReferenceValue));
        string[] goldItems = EconomyCatalog.ItemList.Select(_item => _item.Id + _item.Price).ToArray();
        UseShop(ShopCsv);
        settings.Update();
        Assert.AreEqual(16, EconomyCatalog.ItemList.Count(_item => !_item.Starter));
        Assert.IsTrue(EconomyCatalog.ItemList.All(_item => _item.Price == 0), "의뢰 보상인 은화로만 판매한다");
        CollectionAssert.AreEqual(goldItems, EconomyCatalog.ItemList.Select(_item => _item.Id + _item.SilverPrice), "검산용 표와 가격 숫자가 같다");
        string data = original.text.Replace("\"60\",\"0\"", "\"37\",\"4\"").Replace("넓은 빗자루", "시험 빗자루");
        TextAsset sample = new TextAsset(data);
        try
        {
            source.objectReferenceValue = sample;
            settings.ApplyModifiedPropertiesWithoutUndo();
            store.StartNewGame();
            Assert.AreEqual("시험 빗자루", EconomyCatalog.Items["BR-02"].Name);
            StringAssert.Contains(",", EconomyCatalog.Items["BR-02"].Effect);
            Inject(user, "Gold", 80);
            Inject(user, "Silver", 3);
            Assert.AreEqual(EPurchaseFailReason.Silver, store.Purchase("BR-02").Reason);
            Assert.AreEqual(80, user.Gold);
            Assert.AreEqual(3, user.Silver);
            Assert.IsFalse(user.Has("BR-02"));
            Assert.IsEmpty(store.Ledger);
            Inject(user, "Silver", 6);
            Assert.IsTrue(store.Purchase("BR-02").Ok);
            Assert.AreEqual(43, user.Gold);
            Assert.AreEqual(2, user.Silver);
            Assert.AreEqual(2, store.Ledger.Count);
            Assert.AreEqual(store.Ledger[0].Key, store.Ledger[1].Key);
            Assert.AreEqual(ECurrency.Silver, store.Ledger[1].Currency);
            Assert.AreEqual(-4, store.Ledger[1].Delta);
            Assert.IsFalse(store.Purchase("BR-02").Ok);
            Assert.AreEqual(2, user.Silver);
        }
        finally
        {
            source.objectReferenceValue = original;
            settings.ApplyModifiedPropertiesWithoutUndo();
            store.StartNewGame();
            Object.DestroyImmediate(sample);
        }
    }

    [Test]
    public void SilverOnlyPurchaseUsesOneLedgerEntry()
    {
        var source = new SerializedObject(store).FindProperty("shopData");
        var csv = (TextAsset)source.objectReferenceValue;
        var sample = new TextAsset(csv.text.Replace("\"60\",\"0\"", "\"0\",\"3\""));
        try
        {
            source.objectReferenceValue = sample;
            source.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            store.StartNewGame();
            Inject(user, "Silver", 3);
            Assert.IsTrue(store.Purchase("BR-02").Ok);
            Assert.AreEqual(0, user.Gold);
            Assert.AreEqual(0, user.Silver);
            Assert.AreEqual(1, store.Ledger.Count);
            Assert.AreEqual(ECurrency.Silver, store.Ledger[0].Currency);
            Assert.AreEqual(-3, store.Ledger[0].Delta);
        }
        finally
        {
            source.objectReferenceValue = csv;
            source.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            store.StartNewGame();
            Object.DestroyImmediate(sample);
        }
    }
}
