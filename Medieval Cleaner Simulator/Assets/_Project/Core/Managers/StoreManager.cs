using System;
using System.Collections.Generic;
using System.Linq;
using Core.Managers;
using UniRx;
using UnityEngine;

// 경제 전체(가격, 의뢰, 작업일, 월세, 장부)를 관리하고 구매와 정산을 처리한다.
// 모든 동작은 검사를 끝낸 뒤 한 번에 반영한다. 실패하면 금화, 보유품, 장부가 그대로 남는다.
// 기준: features/systems.md의 ECO-01과 계약 원장
public sealed class StoreManager : MonoBehaviour
{
    public static StoreManager Instance { get; private set; }

    [SerializeField] private UserManager user;
    [SerializeField] private TextAsset shopData;
    [SerializeField] private AudioSource purchaseSound;
    [SerializeField] private AudioSource saleSound;
    [SerializeField] private TextAsset licenseData;
    [SerializeField] private TextAsset valuableData;
    [SerializeField] private InventoryManager inventory;
    [SerializeField] private QuestManager quest;

    // 판매가는 구매가의 절반이고 소수점은 버린다
    private const int SaleDivisor = 2;
    private List<LedgerRow> ledger => user.Progress.Ledger;
    private readonly Dictionary<int, SettleResult> settled = new Dictionary<int, SettleResult>();
    private readonly Subject<Unit> changed = new Subject<Unit>();
    private readonly Subject<string> purchased = new Subject<string>();
    private readonly Subject<SettleResult> settlements = new Subject<SettleResult>();
    // 새 게임 전의 지연된 진행·취소 요청이 새 계약에 적용되지 않도록 번호를 이어 간다.
    private int nextRunId = 1;


    public int Day { get => user.Progress.Day; private set => user.Progress.Day = value; }
    public EContractPhase Phase { get; private set; }
    // 진행 중인 의뢰. 없으면 null
    public ContractRun Run { get; private set; }
    public IReadOnlyList<LedgerRow> Ledger => ledger;

    // UserManager와 StoreManager가 모두 반영된 뒤 발행한다
    public IObservable<Unit> Changed => changed;
    public IObservable<string> Purchased => purchased;
    public IObservable<SettleResult> Settled => settlements;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        StartNewGame();
    }

    private void OnDestroy()
    {
        changed.Dispose();
        purchased.Dispose();
        settlements.Dispose();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void StartNewGame()
    {
        EconomyCatalog.LoadLicenses(licenseData.text);
        EconomyCatalog.LoadValuables(valuableData.text);
        EconomyCatalog.LoadShop(shopData.text);
        UserProgress next = user.PrepareNewGame();
        settled.Clear();
        Phase = EContractPhase.Base;
        Run = null;
        user.ResetToStart(next);
        quest.ResetProgress();
        NotifyChanged();
    }

    // ---------- 상점 ----------

    // 검사 순서: 장소, 소유 한도, 자격, 보관 칸(소모품은 가방 칸), 금화, 은화
    public PurchaseResult CheckPurchase(string _itemId)
    {
        if (string.IsNullOrEmpty(_itemId) || !EconomyCatalog.Items.TryGetValue(_itemId, out ItemDef item) || item.Kind == EItemKind.Valuable)
        {
            return Reject(EPurchaseFailReason.NotReady, "상품 정보를 확인할 수 없습니다");
        }
        if (Phase != EContractPhase.Base)
        {
            return Reject(EPurchaseFailReason.Place, "구매는 거점에서만 가능합니다");
        }
        int limit = item.Kind == EItemKind.Consumable ? EconomyConfig.CleanerStack : 1;
        bool atLimit = item.Kind == EItemKind.Consumable ? user.CountOf(_itemId) >= limit : user.Has(_itemId);
        if (item.Starter || atLimit)
        {
            return Reject(EPurchaseFailReason.Limit, "이미 보유 한도입니다 (최대 " + limit + ")");
        }
        if (item.License != "" && !user.HasLicense(item.License))
        {
            return Reject(EPurchaseFailReason.License, EconomyCatalog.Licenses[item.License].Name + " 자격 필요");
        }
        if (item.Kind == EItemKind.Consumable && !inventory.CanAdd(_itemId))
        {
            return Reject(EPurchaseFailReason.Storage, InventoryManager.FullMessage);
        }
        if (item.Kind == EItemKind.Equipment && user.CountOf(_itemId) == 0 && user.DepotUsed >= user.DepotCapacity)
        {
            return Reject(EPurchaseFailReason.Storage, "거점 보관 칸 부족 (" + user.DepotUsed + "/" + user.DepotCapacity + ")");
        }
        if (user.Gold < item.Price)
        {
            PurchaseResult result = Reject(EPurchaseFailReason.Gold, "금화 부족 (부족액 " + (item.Price - user.Gold) + ")");
            result.Shortfall = item.Price - user.Gold;
            return result;
        }
        if (user.Silver < item.SilverPrice)
        {
            int shortage = item.SilverPrice - user.Silver;
            PurchaseResult result = Reject(EPurchaseFailReason.Silver, $"은화 부족 (부족액 {shortage})");
            result.Shortfall = shortage;
            return result;
        }
        return new PurchaseResult { Price = item.Price, SilverPrice = item.SilverPrice };
    }

    public PurchaseResult Purchase(string _itemId)
    {
        PurchaseResult result = CheckPurchase(_itemId);
        if (!result.Ok)
        {
            return result;
        }
        ItemDef item = EconomyCatalog.Items[_itemId];
        int gold = user.Gold;
        int silver = user.Silver;
        if (!user.TrySpend(result.Price, result.SilverPrice))
        {
            return CheckPurchase(_itemId);
        }
        if (item.Kind == EItemKind.Consumable)
        {
            inventory.Add(_itemId, 1);
        }
        else
        {
            user.ApplyPurchase(item);
        }
        string key = "buy-" + user.Progress.NextPurchase;
        if (result.Price > 0 || result.SilverPrice == 0)
        {
            ledger.Add(CreateRow(key, 1, Day, _itemId, ECurrency.Gold, gold, -result.Price, 0, item.Name));
        }
        if (result.SilverPrice > 0)
        {
            ledger.Add(CreateRow(key, result.Price > 0 ? 2 : 1, Day, _itemId, ECurrency.Silver, silver, -result.SilverPrice, 0, item.Name));
        }
        user.Progress.NextPurchase++;
        NotifyChanged();
        SoundManager.PlayUiEffect(purchaseSound);
        purchased.OnNext(_itemId);
        return result;
    }

    // 보유한 장비, 소모품, 귀중품만 거점에서 판다. 기본 지급품, 확장, 가구는 팔 수 없다.
    public bool CanSell(string _itemId)
    {
        if (string.IsNullOrEmpty(_itemId) || !EconomyCatalog.Items.TryGetValue(_itemId, out ItemDef item))
        {
            return false;
        }
        bool sellable = item.Kind == EItemKind.Equipment || (inventory.DataOf(_itemId)?.CanSell ?? false);
        if (!AtBase || !sellable || item.Starter || user.CountOf(_itemId) == 0)
        {
            return false;
        }
        (int gold, int silver) = SaleValue(item);
        return gold <= int.MaxValue - user.Gold && silver <= int.MaxValue - user.Silver;
    }

    // 의뢰 현장에 나가 있는 동안은 거점이 아니다
    internal bool AtBase => Phase == EContractPhase.Base && quest.Phase == EQuestPhase.Board;

    // 귀중품은 사는 값이 없어 자료에 적은 판매가를 그대로 준다
    public static (int Gold, int Silver) SaleValue(ItemDef _item)
    {
        if (_item.Kind == EItemKind.Valuable)
        {
            return (_item.Price, _item.SilverPrice);
        }
        return (_item.Price / SaleDivisor, _item.SilverPrice / SaleDivisor);
    }

    public bool Sell(string _itemId)
    {
        return Sell(_itemId, null);
    }

    // 가방에서 고른 칸의 물품 한 개를 판다. 확인하는 사이 그 칸의 물품이 바뀌었으면 팔지 않는다.
    internal bool SellSlot(int _slot, string _itemId)
    {
        return inventory.SlotAt(_slot).ItemId == _itemId && Sell(_itemId, _slot);
    }

    private bool Sell(string _itemId, int? _slot)
    {
        if (!CanSell(_itemId))
        {
            return false;
        }
        ItemDef item = EconomyCatalog.Items[_itemId];
        (int gold, int silver) = SaleValue(item);
        string key = "sell-" + user.Progress.NextSale;
        string note = item.Name + " 판매";
        if (gold > 0 || silver == 0)
        {
            ledger.Add(CreateRow(key, 1, Day, _itemId, ECurrency.Gold, user.Gold, gold, 0, note));
        }
        if (silver > 0)
        {
            ledger.Add(CreateRow(key, gold > 0 ? 2 : 1, Day, _itemId, ECurrency.Silver, user.Silver, silver, 0, note));
        }
        user.ApplySale(_itemId, _slot, gold, silver);
        user.Progress.NextSale++;
        NotifyChanged();
        SoundManager.PlayUiEffect(saleSound);
        return true;
    }

    // ---------- 라이선스 ----------

    // 검사 순서: 장소, 소유, 실습 준비, 레벨, 은화
    public PurchaseResult CheckLicense(string _licenseId)
    {
        if (string.IsNullOrEmpty(_licenseId) || !EconomyCatalog.Licenses.TryGetValue(_licenseId, out LicenseDef license))
        {
            return Reject(EPurchaseFailReason.NotReady, "라이선스 정보를 확인할 수 없습니다");
        }
        if (Phase != EContractPhase.Base)
        {
            return Reject(EPurchaseFailReason.Place, "구매는 거점에서만 가능합니다");
        }
        if (user.OwnsLicense(_licenseId))
        {
            return Reject(EPurchaseFailReason.Limit, "이미 구매한 라이선스입니다");
        }
        if (!license.Ready)
        {
            return Reject(EPurchaseFailReason.NotReady, "실습 준비 중 · 아직 구매할 수 없습니다");
        }
        if (user.Level < license.Level)
        {
            return Reject(EPurchaseFailReason.Level, $"레벨 {license.Level}부터 구매 가능 (현재 {user.Level})");
        }
        if (user.Silver < license.SilverPrice)
        {
            int shortage = license.SilverPrice - user.Silver;
            PurchaseResult result = Reject(EPurchaseFailReason.Silver, $"은화 부족 (부족액 {shortage})");
            result.Shortfall = shortage;
            return result;
        }
        return new PurchaseResult { SilverPrice = license.SilverPrice };
    }

    // 구매하면 실습이 열린다. 자격은 실습을 마쳐야 얻는다.
    public PurchaseResult PurchaseLicense(string _licenseId)
    {
        PurchaseResult result = CheckLicense(_licenseId);
        if (!result.Ok)
        {
            return result;
        }
        int silver = user.Silver;
        if (!user.TrySpend(0, result.SilverPrice))
        {
            return CheckLicense(_licenseId);
        }
        user.ApplyLicense(_licenseId);
        ledger.Add(CreateRow("buy-" + user.Progress.NextPurchase, 1, Day, _licenseId, ECurrency.Silver, silver, -result.SilverPrice, 0, EconomyCatalog.Licenses[_licenseId].Name + " 라이선스"));
        user.Progress.NextPurchase++;
        NotifyChanged();
        purchased.OnNext(_licenseId);
        return result;
    }

    // ---------- 의뢰 해금 ----------

    public List<UnlockCondition> UnlockConditions(string _contractId)
    {
        if (string.IsNullOrEmpty(_contractId) || !EconomyCatalog.ContractById.TryGetValue(_contractId, out ContractDef contract))
        {
            return new List<UnlockCondition> { new UnlockCondition { Label = "의뢰", Current = "미등록", Required = "등록", Met = false } };
        }
        return UnlockConditions(contract, user.Reputation);
    }

    public bool IsUnlocked(string _contractId)
    {
        return UnlockConditions(_contractId).All(_condition => _condition.Met);
    }

    private List<UnlockCondition> UnlockConditions(ContractDef _contract, int _reputation)
    {
        RegionDef region = EconomyCatalog.Regions[_contract.Region];
        RegionDef grade = EconomyCatalog.Grades[_contract.Grade];
        int required = Math.Max(_contract.MinRep, Math.Max(region.MinRep, grade.MinRep));
        List<UnlockCondition> conditions = new List<UnlockCondition>();
        conditions.Add(new UnlockCondition { Label = "평판", Current = _reputation.ToString(), Required = required.ToString(), Met = _reputation >= required });
        if (region.NeedsDepot || grade.NeedsDepot)
        {
            bool expanded = user.DepotLevel > 0;
            conditions.Add(new UnlockCondition { Label = "거점 확장", Current = expanded ? "확장" : "기본", Required = "확장", Met = expanded });
        }
        return conditions;
    }

    private List<string> UnlockedIds(int _reputation)
    {
        return EconomyCatalog.Contracts.Where(_contract => UnlockConditions(_contract, _reputation).All(_condition => _condition.Met)).Select(_contract => _contract.Id).ToList();
    }

    // ---------- 의뢰 수락과 작업 ----------

    // 수락 전에 적재 화면에서 미리 검사할 때도 사용한다
    public ActionResult CheckLoadout(string _contractId, IReadOnlyCollection<string> _equipment, int _cleaner = 0)
    {
        ActionResult result = new ActionResult();
        if (string.IsNullOrEmpty(_contractId) || !EconomyCatalog.ContractById.TryGetValue(_contractId, out ContractDef contract))
        {
            result.Errors.Add("의뢰 정보를 확인할 수 없습니다");
            return result;
        }
        if (_equipment == null)
        {
            result.Errors.Add("장비 목록을 확인할 수 없습니다");
            return result;
        }
        if (_equipment.Distinct().Count() != _equipment.Count)
        {
            result.Errors.Add("같은 장비를 두 번 담을 수 없습니다");
        }
        foreach (string id in _equipment)
        {
            if (string.IsNullOrEmpty(id) || !EconomyCatalog.Items.TryGetValue(id, out ItemDef item))
            {
                result.Errors.Add("장비 정보를 확인할 수 없습니다");
                continue;
            }
            if (item.Kind != EItemKind.Equipment || !user.Has(id))
            {
                result.Errors.Add("가져갈 수 없는 장비: " + item.Name);
            }
        }
        if (_cleaner < 0 || _cleaner > user.CountOf(EconomyConfig.CleanerId))
        {
            result.Errors.Add("세정제 수량이 보유량과 맞지 않습니다");
        }
        int slots = _equipment.Count + (_cleaner > 0 ? 1 : 0);
        if (slots > user.CarryCapacity)
        {
            result.Errors.Add("적재 초과 (" + slots + "/" + user.CarryCapacity + "칸)");
        }
        // 그룹마다 하나 이상의 도구가 필요하다
        foreach (string[] group in contract.Tools.Where(_group => !_group.Any(_equipment.Contains)))
        {
            result.Errors.Add("필요 장비 미적재: " + string.Join(" 또는 ", group.Select(_id => EconomyCatalog.Items[_id].Name)));
        }
        return result;
    }

    public ActionResult Accept(string _contractId, IReadOnlyCollection<string> _equipment, int _cleaner = 0)
    {
        ActionResult result = new ActionResult();
        if (Phase != EContractPhase.Base || quest.Phase != EQuestPhase.Board)
        {
            result.Errors.Add("이미 진행 중인 의뢰가 있습니다");
            return result;
        }
        if (!IsUnlocked(_contractId))
        {
            result.Errors.Add("잠긴 의뢰입니다");
            return result;
        }
        result = CheckLoadout(_contractId, _equipment, _cleaner);
        if (!result.Ok)
        {
            return result;
        }
        nextRunId = Math.Max(nextRunId, user.Progress.NextRun);
        Run = new ContractRun(nextRunId, EconomyCatalog.ContractById[_contractId], _equipment, _cleaner);
        Phase = EContractPhase.Field;
        result.RunId = nextRunId;
        nextRunId++;
        NotifyChanged();
        return result;
    }

    // 청소 기능이 목표의 현재 누적량을 알린다. 끝난 의뢰에서 늦게 온 알림은 번호가 달라 무시된다.
    public bool ReportProgress(int _runId, string _targetId, int _amount)
    {
        if (!IsCurrentRun(_runId))
        {
            return false;
        }
        TargetDef target = Run.Contract.Targets.FirstOrDefault(_target => _target.Id == _targetId);
        if (target == null)
        {
            return false;
        }
        int amount = Math.Max(0, Math.Min(target.Amount, _amount));
        if (amount != Run.ProgressOf(_targetId))
        {
            Run.SetProgress(_targetId, amount);
            NotifyChanged();
        }
        return true;
    }

    public bool UseCleaner(int _runId)
    {
        if (!IsCurrentRun(_runId) || Run.CleanerUsed >= Run.CleanerTaken)
        {
            return false;
        }
        Run.CleanerUsed++;
        NotifyChanged();
        return true;
    }

    // 진행량과 세정제 사용을 버리고 수락 직전으로 돌아간다. 금화와 작업일은 그대로다.
    public bool Abandon(int _runId)
    {
        if (!IsCurrentRun(_runId))
        {
            return false;
        }
        Run = null;
        Phase = EContractPhase.Base;
        NotifyChanged();
        return true;
    }

    private bool IsCurrentRun(int _runId)
    {
        return Phase == EContractPhase.Field && Run.RunId == _runId;
    }

    // ---------- 정산 ----------

    // 순서: 보수, 작업일 +1, 월세. 같은 번호로 다시 부르면 저장된 결과를 돌려주고 다시 지급하지 않는다.
    public ActionResult Settle(int _runId, out SettleResult _result)
    {
        ActionResult outcome = new ActionResult { RunId = _runId };
        if (settled.TryGetValue(_runId, out _result))
        {
            return outcome;
        }
        if (!IsCurrentRun(_runId))
        {
            outcome.Errors.Add("현재 진행 중인 의뢰가 아닙니다");
            return outcome;
        }
        ContractDef contract = Run.Contract;
        foreach (TargetDef target in contract.Targets.Where(_target => _target.Required && !IsDone(_target)))
        {
            outcome.Errors.Add(target.Label + " " + Run.ProgressOf(target.Id) + "/" + target.Amount);
        }
        if (!outcome.Ok)
        {
            return outcome;
        }

        List<TargetDef> bonuses = contract.Targets.Where(_target => !_target.Required && IsDone(_target)).ToList();
        int bonusGold = bonuses.Sum(_target => _target.BonusGold);
        int repDelta = contract.Rep + bonuses.Sum(_target => _target.BonusRep);
        int startGold = user.Gold;
        int startReputation = user.Reputation;
        int rewardGold = contract.Gold + bonusGold;
        if (rewardGold > int.MaxValue - startGold || repDelta > int.MaxValue - startReputation)
        {
            outcome.Errors.Add("보상 수량이 허용 범위를 벗어났습니다");
            return outcome;
        }
        List<string> unlockedBefore = UnlockedIds(startReputation);
        string key = "run-" + _runId;
        List<LedgerRow> rows = new List<LedgerRow>();
        int gold = startGold;
        int day = Day;

        void Record(string _item, int _delta, int _repDelta, string _note)
        {
            rows.Add(CreateRow(key, rows.Count + 1, day, _item, ECurrency.Gold, gold, _delta, _repDelta, _note));
            gold += _delta;
        }

        Record(contract.Id, rewardGold, repDelta, bonusGold > 0 ? "기본 " + contract.Gold + " + 추가 " + bonusGold : "기본 보수");
        day++;

        int rentPaid = 0;
        if (day % EconomyConfig.MonthDays == 0)
        {
            int month = day / EconomyConfig.MonthDays;
            rentPaid = MonthlyRent(gold);
            Record("RENT-M" + month, -rentPaid, 0, month + "월 월세 " + EconomyConfig.RentPercent + "%");
        }

        user.ApplySettlement(gold, startReputation + repDelta, Run.CleanerUsed);
        ledger.AddRange(rows);
        Day = day;
        Run = null;
        Phase = EContractPhase.Result;
        _result = new SettleResult
        {
            RunId = _runId,
            Contract = contract,
            Day = day,
            StartGold = startGold,
            BonusGold = bonusGold,
            RentPaid = rentPaid,
            EndGold = gold,
            StartReputation = startReputation,
            EndReputation = user.Reputation,
            NewlyUnlocked = UnlockedIds(user.Reputation).Except(unlockedBefore).ToList(),
        };
        settled[_runId] = _result;
        NotifyChanged();
        settlements.OnNext(_result);
        user.NotifyRewardCompleted();
        return outcome;
    }

    // 결과 화면을 닫고 거점으로 돌아간다
    public void CloseResult()
    {
        if (Phase == EContractPhase.Result)
        {
            Phase = EContractPhase.Base;
            NotifyChanged();
        }
    }

    private bool IsDone(TargetDef _target)
    {
        return Run.ProgressOf(_target.Id) >= _target.Amount;
    }

    // ---------- 의뢰서 ----------

    // 현장에서 찾은 귀중품을 가방에 넣고 바로 저장한다. 의뢰 단계는 바꾸지 않는다.
    // 주운 번호를 함께 적어 두어 포기하거나 게임을 껐다 켜도 같은 물건을 다시 줍지 못한다.
    internal bool PickFind(int _index)
    {
        QuestValuables finds = quest.Finds;
        bool inField = quest.Phase == EQuestPhase.Working || quest.Phase == EQuestPhase.Ready;
        if (!inField || finds == null || !finds.IsWaiting(_index))
        {
            return false;
        }
        string id = finds.IdOf(_index);
        if (!inventory.Add(id, 1))
        {
            inventory.Notify(InventoryManager.FullMessage);
            return false;
        }
        finds.Pick(_index);
        user.RecordFind(quest.Current.Id, _index);
        NotifyChanged();
        inventory.Notify("가방에 넣음 · " + finds.NameOf(_index));
        return true;
    }

    // 은화를 지급하고 의뢰서를 목록에서 뺀다. 빠진 의뢰서는 다시 지급하지 않는다.
    // 금화 계약 작업일은 유지하고 경험치로 오른 평판만 장부에 기록한다.
    public ActionResult CompleteQuestLetter(string _letterId)
    {
        ActionResult result = new ActionResult();
        QuestLetter letter = user.QuestLetters.FirstOrDefault(_letter => _letter.Id == _letterId);
        if (letter == null)
        {
            result.Errors.Add("받지 않은 의뢰서입니다");
            return result;
        }
        QuestValuables finds = quest.Finds;
        bool returning = finds != null && finds.Settlement == EFindSettlement.Return;
        int reputation = returning ? finds.Reputation : 0;
        if (!user.CanApplyQuestReward(letter, reputation))
        {
            result.Errors.Add("보상 수량이 허용 범위를 벗어났습니다");
            return result;
        }
        if (quest.Phase != EQuestPhase.Ready || quest.Current != letter)
        {
            result.Errors.Add("아직 완료할 수 없는 의뢰입니다");
            return result;
        }
        quest.TryFinish(letter);
        if (returning)
        {
            foreach (string id in finds.PickedIds)
            {
                user.RemoveFromBag(id);
            }
        }
        user.ClearFinds(letter.Id);
        int before = user.Silver;
        int previousReputation = user.GetReputation();
        user.ApplyQuestReward(letter, reputation);
        int reputationDelta = user.GetReputation() - previousReputation - reputation;
        string key = "quest-" + user.Progress.NextQuest;
        ledger.Add(CreateRow(key, 1, Day, letter.Id, ECurrency.Silver, before, letter.RewardSilver, reputationDelta, letter.Title));
        if (finds != null && finds.Picked > 0)
        {
            ledger.Add(CreateRow(key, 2, Day, letter.Id, ECurrency.Silver, before + letter.RewardSilver, 0, reputation, finds.Receipt));
        }
        user.Progress.NextQuest++;
        quest.NotifyProgress();
        NotifyChanged();
        user.NotifyRewardCompleted();
        return result;
    }

    // ---------- 예정 지출 ----------

    private static int MonthlyRent(int _gold)
    {
        return (int)((long)_gold * EconomyConfig.RentPercent / 100);
    }

    public UpcomingCosts Upcoming()
    {
        return new UpcomingCosts
        {
            NextRentDay = (Day / EconomyConfig.MonthDays + 1) * EconomyConfig.MonthDays,
            RentPercent = EconomyConfig.RentPercent,
        };
    }

    private void NotifyChanged()
    {
        user.NotifyChanged();
        changed.OnNext(Unit.Default);
    }

    private static PurchaseResult Reject(EPurchaseFailReason _reason, string _message)
    {
        return new PurchaseResult { Reason = _reason, Message = _message };
    }

    private static LedgerRow CreateRow(string _key, int _seq, int _day, string _item, ECurrency _currency, int _before, int _delta, int _repDelta, string _note)
    {
        return new LedgerRow { Key = _key, Seq = _seq, Day = _day, Item = _item, Currency = _currency, Before = _before, Delta = _delta, After = _before + _delta, RepDelta = _repDelta, Note = _note };
    }
}
