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
    [SerializeField] private QuestField[] fields;
    [SerializeField] private SurfaceProgressView progress;
    [SerializeField] private Image fade;
    [SerializeField] private QuestLoadingView loading;
    [SerializeField] private GameObject abandonHint;
    [SerializeField] private GameObject abandonConfirmation;
    [SerializeField] private GameObject finishPrompt;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Text resultTitle;
    [SerializeField] private Text resultClient;
    [SerializeField] private Text resultEnding;
    [SerializeField] private Text resultObjective;
    [SerializeField] private Text resultReward;
    [SerializeField] private RectTransform villageLocation;
    [SerializeField] private Text fieldName;
    [SerializeField] private FieldHudView map;
    // 지도 프레임은 유지하고 마을 도면만 숨긴다.
    [SerializeField] private GameObject[] villageOnly;

    private const float FadeDuration = 0.4f;
    private QuestManager quest;
    private QuestField field;
    private float elapsed;
    private bool crossing;
    private bool moved;

    // 플레이어를 옮긴 직후 알린다. 참이면 의뢰 현장, 거짓이면 복귀 지점이다.
    internal event System.Action<bool> PlayerMoved;

    private void Start()
    {
        quest = QuestManager.Instance;
        quest.SetFields(fields.Select(_field => _field.LetterId));
        quest.Changed.Subscribe(_ => OnQuestChanged()).AddTo(this);
    }

    private void OnQuestChanged()
    {
        abandonHint.SetActive(quest.CanAbandon && !abandonConfirmation.activeSelf);
        finishPrompt.SetActive(quest.Phase == EQuestPhase.Ready && !abandonConfirmation.activeSelf);
        if (quest.Phase == EQuestPhase.Traveling)
        {
            BeginCrossing();
        }
    }

    private void Update()
    {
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
        bool use = keys.eKey.wasPressedThisFrame;
        bool escape = keys.escapeKey.wasPressedThisFrame;
        bool quit = keys.qKey.wasPressedThisFrame;
        if (!use && !escape && !quit)
        {
            return;
        }
        // 팝업은 에디터가 Esc로 마우스 잠금을 먼저 풀어도 닫혀야 한다.
        if (Cursor.lockState == CursorLockMode.Locked || abandonConfirmation.activeSelf || quest.Phase == EQuestPhase.Result)
        {
            HandleInput(use, escape, quit);
        }
    }

    private void HandleInput(bool _use, bool _escape, bool _quit)
    {
        if (quest.Phase == EQuestPhase.Result)
        {
            if (_use || _escape)
            {
                CloseResult();
            }
            return;
        }
        if (abandonConfirmation.activeSelf)
        {
            if (_escape)
            {
                abandonConfirmation.SetActive(false);
                SetControls(true);
                OnQuestChanged();
            }
            else if (_use)
            {
                abandonConfirmation.SetActive(false);
                BeginCrossing();
            }
            return;
        }
        if (!quest.CanAbandon || wheel.IsOpen || hands.Window.Active)
        {
            return;
        }
        if (_quit)
        {
            SetControls(false);
            abandonConfirmation.SetActive(true);
            OnQuestChanged();
        }
        else if (_use && quest.Phase == EQuestPhase.Ready)
        {
            Finish();
        }
    }

    private void Finish()
    {
        QuestLetter letter = quest.Current;
        if (!quest.Settle().Ok)
        {
            return;
        }
        resultTitle.text = letter.Title;
        resultClient.text = letter.Place + "   /   " + letter.Client;
        resultEnding.text = letter.Ending;
        resultObjective.text = letter.ObjectiveSummary;
        resultReward.text = UIManager.RewardLabel(letter) + " 획득";
        SetControls(false);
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
            if (loading.Advance(_delta))
            {
                crossing = false;
                SetControls(true);
                quest.BeginWork();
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

    private void ActivateField()
    {
        field = Instantiate(fields.First(_field => _field.LetterId == quest.Current.Id));
        field.gameObject.SetActive(true);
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
        }
        PlayerMoved?.Invoke(_toField);
    }

    private void CheckField()
    {
        if (field.Remaining == 0)
        {
            quest.ReportFieldClean();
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
