using System;
using System.Collections.Generic;
using System.Linq;
using UniRx;
using UnityEngine;

// 유저가 가진 것(금화, 은화, 의뢰서, 평판, 장비, 가구, 확장 단계)을 관리한다.
// 재화와 보유품은 장부와 함께 바뀌어야 하므로 구매와 정산은 StoreManager를 호출한다.
public sealed class UserManager : MonoBehaviour
{
    internal const double ExperiencePerReputation = 100d;
    public static UserManager Instance { get; private set; }

    private UserProgress progress = new UserProgress();
    private UserProgressFile progressFile;
    private bool savePending;
    internal UserProgress Progress => progress;
    internal bool SavePending => savePending;
    internal UserProgressFile ProgressFile => progressFile;
    private readonly Subject<Unit> changed = new Subject<Unit>();

    private readonly Subject<Unit> gameReset = new Subject<Unit>();
    private readonly Subject<bool> rewardCompleted = new Subject<bool>();

    public int Gold { get => progress.Gold; private set => progress.Gold = value; }
    public int Silver { get => progress.Silver; private set => progress.Silver = value; }
    public int Reputation { get => progress.Reputation; private set => progress.Reputation = value; }
    // 라이선스의 요구 레벨. 평판 0이 레벨 1이다
    public int Level => Reputation == int.MaxValue ? int.MaxValue : Reputation + 1;
    public int HomeTier { get => progress.HomeTier; private set => progress.HomeTier = value; }
    public int DepotLevel { get => progress.DepotLevel; private set => progress.DepotLevel = value; }
    public bool HasCart { get => progress.HasCart; private set => progress.HasCart = value; }

    // 받은 순서대로 보관한 의뢰서. 완료하면 목록에서 빠진다
    public IReadOnlyList<QuestLetter> QuestLetters => progress.QuestLetters;
    public IReadOnlyDictionary<string, int> Items => progress.Items;
    public IReadOnlyDictionary<string, int?> Furniture => progress.Furniture;

    // 장비만 종류당 한 칸을 쓴다. 소모품과 귀중품은 가방(Inventory)에 있어 세지 않는다
    public int DepotUsed => progress.Items.Count(_pair => _pair.Value > 0);
    public int DepotCapacity => EconomyConfig.DepotSlots[DepotLevel];
    public int CarryCapacity => EconomyConfig.CarrySlots + (HasCart ? EconomyConfig.CartSlots : 0);
    public int HomeCells => EconomyConfig.HomeCells[HomeTier];

    // 유저 정보가 모두 반영된 뒤 한 번 발행한다
    public IObservable<Unit> Changed => changed;

    internal IObservable<Unit> GameReset => gameReset;
    public IObservable<bool> RewardCompleted => rewardCompleted;

    internal void NotifyRewardCompleted()
    {
        rewardCompleted.OnNext(true);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        progressFile?.Dispose();
        changed.Dispose();
        gameReset.Dispose();
        rewardCompleted.Dispose();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public int GetReputation()
    {
        return Reputation;
    }

    public double GetEXP()
    {
        return progress.Experience;
    }

    public void AddReputation(int _amount)
    {
        if (_amount < 0 || _amount > int.MaxValue - Reputation)
        {
            throw new ArgumentOutOfRangeException(nameof(_amount));
        }
        if (_amount == 0)
        {
            return;
        }
        Reputation += _amount;
        NotifyChanged();
    }

    public void AddEXP(double _amount)
    {
        AddEXP(_amount, true);
    }

    // 의뢰 보상은 장부까지 반영한 뒤 StoreManager에서 한 번만 알린다.
    private void AddEXP(double _amount, bool _notify)
    {
        double total = progress.Experience + _amount;
        if (double.IsNaN(_amount) || double.IsInfinity(_amount) || _amount < 0d || double.IsInfinity(total))
        {
            throw new ArgumentOutOfRangeException(nameof(_amount));
        }
        double gainedReputation = Math.Floor(total / ExperiencePerReputation);
        if (gainedReputation > int.MaxValue - Reputation)
        {
            throw new ArgumentOutOfRangeException(nameof(_amount));
        }
        if (_amount == 0d)
        {
            return;
        }
        progress.Experience = total % ExperiencePerReputation;
        Reputation += (int)gainedReputation;
        if (_notify)
        {
            NotifyChanged();
        }
    }

    public int CountOf(string _itemId)
    {
        return progress.Items.TryGetValue(_itemId, out int count) ? count : progress.Inventory.CountOf(_itemId);
    }

    // 장비, 소모품, 가구, 확장을 구분하지 않고 보유 여부를 답한다
    public bool Has(string _itemId)
    {
        switch (_itemId)
        {
            case EconomyConfig.CartId:
            {
                return HasCart;
            }
            case EconomyConfig.DepotId:
            {
                return DepotLevel > 0;
            }
            case EconomyConfig.HomeId:
            {
                return HomeTier > 0;
            }
            default:
            {
                return CountOf(_itemId) > 0 || progress.Furniture.ContainsKey(_itemId);
            }
        }
    }

    public bool OwnsLicense(string _licenseId)
    {
        return !string.IsNullOrEmpty(_licenseId) && progress.Trainings.ContainsKey(_licenseId);
    }

    // 구매만 하고 실습을 마치지 않은 라이선스는 거짓이다
    public bool HasLicense(string _licenseId)
    {
        return progress.Licenses.Contains(_licenseId);
    }

    public int TrainedSteps(string _licenseId)
    {
        return !string.IsNullOrEmpty(_licenseId) && progress.Trainings.TryGetValue(_licenseId, out HashSet<int> steps) ? steps.Count : 0;
    }

    public bool IsStepTrained(string _licenseId, int _step)
    {
        return !string.IsNullOrEmpty(_licenseId) && progress.Trainings.TryGetValue(_licenseId, out HashSet<int> steps) && steps.Contains(_step);
    }

    // 실습 단계를 기록하고, 모든 단계를 마치면 자격을 준다. 재교육처럼 이미 마친 단계는 바꾸지 않는다.
    public bool CompleteTrainingStep(string _licenseId, int _step)
    {
        return CompleteTrainingStep(_licenseId, _step, null);
    }

    private bool CompleteTrainingStep(string _licenseId, int _step, string _control)
    {
        if (string.IsNullOrEmpty(_licenseId) || !progress.Trainings.TryGetValue(_licenseId, out var trained) ||
            !EconomyCatalog.Licenses.TryGetValue(_licenseId, out var license) || _step < 0 || _step >= license.Steps.Count)
        {
            return false;
        }
        bool learned = !string.IsNullOrEmpty(_control) && progress.Controls.Add(_control);
        if (!trained.Add(_step))
        {
            if (learned)
            {
                SaveProgress();
            }
            return false;
        }
        if (trained.Count == license.Steps.Count)
        {
            progress.Licenses.Add(_licenseId);
        }
        NotifyChanged();
        return true;
    }

    internal int OwnedQuantity(string _itemId)
    {
        return Has(_itemId) ? Math.Max(1, CountOf(_itemId)) : 0;
    }

    internal void RecordTraining(string _licenseId, int _step, string _control)
    {
        CompleteTrainingStep(_licenseId, _step, _control);
    }

    public bool KnowsControl(string _control)
    {
        return progress.Controls.Contains(_control);
    }

    public void LearnControl(string _control)
    {
        if (progress.Controls.Add(_control))
        {
            SaveProgress();
        }
    }

    public bool HasQuestLetter(string _letterId)
    {
        return progress.QuestLetters.Any(_letter => _letter.Id == _letterId);
    }

    public ActionResult AddQuestLetter(QuestLetter _letter)
    {
        ActionResult result = new ActionResult();
        if (_letter == null || string.IsNullOrEmpty(_letter.Id) || (progressFile != null && !progressFile.ContainsLetter(_letter.Id)))
        {
            result.Errors.Add("의뢰서 번호를 확인할 수 없습니다");
            return result;
        }
        if (HasQuestLetter(_letter.Id))
        {
            result.Errors.Add("이미 받은 의뢰서입니다");
            return result;
        }
        progress.QuestLetters.Add(_letter);
        NotifyChanged();
        return result;
    }

    // 배치와 회수는 금화를 다시 쓰지 않는다
    internal ActionResult ToggleFurniture(string _itemId)
    {
        if (progress.Furniture.TryGetValue(_itemId, out int? current) && current.HasValue)
        {
            return RetrieveFurniture(_itemId);
        }
        for (int cell = 0; cell < HomeCells; cell++)
        {
            if (!progress.Furniture.ContainsValue(cell))
            {
                return PlaceFurniture(_itemId, cell);
            }
        }
        ActionResult result = new ActionResult();
        result.Errors.Add("집에 빈칸이 없습니다");
        return result;
    }

    public ActionResult PlaceFurniture(string _itemId, int _cell)
    {
        ActionResult result = new ActionResult();
        if (!progress.Furniture.ContainsKey(_itemId))
        {
            result.Errors.Add("보유하지 않은 가구입니다");
        }
        else if (_cell < 0 || _cell >= HomeCells)
        {
            result.Errors.Add("집 안 허용 공간이 아닙니다");
        }
        else if (progress.Furniture.Any(_pair => _pair.Key != _itemId && _pair.Value == _cell))
        {
            result.Errors.Add("다른 가구가 놓인 자리입니다");
        }
        else
        {
            progress.Furniture[_itemId] = _cell;
            NotifyChanged();
        }
        return result;
    }

    public ActionResult RetrieveFurniture(string _itemId)
    {
        ActionResult result = new ActionResult();
        if (!progress.Furniture.ContainsKey(_itemId))
        {
            result.Errors.Add("보유하지 않은 가구입니다");
            return result;
        }
        progress.Furniture[_itemId] = null;
        NotifyChanged();
        return result;
    }

    // 아래 메서드는 StoreManager 전용이다. 장부까지 반영한 뒤 StoreManager가 NotifyChanged를 부른다.

    // 새 프로필 기록이 끝난 뒤에만 기존 사용자와 장부를 교체한다.
    internal UserProgress PrepareNewGame()
    {
        UserProgress next = new UserProgress();
        foreach (ItemDef item in EconomyCatalog.ItemList.Where(_item => _item.Starter))
        {
            next.Items[item.Id] = 1;
        }
        if (progressFile != null)
        {
            if (progressFile.Blocked || progressFile.NeedsReset)
            {
                throw new System.IO.IOException("저장 준비가 필요합니다.");
            }
            progressFile.Save(next);
        }
        return next;
    }

    internal void ResetToStart(UserProgress _next)
    {
        progress = _next;
        savePending = false;
        gameReset.OnNext(Unit.Default);
    }

    // 두 통화 모두 결제 가능한 경우에만 한 번에 차감한다.
    internal bool TrySpend(int _gold, int _silver)
    {
        if (_gold < 0 || _silver < 0 || Gold < _gold || Silver < _silver)
        {
            return false;
        }
        Gold -= _gold;
        Silver -= _silver;
        return true;
    }

    internal void ApplyPurchase(ItemDef _item)
    {
        switch (_item.Kind)
        {
            case EItemKind.Furniture:
            {
                progress.Furniture[_item.Id] = null;
                break;
            }
            case EItemKind.Upgrade:
            {
                ApplyUpgrade(_item.Id);
                break;
            }
            default:
            {
                progress.Items[_item.Id] = CountOf(_item.Id) + 1;
                break;
            }
        }
    }

    internal void ApplyLicense(string _licenseId)
    {
        progress.Trainings.Add(_licenseId, new HashSet<int>());
    }

    // 가방에서 고른 칸이 있으면 그 칸에서 줄인다. 상점 화면처럼 칸을 고르지 않으면 null이다.
    internal void ApplySale(string _itemId, int? _slot, int _gold, int _silver)
    {
        if (_slot.HasValue)
        {
            progress.Inventory.RemoveAt(_slot.Value, 1);
        }
        else if (progress.Items.ContainsKey(_itemId))
        {
            progress.Items[_itemId]--;
        }
        else
        {
            progress.Inventory.Remove(_itemId, 1);
        }
        Gold += _gold;
        Silver += _silver;
    }

    internal bool UseFieldCleaner(FloorDirt _target)
    {
        if (!_target || !_target.CanUseCleaner || CountOf(EconomyConfig.CleanerId) <= 0 ||
            !QuestManager.Instance || QuestManager.Instance.Phase != EQuestPhase.Working)
        {
            return false;
        }
        if (!_target.Clean(ToolWheel.ETool.Brush, 1f))
        {
            return false;
        }
        progress.Inventory.Remove(EconomyConfig.CleanerId, 1);
        NotifyChanged();
        return true;
    }

    // 의뢰를 마치기 전에 주운 귀중품의 번호
    internal IReadOnlyCollection<int> PickedFinds(string _letterId)
    {
        return progress.PickedFinds.TryGetValue(_letterId, out HashSet<int> picked) ? picked : (IReadOnlyCollection<int>)Array.Empty<int>();
    }

    internal void RecordFind(string _letterId, int _index)
    {
        if (!progress.PickedFinds.TryGetValue(_letterId, out HashSet<int> picked))
        {
            picked = new HashSet<int>();
            progress.PickedFinds.Add(_letterId, picked);
        }
        picked.Add(_index);
    }

    internal void ClearFinds(string _letterId)
    {
        progress.PickedFinds.Remove(_letterId);
    }

    // 주인에게 돌려준 물건을 가방에서 뺀다
    internal void RemoveFromBag(string _itemId)
    {
        progress.Inventory.Remove(_itemId, 1);
    }

    internal void ApplySettlement(int _gold, int _reputation, int _cleanerUsed)
    {
        Gold = _gold;
        Reputation = _reputation;
        if (_cleanerUsed > 0)
        {
            progress.Inventory.Remove(EconomyConfig.CleanerId, _cleanerUsed);
        }
    }

    internal bool CanApplyQuestReward(QuestLetter _letter, int _reputation)
    {
        return _letter.RewardSilver >= 0 && _letter.RewardSilver <= int.MaxValue - Silver
            && _letter.RewardXp >= 0 && Math.Floor((progress.Experience + _letter.RewardXp) / ExperiencePerReputation) + _reputation <= int.MaxValue - Reputation;
    }

    internal bool RemoveQuestLetter(QuestLetter _letter)
    {
        return progress.QuestLetters.Remove(_letter);
    }

    internal void ApplyQuestReward(QuestLetter _letter, int _reputation = 0)
    {
        RemoveQuestLetter(_letter);
        Silver += _letter.RewardSilver;
        Reputation += _reputation;
        AddEXP(_letter.RewardXp, false);
    }

    internal void OpenProgress(string _directory, IReadOnlyList<QuestLetter> _letters)
    {
        if (progressFile != null)
        {
            return;
        }
        progressFile = new UserProgressFile(_directory, _letters);
        UserProgress loaded = progressFile.Open();
        if (loaded != null)
        {
            progress = loaded;
            gameReset.OnNext(Unit.Default);
            changed.OnNext(Unit.Default);
        }
    }

    internal void RetrySave()
    {
        if (savePending)
        {
            SaveProgress();
        }
    }

    internal void FinishTutorial()
    {
        if (!progress.TutorialDone)
        {
            progress.TutorialDone = true;
            SaveProgress();
        }
    }

    private void SaveProgress()
    {
        if (progressFile == null)
        {
            return;
        }
        try
        {
            if (progressFile.Blocked || progressFile.NeedsReset)
            {
                savePending = true;
                return;
            }
            progressFile.Save(progress);
            savePending = false;
        }
        catch (Exception error) when (error is System.IO.IOException || error is UnauthorizedAccessException || error is System.IO.InvalidDataException || error is ArgumentException || error is InvalidOperationException || error is OverflowException || error is System.Xml.XmlException || error is NotSupportedException)
        {
            savePending = true;
            Debug.LogError("사용자 진행 저장 실패 · " + error.GetType().Name);
        }
    }

    private void OnApplicationPause(bool _paused)
    {
        if (_paused && savePending)
        {
            SaveProgress();
        }
    }

    private void OnApplicationQuit()
    {
        if (savePending)
        {
            SaveProgress();
        }
    }

    internal void NotifyChanged()
    {
        SaveProgress();
        changed.OnNext(Unit.Default);
    }

#if UNITY_EDITOR
    public string AddSilverForEditor(int _amount)
    {
        if (!CanEditProgressForEditor())
        {
            return "게임을 시작하거나 이어하기로 저장을 불러온 뒤 다시 시도하세요.";
        }
        if (_amount <= 0 || _amount > 1000000000 || _amount > int.MaxValue - Silver)
        {
            return "충전 금액 또는 충전 후 잔액이 허용 범위를 벗어났습니다.";
        }
        Silver += _amount;
        NotifyChanged();
        return savePending ? "은화가 변경되었지만 저장에 실패했습니다. Console을 확인하세요." : null;
    }

    public string RaiseLevelForEditor(int _targetLevel)
    {
        if (!CanEditProgressForEditor())
        {
            return "게임을 시작하거나 이어하기로 저장을 불러온 뒤 다시 시도하세요.";
        }
        if (_targetLevel <= Level)
        {
            return "현재 레벨보다 높은 목표 레벨을 입력하세요.";
        }
        AddReputation(_targetLevel - Level);
        return savePending ? "레벨이 변경되었지만 저장에 실패했습니다. Console을 확인하세요." : null;
    }

    private bool CanEditProgressForEditor()
    {
        return progressFile != null && !progressFile.Blocked && !progressFile.NeedsReset && progressFile.HasProgress;
    }
#endif

    private void ApplyUpgrade(string _itemId)
    {
        switch (_itemId)
        {
            case EconomyConfig.CartId:
            {
                HasCart = true;
                break;
            }
            case EconomyConfig.DepotId:
            {
                DepotLevel = 1;
                break;
            }
            case EconomyConfig.HomeId:
            {
                HomeTier = 1;
                break;
            }
            default:
            {
                throw new ArgumentException("알 수 없는 확장: " + _itemId);
            }
        }
    }
}
