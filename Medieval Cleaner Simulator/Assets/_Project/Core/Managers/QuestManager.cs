using System;
using System.Collections.Generic;
using System.Linq;
using UniRx;
using UnityEngine;

// 은화 의뢰서의 수락, 작업, 완료, 정산, 복귀 순서를 관리한다.
// 은화와 장부는 StoreManager가 처리한다. 이동과 화면은 씬의 WorkCycle이 맡는다.
public sealed class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [SerializeField] private UserManager user;
    [SerializeField] private StoreManager store;
    [SerializeField] private TextAsset letterData;

    // 현장이 있는 의뢰서 번호. 첫 번째가 처음 맡는 의뢰다
    private readonly List<string> openFields = new List<string>();
    private Dictionary<string, QuestLetter> lettersById;
    private HashSet<string> completed => user.Progress.Completed;
    private readonly Subject<Unit> changed = new Subject<Unit>();

    private IReadOnlyList<QuestLetter> letters;
    public IReadOnlyList<QuestLetter> Letters
    {
        get => letters;
        private set
        {
            lettersById = value.ToDictionary(_letter => _letter.Id);
            letters = value;
        }
    }
    public EQuestPhase Phase { get; private set; }
    // 진행 중인 의뢰서. 정산을 확정하면 null
    public QuestLetter Current { get; private set; }
    internal QuestValuables Finds { get; private set; }
    public IObservable<Unit> Changed => changed;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            return;
        }
        Instance = this;
        Letters = QuestLetterReader.Read(letterData.text);
    }

    internal QuestLetter LetterById(string _id)
    {
        return lettersById[_id];
    }

    private void OnDestroy()
    {
        changed.Dispose();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // 현재 씬에 현장이 준비된 의뢰서만 게시판에 붙는다
    public void SetFields(IEnumerable<string> _letterIds)
    {
        openFields.Clear();
        openFields.AddRange(_letterIds);
        changed.OnNext(Unit.Default);
    }

    public bool IsCompleted(string _letterId)
    {
        return completed.Contains(_letterId);
    }

    [SerializeField] private string firstGoalId = "13";
    [SerializeField] private string broomGoalId = "BR-02";
    [SerializeField] private string trainingGoalId = "LC-02";
    [SerializeField] private string towerGoalId = "56";

    internal enum EGrowthStage
    {
        None, Equipment, License, Training, Board, Tower, Complete
    }

    internal readonly struct GrowthGoal
    {
        internal readonly EGrowthStage Stage;
        internal readonly ItemDef Equipment;
        internal readonly LicenseDef License;
        internal readonly QuestLetter Tower;
        internal readonly PurchaseResult Check;
        internal readonly UserManager User;

        internal GrowthGoal(EGrowthStage _stage, UserManager _user, ItemDef _equipment = null, LicenseDef _license = null, QuestLetter _tower = null, PurchaseResult _check = null)
        {
            Stage = _stage;
            User = _user;
            Equipment = _equipment;
            License = _license;
            Tower = _tower;
            Check = _check;
        }
    }

    internal GrowthGoal GetGrowthGoal()
    {
        if (!IsCompleted(firstGoalId) || user.Silver < 0 || (Phase != EQuestPhase.Board && Phase != EQuestPhase.Result))
        {
            return default;
        }
        if (user.HasLicense(trainingGoalId))
        {
            if (!lettersById.TryGetValue(towerGoalId, out var tower))
            {
                return default;
            }
            if (IsCompleted(towerGoalId))
            {
                return new GrowthGoal(EGrowthStage.Complete, user, _tower: tower);
            }
            if (!openFields.Contains(towerGoalId))
            {
                return default;
            }
            // 정산 중에는 CheckAccept가 항상 실패한다. 게시판에서만 실제 수락 가능 여부를 판단한다.
            if (Phase == EQuestPhase.Result)
            {
                return new GrowthGoal(EGrowthStage.Board, user);
            }
            return CheckAccept(towerGoalId).Ok ? new GrowthGoal(EGrowthStage.Tower, user, _tower: tower) : default;
        }
        if (!EconomyCatalog.Licenses.TryGetValue(trainingGoalId, out var license) || license.SilverPrice < 0)
        {
            return default;
        }
        if (user.OwnsLicense(trainingGoalId))
        {
            return new GrowthGoal(EGrowthStage.Training, user, _license: license);
        }
        // 판매 후에도 장부의 구매 기록은 이어하기에 남는다.
        if (user.Has(broomGoalId) || store.Ledger.Any(_row => _row.Item == broomGoalId && _row.Key?.StartsWith("buy-", StringComparison.Ordinal) == true))
        {
            return new GrowthGoal(EGrowthStage.License, user, _license: license, _check: store.CheckLicense(trainingGoalId));
        }
        if (!EconomyCatalog.Items.TryGetValue(broomGoalId, out var broom) || broom.SilverPrice < 0 || broom.Price != 0)
        {
            return default;
        }
        return new GrowthGoal(EGrowthStage.Equipment, user, _equipment: broom, _check: store.CheckPurchase(broomGoalId));
    }

    // 게시판에 붙은 의뢰서. 첫 의뢰 한 장, 그 의뢰를 뺀 나머지, 전부 순서로 늘어난다.
    // 전부 붙은 뒤에는 완료한 의뢰도 계속 다시 맡을 수 있다.
    public IReadOnlyList<QuestLetter> BoardLetters()
    {
        IEnumerable<string> posted = completed.Count switch
        {
            0 => openFields.Take(1),
            1 => openFields.Where(_id => !IsCompleted(_id)),
            _ => openFields
        };
        // 재시작한 의뢰는 게시판 해금 단계와 관계없이 해당 현장으로 다시 출발할 수 있다.
        posted = user.QuestLetters.Select(_letter => _letter.Id).Where(openFields.Contains).Concat(posted).Distinct();
        return posted.Select(LetterById).ToList();
    }

    // 의뢰에 필요한데 아직 얻지 못한 첫 라이선스. 모두 얻었으면 null
    public string MissingLicense(string _letterId)
    {
        return LetterById(_letterId).Licenses.FirstOrDefault(_id => !user.HasLicense(_id));
    }

    public ActionResult CheckAccept(string _letterId)
    {
        ActionResult result = new ActionResult();
        if (Phase != EQuestPhase.Board || store.Phase != EContractPhase.Base)
        {
            result.Errors.Add("이미 진행 중인 의뢰가 있습니다");
        }
        else if (!openFields.Contains(_letterId))
        {
            result.Errors.Add("현장 미개방 · 열람 전용");
        }
        else if (BoardLetters().All(_letter => _letter.Id != _letterId))
        {
            result.Errors.Add(IsCompleted(_letterId) ? "다른 의뢰를 완료한 뒤 다시 수락 가능" : "마구간 의뢰 완료 후 수락 가능");
        }
        else if (MissingLicense(_letterId) != null)
        {
            IEnumerable<string> missing = LetterById(_letterId).Licenses.Where(_id => !user.HasLicense(_id)).Select(_id => EconomyCatalog.Licenses[_id].Name);
            result.Errors.Add(string.Join(" · ", missing) + " 자격 필요");
        }
        return result;
    }

    public ActionResult Accept(string _letterId)
    {
        ActionResult result = CheckAccept(_letterId);
        if (!result.Ok)
        {
            return result;
        }
        QuestLetter letter = LetterById(_letterId);
        QuestLetter accepted = user.QuestLetters.FirstOrDefault(_letter => _letter.Id == _letterId);
        if (accepted == null)
        {
            result = user.AddQuestLetter(letter);
        }
        if (result.Ok)
        {
            Current = accepted ?? letter;
            Finds = QuestValuables.ForLetter(Current, user.Progress.Ledger, Application.persistentDataPath);
            Finds.Skip(user.PickedFinds(Current.Id));
            SetPhase(EQuestPhase.Traveling);
        }
        return result;
    }

    // 로딩 취소는 포기와 달리 기존 수락 기록을 유지한다.
    internal void CancelTravel()
    {
        if (Phase == EQuestPhase.Traveling)
        {
            Current = null;
            SetPhase(EQuestPhase.Board);
        }
    }

    // 현장에 도착했다
    public bool BeginWork()
    {
        return Advance(EQuestPhase.Traveling, EQuestPhase.Working);
    }

    // 현장의 오염을 모두 제거했다
    public bool ReportFieldClean()
    {
        return Advance(EQuestPhase.Working, EQuestPhase.Ready);
    }

    internal bool CanAbandon => Current != null && (Phase == EQuestPhase.Working || Phase == EQuestPhase.Ready);

    // 현장 사본을 정리한 뒤 수락만 취소한다. 이전 완료 이력과 정산 장부는 그대로 둔다.
    internal bool Abandon()
    {
        if (!CanAbandon || !user.RemoveQuestLetter(Current))
        {
            return false;
        }
        Current = null;
        SetPhase(EQuestPhase.Board);
        user.NotifyChanged();
        return true;
    }

    public ActionResult Settle()
    {
        return store.CompleteQuestLetter(Current?.Id);
    }

    // 장부와 보상이 확정되기 전에는 중간 상태를 구독자에게 노출하지 않는다.
    internal bool TryFinish(QuestLetter _letter)
    {
        if (Phase != EQuestPhase.Ready || Current == null || Current != _letter)
        {
            return false;
        }
        completed.Add(Current.Id);
        Current = null;
        Phase = EQuestPhase.Result;
        return true;
    }

    internal void ResetProgress()
    {
        completed.Clear();
        Current = null;
        SetPhase(EQuestPhase.Board);
    }

    internal void NotifyProgress()
    {
        changed.OnNext(Unit.Default);
    }

    // 결과를 닫고 게시판으로 돌아왔다
    public bool ReturnToBoard()
    {
        if (Phase != EQuestPhase.Result)
        {
            return false;
        }
        SetPhase(EQuestPhase.Board);
        return true;
    }

    private bool Advance(EQuestPhase _from, EQuestPhase _to)
    {
        if (Phase != _from)
        {
            return false;
        }
        SetPhase(_to);
        return true;
    }

    private void SetPhase(EQuestPhase _phase)
    {
        if (_phase == EQuestPhase.Board)
        {
            Finds = null;
        }
        Phase = _phase;
        NotifyProgress();
    }
}
