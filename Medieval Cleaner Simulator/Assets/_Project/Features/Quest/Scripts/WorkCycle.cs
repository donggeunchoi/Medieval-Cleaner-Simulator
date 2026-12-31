using System.Linq;
using UniRx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 의뢰 단계에 맞춰 플레이어를 게시판과 현장 사이로 옮기고 완료 안내와 결과를 표시한다.
public sealed class WorkCycle : MonoBehaviour
{
    [SerializeField] private FirstPersonPlayer movement;
    [SerializeField] private CharacterController body;
    [SerializeField] private PlayerHands hands;
    [SerializeField] private Transform eyes;
    [SerializeField] private ToolWheel wheel;
    [SerializeField] private Transform boardReturn;
    [SerializeField] private string[] fieldIds;
    [SerializeField] private Light villageSun;
    private ResourceRequest fieldRequest;
    [SerializeField] private SurfaceProgressView progress;
    [SerializeField] private Image fade;
    [SerializeField] private QuestLoadingView loading;
    [SerializeField] private GamePauseMenu pauseMenu;
    [SerializeField] private GameObject finishPrompt;
    [SerializeField] private Text finishLabel;
    private string readyLabel;
    private const string GardenReadyLabel = "조경 완료   [E]  의뢰 마치기";
    private const int None = -1;
    private int aimedFind = None;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Text resultTitle;
    [SerializeField] private Text resultClient;
    [SerializeField] private Text resultEnding;
    [SerializeField] private Text resultObjective;
    [SerializeField] private Text resultReward;
    [SerializeField] private GameObject growthCard;
    [SerializeField] private Text growthLabel;
    [SerializeField] private Text resultKeys;
    [SerializeField] private RectTransform villageLocation;
    [SerializeField] private Text fieldName;
    [SerializeField] private FieldHudView map;
    // 지도 프레임은 유지하고 마을 도면만 숨긴다.
    [SerializeField] private GameObject[] villageOnly;

    private const float FadeDuration = 0.4f;
    private QuestManager quest;
    private QuestField field;
    private AsyncInstantiateOperation<QuestField> spawning;
    private float elapsed;
    private bool crossing;
    private bool moved;
    private bool activationFailed;

    // 플레이어가 있는 의뢰 현장. 마을에서는 null
    internal QuestField Field => field;

    // 플레이어를 옮긴 직후 알린다. 참이면 의뢰 현장, 거짓이면 복귀 지점이다.
    internal event System.Action<bool> PlayerMoved;
    internal event System.Action ValuableFound;
    internal event System.Action QuestCompleted;

    private void Start()
    {
        readyLabel = finishLabel.text;
        movement.EscapeRequested += OpenMenu;
        hands.PickFind = PickAimedFind;
        quest = QuestManager.Instance;
        var known = new System.Collections.Generic.HashSet<string>(quest.Letters.Select(_letter => _letter.Id));
        quest.SetFields(fieldIds.Where(known.Contains).Distinct());
        Application.lowMemory += ReleaseUnused;
        quest.Changed.Subscribe(_ => OnQuestChanged()).AddTo(this);
    }

    private static void ReleaseUnused()
    {
        Resources.UnloadUnusedAssets();
    }

    private void OnDestroy()
    {
        Application.lowMemory -= ReleaseUnused;
        fieldRequest = null;
        spawning?.Cancel();
        if (movement)
        {
            movement.EscapeRequested -= OpenMenu;
        }
    }

    private void OpenMenu()
    {
        if (crossing || !hands.enabled || pauseMenu.gameObject.activeSelf || quest.Phase == EQuestPhase.Result)
        {
            return;
        }
        SetControls(false);
        finishPrompt.SetActive(false);
        pauseMenu.Open(movement, quest.CanAbandon, CloseMenu);
    }

    private void CloseMenu(bool _abandon)
    {
        if (_abandon && quest.CanAbandon)
        {
            BeginCrossing();
            return;
        }
        SetControls(true);
        OnQuestChanged();
    }

    private void OnQuestChanged()
    {
        ShowFinishPrompt();
        if (quest.Phase == EQuestPhase.Traveling)
        {
            BeginCrossing();
        }
    }

    private void ShowFinishPrompt()
    {
        finishLabel.text = quest.Phase == EQuestPhase.Ready && quest.Finds?.Picked > 0 ? quest.Finds.Choice : GameControls.Hint(field && field.Garden ? GardenReadyLabel : readyLabel);
        finishPrompt.SetActive(quest.Phase == EQuestPhase.Ready && !pauseMenu.gameObject.activeSelf);
    }

    private void AimAtFind()
    {
        bool working = field && (quest.Phase == EQuestPhase.Working || quest.Phase == EQuestPhase.Ready);
        aimedFind = working && quest.Finds.Waiting > 0 ? field.AimedValuable(quest.Finds, new Ray(eyes.position, eyes.forward), hands.Reach) : None;
        hands.FindHint = aimedFind == None ? null : GameControls.Label(GameAction.Use) + "   " + quest.Finds.NameOf(aimedFind) + " 줍기";
    }

    // 주워도 의뢰는 끝나지 않는다. 집에는 완료를 눌렀을 때만 간다. 가방이 가득 차면 바닥에 그대로 남는다.
    private Transform PickAimedFind()
    {
        int index = aimedFind;
        if (index == None || !StoreManager.Instance.PickFind(index))
        {
            return null;
        }
        Transform item = field.TakeValuable(quest.Finds, index);
        ValuableFound?.Invoke();
        aimedFind = None;
        hands.FindHint = null;
        ShowFinishPrompt();
        return item;
    }

    private void Update()
    {
        AimAtFind();
        if (crossing)
        {
            Cross(Time.deltaTime);
            return;
        }
        Keyboard keys = Keyboard.current;
        if (!Application.isFocused || keys == null)
        {
            return;
        }
        bool use = GameControls.Down(GameAction.Interact);
        bool escape = keys.escapeKey.wasPressedThisFrame;
        if (GameControls.Down(GameAction.ReturnGoods) && !use && !escape && quest.Phase == EQuestPhase.Ready && quest.Finds?.Picked > 0 && !pauseMenu.gameObject.activeSelf && CanFinish())
        {
            FinishWithChoice(EFindSettlement.Return);
            return;
        }
        if (use || escape)
        {
            HandleInput(use, escape);
        }
    }

    private void HandleInput(bool _use, bool _escape)
    {
        if (pauseMenu.gameObject.activeSelf)
        {
            pauseMenu.HandleInput(_escape, _use && GameControls.AllowsMenuShortcut(GameAction.Interact));
        }
        else if (quest.Phase == EQuestPhase.Result && (_use || _escape))
        {
            CloseResult();
        }
        else if (_use && quest.Phase == EQuestPhase.Ready && CanFinish())
        {
            Finish();
        }
    }

    private bool CanFinish()
    {
        return Cursor.lockState == CursorLockMode.Locked && !wheel.IsOpen && !hands.Window.Active;
    }

    private void Finish()
    {
        FinishWithChoice(EFindSettlement.Keep);
    }

    private void FinishWithChoice(EFindSettlement _settlement)
    {
        QuestLetter letter = quest.Current;
        if (letter == null)
        {
            return;
        }
        QuestValuables finds = quest.Finds;
        finds.Settlement = _settlement;
        ActionResult result = quest.Settle();
        if (!result.Ok)
        {
            finishLabel.text = result.Errors[0] + $"  [{GameControls.Label(GameAction.Interact)}] 재시도";
            return;
        }
        resultTitle.text = letter.Title;
        resultClient.text = letter.Place + "   /   " + letter.Client;
        resultEnding.text = letter.Ending;
        growthLabel.text = GrowthGoalView.Describe(quest, letter.Id, false);
        growthCard.SetActive(!string.IsNullOrEmpty(growthLabel.text));
        resultObjective.text = letter.ObjectiveSummary;
        if (finds.Picked > 0)
        {
            resultObjective.text += "\n" + finds.Receipt;
        }
        bool pending = UserManager.Instance && UserManager.Instance.SavePending;
        resultReward.text = UIManager.RewardLabel(letter) + (pending ? " 획득 · 저장 대기" : " 획득");
        SetControls(false);
        resultKeys.text = $"[{GameControls.Label(GameAction.Interact)} / Esc]  내 집으로 돌아가기";
        resultPanel.SetActive(true);
    }

    private void CloseResult()
    {
        resultPanel.SetActive(false);
        BeginCrossing();
    }

    private void BeginCrossing()
    {
        SetControls(false);
        crossing = true;
        if (quest.Phase == EQuestPhase.Traveling)
        {
            activationFailed = false;
            loading.Begin(quest.Current, eyes, ActivateField, EnterField);
        }
        moved = false;
        elapsed = 0f;
    }

    // 화면이 완전히 어두운 순간에만 플레이어를 옮긴다
    private void Cross(float _delta)
    {
        if (quest.Phase == EQuestPhase.Traveling)
        {
            if (loading.Delayed && Application.isFocused && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                CancelTravel();
                return;
            }
            if (loading.Advance(_delta))
            {
                crossing = false;
                SetControls(true);
                quest.BeginWork();
                CheckField();
            }
            return;
        }
        elapsed += _delta;
        float t = elapsed / FadeDuration;
        if (!moved && t >= 1f)
        {
            // 느린 프레임이 밝아지는 구간을 건너뛰지 않도록 가운데에서 다시 센다
            t = 1f;
            elapsed = FadeDuration;
            moved = true;
            MovePlayer(false);
        }
        fade.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(t - 1f)));
        if (t < 2f)
        {
            return;
        }
        crossing = false;
        SetControls(true);
        if (quest.Phase == EQuestPhase.Result)
        {
            quest.ReturnToBoard();
        }
        else
        {
            quest.Abandon();
        }
    }

    private void CancelTravel()
    {
        fieldRequest = null;
        loading.gameObject.SetActive(false);
        if (spawning != null)
        {
            if (!spawning.isDone)
            {
                spawning.Cancel();
            }
            else if (spawning.Result is { Length: > 0 } && spawning.Result[0])
            {
                Destroy(spawning.Result[0].gameObject);
            }
            spawning = null;
        }
        if (field)
        {
            MovePlayer(false);
        }
        crossing = false;
        SetControls(true);
        quest.CancelTravel();
    }

    private GameObject ActivateField()
    {
        if (activationFailed)
        {
            return null;
        }
        if (spawning == null)
        {
            fieldRequest ??= Resources.LoadAsync<GameObject>("QuestFields/Field" + quest.Current.Id);
            if (!fieldRequest.isDone)
            {
                return null;
            }
            GameObject template = fieldRequest.asset as GameObject;
            fieldRequest = null;
            if (!template || template.activeSelf || !template.TryGetComponent(out QuestField source) ||
                source.LetterId != quest.Current.Id || !source.IsPlayable)
            {
                activationFailed = true;
                loading.ReportDelay();
                return null;
            }
            spawning = InstantiateAsync(source, source.transform.position, source.transform.rotation);
        }
        if (!spawning.isDone)
        {
            return null;
        }
        if (spawning.Result == null || spawning.Result.Length == 0 || !spawning.Result[0])
        {
            activationFailed = true;
            loading.ReportDelay();
            return null;
        }
        field = spawning.Result[0];
        spawning = null;
        field.PrepareValuables(quest.Finds);
        field.BindScene(villageSun, eyes);
        field.gameObject.SetActive(true);
        return field.gameObject;
    }

    private void EnterField()
    {
        MovePlayer(true);
    }

    private void MovePlayer(bool _toField)
    {
        foreach (GameObject item in villageOnly)
        {
            item.SetActive(!_toField);
        }
        map.ShowField(_toField ? field : null);
        villageLocation.gameObject.SetActive(!_toField);
        fieldName.gameObject.SetActive(_toField);
        fieldName.text = _toField ? quest.Current.Place : string.Empty;
        Transform destination = _toField ? field.Entry : boardReturn;
        body.enabled = false;
        body.transform.SetPositionAndRotation(destination.position, destination.rotation);
        eyes.localRotation = Quaternion.identity;
        body.enabled = true;
        if (_toField)
        {
            field.ProgressChanged += CheckField;
            progress.Follow(field);
        }
        else
        {
            field.ProgressChanged -= CheckField;
            hands.EmptyHands();
            progress.Follow(null);
            field.Discard();
            field = null;
        }
        PlayerMoved?.Invoke(_toField);
    }

    private void CheckField()
    {
        if (quest.Phase != EQuestPhase.Working)
        {
            return;
        }
        if (field.Remaining == 0)
        {
            if (quest.ReportFieldClean())
            {
                QuestCompleted?.Invoke();
            }
        }
    }

    private void SetControls(bool _active)
    {
        hands.enabled = _active;
        movement.enabled = _active;
        if (!_active)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
