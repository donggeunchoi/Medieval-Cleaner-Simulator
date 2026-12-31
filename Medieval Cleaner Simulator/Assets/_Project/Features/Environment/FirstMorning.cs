using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class FirstMorning : MonoBehaviour
{
    private enum Stage { Wake, Walk, Wash, Board, Reading, Travel, Field, Done, Return }

    [SerializeField] private FirstPersonPlayer movement;
    [SerializeField] private CharacterController body;
    [SerializeField] private PlayerHands hands;
    [SerializeField] private Camera eyes;
    [SerializeField] private ToolWheel wheel;
    [SerializeField] private Transform mop;
    [SerializeField] private Transform pillow;
    [SerializeField] private Transform sitting;
    [SerializeField] private GameObject room;
    [SerializeField] private FloorDirt mud;
    [SerializeField] private GameObject destination;
    [SerializeField] private Transform arrival;
    [SerializeField] private Transform village;
    [SerializeField] private FloorDirt[] hoofprints;
    [SerializeField] private Transform board;
    [SerializeField] private TextAsset letters;
    [SerializeField] private string letterId = "13";
    [SerializeField] private Image fade;
    [SerializeField] private QuestLoadingView loading;
    [SerializeField] private GameObject guide;
    [SerializeField] private Text step;
    [SerializeField] private Text hint;
    [SerializeField] private RectTransform marker;
    [SerializeField] private RectTransform washProgress;
    [SerializeField] private GameObject paper;
    [SerializeField] private Text letterKeys;
    [SerializeField] private Text title;
    [SerializeField] private Text client;
    [SerializeField] private Text story;
    [SerializeField] private Text objective;
    [SerializeField] private Text reward;

    [SerializeField] private GameObject washTrack;
    [SerializeField] private Text washPercent;
    [SerializeField] private GameObject bakeryPrompt;
    [SerializeField] private Text bakeryHint;
    // 켜면 청소 후 집 게시판에서 정식 의뢰를 고르고, 이후 이동과 정산은 WorkCycle이 맡는다.
    [SerializeField] private bool usesQuestBoard;
    [SerializeField] private UnityEngine.Events.UnityEvent onFinished = new UnityEngine.Events.UnityEvent();
    private int lastProgress = -1;

    // 완료 후 튜토리얼 루프가 멈춰도 같은 플레이어의 빵집 안내는 유지한다.
    private void OnBakeryPrompt(FirstPersonPlayer _player, string _message)
    {
        if (_player != movement)
        {
            return;
        }
        bakeryHint.text = _message;
        bakeryPrompt.SetActive(_message != null);
    }

    private void OnDestroy()
    {
        BakeryEntrance.PromptChanged -= OnBakeryPrompt;
    }

    private const float WakeDuration = 3.6f;
    private const float FadeDuration = 0.4f;
    private const float WalkDistance = 0.85f;
    private Stage stage;
    private Vector3 bedside;
    private Vector3 standingEye;
    private Quaternion standingLook;
    private float elapsed;
    private QuestLetter offer;
    private int lastRemaining = -1;

    public QuestLetter AcceptedLetter { get; private set; }

    private void Start()
    {
        BakeryEntrance.PromptChanged += OnBakeryPrompt;
        offer = QuestLetterReader.Read(letters.text).Find(_item => _item.Id == letterId);
        bedside = body.transform.position;
        standingEye = eyes.transform.position;
        standingLook = eyes.transform.rotation;
        if (usesQuestBoard && (UserManager.Instance.Progress.TutorialDone || UserManager.Instance.QuestLetters.Count > 0))
        {
            // 복원한 의뢰는 집 게시판에서 선택하여 새 현장으로 다시 출발한다.
            Skip();
            return;
        }
        SetControls(false);
        Tick(0f, false);
    }

    // 기상 장면이 이미 시작됐으면 누운 시점도 선 자세로 되돌린다.
    internal void Skip()
    {
        eyes.transform.SetPositionAndRotation(standingEye, standingLook);
        mud.gameObject.SetActive(false);
        fade.color = Color.clear;
        washTrack.SetActive(false);
        HideGuide();
        SetControls(true);
        onFinished.Invoke();
        enabled = false;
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

    private void LateUpdate()
    {
#if ENABLE_INPUT_SYSTEM
        bool back = GameControls.Down(GameAction.CloseLetter);
        bool use = GameControls.Down(GameAction.Interact);
#else
        bool back = Input.GetKeyDown(KeyCode.Q);
        bool use = Input.GetKeyDown(KeyCode.E);
#endif
        bool acceptsInput = Application.isFocused && (stage == Stage.Reading || Cursor.lockState == CursorLockMode.Locked);
        if (stage == Stage.Reading && acceptsInput && back)
        {
            CloseLetter();
            return;
        }
        Tick(Time.deltaTime, use && acceptsInput);
    }

    private void Tick(float _delta, bool _use)
    {
        elapsed += _delta;
        if (stage == Stage.Wake)
        {
            Wake();
            return;
        }
        if (stage == Stage.Travel || stage == Stage.Return)
        {
            Travel(stage == Stage.Return, _delta);
            return;
        }
        if (stage == Stage.Reading)
        {
            if (_use)
            {
                AcceptedLetter = offer;
                paper.SetActive(false);
                departure = body.transform.position;
                departureRotation = body.transform.rotation;
                departureLook = eyes.transform.rotation;
                loading.Begin(AcceptedLetter, eyes.transform, ActivateField, EnterField);
                stage = Stage.Travel;
                elapsed = 0f;
            }
            return;
        }
        if (stage == Stage.Field)
        {
            TrackContract();
            return;
        }
        if (stage == Stage.Done)
        {
            if (_use && !wheel.IsOpen)
            {
                HideGuide();
                SetControls(false);
                elapsed = 0f;
                washTrack.SetActive(false);
                stage = Stage.Return;
            }
            return;
        }

        bool free = !wheel.IsOpen;
        if (stage == Stage.Walk)
        {
            Vector3 travel = body.transform.position - bedside;
            travel.y = 0f;
            if (travel.magnitude < WalkDistance)
            {
                Show("첫 아침   /   01   이동", $"{GameControls.Label(GameAction.Forward)}·{GameControls.Label(GameAction.Left)}·{GameControls.Label(GameAction.Back)}·{GameControls.Label(GameAction.Right)}로 걷고 마우스로 주변을 둘러보세요.");
                return;
            }
            stage = Stage.Wash;
            washTrack.SetActive(true);
        }
        if (stage == Stage.Wash)
        {
            if (mud.gameObject.activeSelf)
            {
                PointAt(mud.transform);
                ShowCleanliness(mud.Progress, 1);
                Show("첫 아침   /   02   진흙 발자국", GetCleaningHint());
                return;
            }
            if (mop.gameObject.activeInHierarchy)
            {
                wheel.Equip(ToolWheel.ETool.Empty);
            }
            washTrack.SetActive(false);
            stage = Stage.Board;
            if (usesQuestBoard)
            {
                UserManager.Instance.FinishTutorial();
                onFinished.Invoke();
            }
            return;
        }
        if (stage == Stage.Board && usesQuestBoard)
        {
            GuideToQuestBoard();
            return;
        }
        if (stage == Stage.Board)
        {
            bool near = PointAt(board);
            marker.gameObject.SetActive(!near && free);
            Show("첫 아침   /   03   첫 의뢰", near ? $"[{GameControls.Label(GameAction.Interact)}]  벽에 걸린 의뢰서 읽기" : "현관 옆 벽에 걸린 의뢰서를 확인하세요.");
            if (free && near && _use)
            {
                ReadLetter();
            }
        }
    }

    private void GuideToQuestBoard()
    {
        if (QuestManager.Instance.Phase != EQuestPhase.Board)
        {
            HideGuide();
            enabled = false;
            return;
        }
        // 의뢰서를 읽는 동안에는 안내가 본문을 가리지 않게 한다.
        if (!movement.enabled)
        {
            HideGuide();
            return;
        }
        bool near = PointAt(board);
        marker.gameObject.SetActive(!near && !wheel.IsOpen);
        Show("첫 아침   /   03   첫 의뢰", near ? $"13번 의뢰서를 화면 가운데에 맞추고 [{GameControls.Label(GameAction.Interact)}]를 누르세요." : "현관 옆 게시판에서 의뢰서를 확인하세요.");
    }

    private string GetCleaningHint()
    {
        if (wheel.IsOpen)
        {
            return wheel.Selection == ToolWheel.ETool.Mop
                ? $"대걸레를 선택했습니다. {GameControls.Label(GameAction.Wheel)} 버튼을 놓으세요."
                : "오른쪽 아래의 대걸레로 마우스를 옮기세요.";
        }
        if (!mop.gameObject.activeInHierarchy)
        {
            return $"{GameControls.Label(GameAction.Wheel)} 버튼을 길게 눌러 도구를 펼치세요.";
        }
        if (wheel.TryGetFloorTarget(out FloorDirt target) && target == mud)
        {
            return mud.Progress > 0f
                ? $"{GameControls.Label(GameAction.Use)} 버튼을 계속 눌러 발자국을 지우세요."
                : $"{GameControls.Label(GameAction.Use)} 버튼을 길게 눌러 닦으세요.";
        }
        Vector3 offset = mud.transform.position - body.transform.position;
        offset.y = 0f;
        return offset.sqrMagnitude > 1.8f * 1.8f
            ? "금색 표시가 있는 발자국에 조금 더 가까이 가세요."
            : "바닥의 발자국을 화면 가운데에 맞추세요.";
    }

    private void Wake()
    {
        float t = Mathf.Clamp01(elapsed / WakeDuration);
        float sit = Mathf.SmoothStep(0f, 1f, t / 0.55f);
        float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, t));
        Vector3 position = Vector3.Lerp(pillow.position, sitting.position, sit);
        Quaternion look = Quaternion.Slerp(pillow.rotation, sitting.rotation, sit);
        eyes.transform.SetPositionAndRotation(Vector3.Lerp(position, standingEye, rise), Quaternion.Slerp(look, standingLook, rise));
        fade.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t * 3f));
        if (t >= 1f)
        {
            stage = Stage.Walk;
            SetControls(true);
        }
    }

    private void CloseLetter()
    {
        paper.SetActive(false);
        stage = Stage.Board;
        SetControls(true);
    }

    private Vector3 departure;
    private Quaternion departureRotation;
    private Quaternion departureLook;

    private void Travel(bool _returning, float _delta)
    {
        float t = elapsed / FadeDuration;
        if (!_returning)
        {
#if ENABLE_INPUT_SYSTEM
            bool cancel = Keyboard.current?.escapeKey.wasPressedThisFrame == true;
#else
            bool cancel = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (loading.Delayed && Application.isFocused && cancel)
            {
                loading.gameObject.SetActive(false);
                ReturnHome();
                AcceptedLetter = null;
                paper.SetActive(true);
                stage = Stage.Reading;
                return;
            }
            if (!loading.Advance(_delta))
            {
                return;
            }
            SetControls(true);
            stage = Stage.Field;
            washTrack.SetActive(true);
            ShowCleanliness(0f, hoofprints.Length);
            elapsed = 0f;
            if (!wheel.HasWipingTool && wheel.Selection == ToolWheel.ETool.Mop)
            {
                wheel.Equip(ToolWheel.ETool.Mop);
            }
            Show("의뢰 수락   /   " + AcceptedLetter.Place, AcceptedLetter.Objectives[0].Description);
            return;
        }
        if (destination.activeSelf && t >= 1f)
        {
            fade.color = Color.black;
            ReturnHome();
            elapsed = FadeDuration;
            return;
        }
        fade.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(t - 1f)));
        if (t >= 2f)
        {
            SetControls(true);
            enabled = false;
            onFinished.Invoke();
        }
    }

    private void ReturnHome()
    {
        destination.SetActive(false);
        room.SetActive(true);
        body.enabled = false;
        body.transform.SetPositionAndRotation(departure, departureRotation);
        eyes.transform.rotation = departureLook;
        body.enabled = true;
    }

    private GameObject ActivateField()
    {
        room.SetActive(false);
        destination.SetActive(true);
        return destination;
    }

    private void EnterField()
    {
        MoveTo(arrival);
    }

    private void MoveTo(Transform _target)
    {
        body.enabled = false;
        body.transform.SetPositionAndRotation(_target.position, Quaternion.Euler(0f, _target.eulerAngles.y, 0f));
        eyes.transform.rotation = _target.rotation;
        body.enabled = true;
    }

    private void ShowCleanliness(float _progress, int _remaining)
    {
        int percent = SurfaceProgressView.CleanlinessPercent(_progress, _remaining);
        if (lastProgress != percent)
        {
            lastProgress = percent;
            washProgress.anchorMax = new Vector2(percent / 100f, 0f);
            washPercent.text = $"청결도 {percent}%";
        }
    }

    private void TrackContract()
    {
        int remaining = 0;
        float progress = 0f;
        FloorDirt next = null;
        foreach (FloorDirt dirt in hoofprints)
        {
            progress += dirt.Progress;
            if (dirt.gameObject.activeSelf)
            {
                remaining++;
                if (next == null)
                {
                    next = dirt;
                }
            }
        }
        ShowCleanliness(progress / hoofprints.Length, remaining);
        if (remaining == 0)
        {
            marker.gameObject.SetActive(false);
            Show("청소 완료   /   " + AcceptedLetter.Place, $"[{GameControls.Label(GameAction.Interact)}]  내 집으로 돌아가기");
            stage = Stage.Done;
            elapsed = 0f;
            return;
        }
        if (elapsed < 2.5f)
        {
            return;
        }
        PointAt(next.transform);
        if (lastRemaining != remaining)
        {
            lastRemaining = remaining;
            Show(AcceptedLetter.Place + "   /   남은 오염 " + remaining + " / " + hoofprints.Length,
                "대걸레로 문간부터 안장걸이까지 발굽 자국을 닦으세요.");
        }
    }

    private bool PointAt(Transform _target)
    {
        Vector3 point = eyes.WorldToViewportPoint(_target.position);
        if (point.z <= 0f)
        {
            point.x = point.x < 0.5f ? 1f : 0f;
            point.y = 0.5f;
        }
        Vector2 anchor = new Vector2(Mathf.Clamp(point.x, 0.05f, 0.95f), Mathf.Clamp(point.y, 0.21f, 0.91f));
        marker.anchorMin = marker.anchorMax = anchor;
        marker.gameObject.SetActive(!wheel.IsOpen);
        bool visible = point.z > 0f && point.x >= 0.2f && point.x <= 0.8f && point.y >= 0.15f && point.y <= 0.85f;
        return visible && Vector3.Distance(eyes.transform.position, _target.position) < 2.35f;
    }

    private void ReadLetter()
    {
        QuestLetter letter = offer;
        title.text = letter.Title;
        client.text = letter.Place + "   /   " + letter.Client;
        story.text = letter.Story;
        objective.text = letter.Objectives[0].Description;
        reward.text = string.Join(" · ", letter.Objectives[0].Tools) + "     /     은화 " + letter.RewardSilver + "닢";
        HideGuide();
        SetControls(false);
        letterKeys.text = $"[{GameControls.Label(GameAction.Interact)}]  수락하고 출발      [{GameControls.Label(GameAction.CloseLetter)}]  닫기";
        paper.SetActive(true);
        hands.PlayLetterSound();
        stage = Stage.Reading;
    }

    private void Show(string _step, string _hint)
    {
        guide.SetActive(true);
        step.text = _step;
        hint.text = _hint;
    }

    private void HideGuide()
    {
        guide.SetActive(false);
        marker.gameObject.SetActive(false);
    }
}
