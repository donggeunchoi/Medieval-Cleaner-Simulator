using System;
using System.Collections.Generic;
using System.Linq;
using UniRx;
using UnityEngine;

// 유저가 가진 것(금화, 은화, 의뢰서, 평판, 장비, 가구, 확장 단계)을 관리한다.
// 재화와 보유품은 장부와 함께 바뀌어야 하므로 구매와 정산은 StoreManager를 호출한다.
public sealed class UserManager : MonoBehaviour
{
    private const double ExperiencePerReputation = 100d;
    public static UserManager Instance { get; private set; }

    private readonly Dictionary<string, int> items = new Dictionary<string, int>();
    // 값이 null이면 보유했지만 집에 놓지 않은 가구
    private readonly Dictionary<string, int?> furniture = new Dictionary<string, int?>();
    // 구매한 라이선스별로 마친 실습 단계
    private readonly Dictionary<string, HashSet<int>> trainings = new Dictionary<string, HashSet<int>>();
    // 실습을 모두 마친 라이선스. 재교육 중에도 유지한다
    private readonly HashSet<string> licenses = new HashSet<string>();
    // 실습에서 익힌 조작. 직업이 달라도 같은 조작은 다시 안내하지 않는다
    private readonly HashSet<string> controls = new HashSet<string>();
    private readonly List<QuestLetter> questLetters = new List<QuestLetter>();
    private readonly Subject<Unit> changed = new Subject<Unit>();
    private double experience;

    private readonly Subject<Unit> gameReset = new Subject<Unit>();
    private readonly Subject<bool> rewardCompleted = new Subject<bool>();

    public int Gold { get; private set; }
    public int Silver { get; private set; }
    public int Reputation { get; private set; }
    // 라이선스의 요구 레벨. 평판 0이 레벨 1이다
    public int Level => Reputation == int.MaxValue ? int.MaxValue : Reputation + 1;
    public int HomeTier { get; private set; }
    public int DepotLevel { get; private set; }
    public bool HasCart { get; private set; }

    // 받은 순서대로 보관한 의뢰서. 완료하면 목록에서 빠진다
    public IReadOnlyList<QuestLetter> QuestLetters => questLetters;
    public IReadOnlyDictionary<string, int> Items => items;
    public IReadOnlyDictionary<string, int?> Furniture => furniture;

    // 장비는 종류당 한 칸, 세정제는 수량과 관계없이 한 칸을 쓴다
    public int DepotUsed => items.Count(_pair => _pair.Value > 0);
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
        return experience;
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
        double total = experience + _amount;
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
        experience = total % ExperiencePerReputation;
        Reputation += (int)gainedReputation;
        if (_notify)
        {
            NotifyChanged();
        }
    }

    public int CountOf(string _itemId)
    {
        return items.TryGetValue(_itemId, out int count) ? count : 0;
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
                return CountOf(_itemId) > 0 || furniture.ContainsKey(_itemId);
            }
        }
    }

    public bool OwnsLicense(string _licenseId)
    {
        return trainings.ContainsKey(_licenseId);
    }

    // 구매만 하고 실습을 마치지 않은 라이선스는 거짓이다
    public bool HasLicense(string _licenseId)
    {
        return licenses.Contains(_licenseId);
    }

    public int TrainedSteps(string _licenseId)
    {
        return trainings.TryGetValue(_licenseId, out HashSet<int> steps) ? steps.Count : 0;
    }

    public bool IsStepTrained(string _licenseId, int _step)
    {
        return trainings.TryGetValue(_licenseId, out HashSet<int> steps) && steps.Contains(_step);
    }

    // 실습 단계를 기록하고, 모든 단계를 마치면 자격을 준다. 재교육처럼 이미 마친 단계는 바꾸지 않는다.
    public bool CompleteTrainingStep(string _licenseId, int _step)
    {
        int count = EconomyCatalog.Licenses[_licenseId].Steps.Count;
        if (!OwnsLicense(_licenseId) || _step < 0 || _step >= count || !trainings[_licenseId].Add(_step))
        {
            return false;
        }
        if (trainings[_licenseId].Count == count)
        {
            licenses.Add(_licenseId);
        }
        NotifyChanged();
        return true;
    }

    public bool KnowsControl(string _control)
    {
        return controls.Contains(_control);
    }

    public void LearnControl(string _control)
    {
        controls.Add(_control);
    }

    public bool HasQuestLetter(string _letterId)
    {
        return questLetters.Any(_letter => _letter.Id == _letterId);
    }

    public ActionResult AddQuestLetter(QuestLetter _letter)
    {
        ActionResult result = new ActionResult();
        if (HasQuestLetter(_letter.Id))
        {
            result.Errors.Add("이미 받은 의뢰서입니다");
            return result;
        }
        questLetters.Add(_letter);
        NotifyChanged();
        return result;
    }

    // 배치와 회수는 금화를 다시 쓰지 않는다
    public ActionResult PlaceFurniture(string _itemId, int _cell)
    {
        ActionResult result = new ActionResult();
        if (!furniture.ContainsKey(_itemId))
        {
            result.Errors.Add("보유하지 않은 가구입니다");
        }
        else if (_cell < 0 || _cell >= HomeCells)
        {
            result.Errors.Add("집 안 허용 공간이 아닙니다");
        }
        else if (furniture.Any(_pair => _pair.Key != _itemId && _pair.Value == _cell))
        {
            result.Errors.Add("다른 가구가 놓인 자리입니다");
        }
        else
        {
            furniture[_itemId] = _cell;
            NotifyChanged();
        }
        return result;
    }

    public ActionResult RetrieveFurniture(string _itemId)
    {
        ActionResult result = new ActionResult();
        if (!furniture.ContainsKey(_itemId))
        {
            result.Errors.Add("보유하지 않은 가구입니다");
            return result;
        }
        furniture[_itemId] = null;
        NotifyChanged();
        return result;
    }

    // 아래 메서드는 StoreManager 전용이다. 장부까지 반영한 뒤 StoreManager가 NotifyChanged를 부른다.

    internal void ResetToStart()
    {
        Gold = 0;
        Silver = 0;
        Reputation = 0;
        experience = 0d;
        HomeTier = 0;
        DepotLevel = 0;
        HasCart = false;
        trainings.Clear();
        licenses.Clear();
        controls.Clear();
        questLetters.Clear();
        items.Clear();
        furniture.Clear();
        foreach (ItemDef item in EconomyCatalog.ItemList.Where(_item => _item.Starter))
        {
            items[item.Id] = 1;
        }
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
                furniture[_item.Id] = null;
                break;
            }
            case EItemKind.Upgrade:
            {
                ApplyUpgrade(_item.Id);
                break;
            }
            default:
            {
                items[_item.Id] = CountOf(_item.Id) + 1;
                break;
            }
        }
    }

    internal void ApplyLicense(string _licenseId)
    {
        trainings.Add(_licenseId, new HashSet<int>());
    }

    internal void ApplySale(string _itemId, int _gold, int _silver)
    {
        items[_itemId] = CountOf(_itemId) - 1;
        Gold += _gold;
        Silver += _silver;
    }

    internal void ApplySettlement(int _gold, int _reputation, int _cleanerUsed)
    {
        Gold = _gold;
        Reputation = _reputation;
        if (_cleanerUsed > 0)
        {
            items[EconomyConfig.CleanerId] = CountOf(EconomyConfig.CleanerId) - _cleanerUsed;
        }
    }

    internal bool CanApplyQuestReward(QuestLetter _letter)
    {
        return _letter.RewardSilver >= 0 && _letter.RewardSilver <= int.MaxValue - Silver
            && _letter.RewardXp >= 0 && Math.Floor((experience + _letter.RewardXp) / ExperiencePerReputation) <= int.MaxValue - Reputation;
    }

    internal bool RemoveQuestLetter(QuestLetter _letter)
    {
        return questLetters.Remove(_letter);
    }

    internal void ApplyQuestReward(QuestLetter _letter)
    {
        RemoveQuestLetter(_letter);
        Silver += _letter.RewardSilver;
        AddEXP(_letter.RewardXp, false);
    }

    internal void NotifyChanged()
    {
        changed.OnNext(Unit.Default);
    }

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
