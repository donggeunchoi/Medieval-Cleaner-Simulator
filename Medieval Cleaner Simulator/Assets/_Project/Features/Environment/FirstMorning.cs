using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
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
    [SerializeField] private CanvasGroup loadingPanel;
    [SerializeField] private Text loadingTitle;
    [SerializeField] private Text loadingStatus;
    [SerializeField] private RectTransform loadingProgress;
    [SerializeField] private Text loadingPercent;
    [SerializeField] private GameObject guide;
    [SerializeField] private Text step;
    [SerializeField] private Text hint;
    [SerializeField] private RectTransform marker;
    [SerializeField] private RectTransform washProgress;
    [SerializeField] private GameObject paper;
    [SerializeField] private Text title;
    [SerializeField] private Text client;
    [SerializeField] private Text story;
    [SerializeField] private Text objective;
    [SerializeField] private Text reward;

    [SerializeField] private GameObject washTrack;
    [SerializeField] private Text washPercent;
    [SerializeField] private GameObject bakeryPrompt;
    [SerializeField] private Text bakeryHint;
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
    private enum LoadStep { Departing, Activating, Positioning, Rendering, Ready }

    private LoadStep loadStep;
    private bool firstFrameRendered;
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
        SetControls(false);
        Tick(0f, false);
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
        bool back = Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame;
        bool use = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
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
            Travel(stage == Stage.Return);
            return;
        }
        if (stage == Stage.Reading)
        {
            if (_use)
            {
                AcceptedLetter = offer;
                paper.SetActive(false);
                loadingTitle.text = AcceptedLetter.Place;
                loadingPanel.alpha = 0f;
                loadingPanel.gameObject.SetActive(true);
                ShowLoading(LoadStep.Departing, "의뢰지로 이동 중");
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
                Show("첫 아침   /   01   이동", "WASD로 걷고 마우스로 주변을 둘러보세요.");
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
                washProgress.anchorMax = new Vector2(mud.Progress, 0f);
                int percent = Mathf.FloorToInt(mud.Progress * 100f);
                if (lastProgress != percent)
                {
                    lastProgress = percent;
                    washPercent.text = $"{percent}%";
                }
                Show("첫 아침   /   02   진흙 발자국", GetCleaningHint());
                return;
            }
            if (mop.gameObject.activeInHierarchy)
            {
                wheel.Equip(ToolWheel.ETool.Empty);
            }
            washTrack.SetActive(false);
            stage = Stage.Board;
            return;
        }
        if (stage == Stage.Board)
        {
            bool near = PointAt(board);
            marker.gameObject.SetActive(!near && free);
            Show("첫 아침   /   03   첫 의뢰", near ? "[E]  벽에 걸린 의뢰서 읽기" : "현관 옆 벽에 걸린 의뢰서를 확인하세요.");
            if (free && near && _use)
            {
                ReadLetter();
            }
        }
    }

    private string GetCleaningHint()
    {
        if (wheel.IsOpen)
        {
            return wheel.Selection == ToolWheel.ETool.Mop
                ? "대걸레를 선택했습니다. 마우스 오른쪽 버튼을 놓으세요."
                : "오른쪽 아래의 대걸레로 마우스를 옮기세요.";
        }
        if (!mop.gameObject.activeInHierarchy)
        {
            return "마우스 오른쪽 버튼을 길게 눌러 도구를 펼치세요.";
        }
        if (wheel.TryGetFloorTarget(out FloorDirt target) && target == mud)
        {
            return mud.Progress > 0f
                ? "마우스 왼쪽 버튼을 계속 눌러 발자국을 지우세요."
                : "마우스 왼쪽 버튼을 길게 눌러 닦으세요.";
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

    private void Travel(bool _returning)
    {
        float t = elapsed / FadeDuration;
        if (!_returning && loadStep != LoadStep.Ready && t >= 1f)
        {
            elapsed = FadeDuration;
            fade.color = Color.black;
            loadingPanel.alpha = 1f;
            PrepareDestination();
            return;
        }
        if (_returning && destination.activeSelf && t >= 1f)
        {
            fade.color = Color.black;
            destination.SetActive(false);
            MoveTo(village);
            elapsed = FadeDuration;
            return;
        }
        if (!_returning)
        {
            loadingPanel.alpha = Mathf.Clamp01(1f - Mathf.Abs(t - 1f));
        }
        fade.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(t - 1f)));
        if (t >= 2f)
        {
            SetControls(true);
            if (_returning)
            {
                enabled = false;
                onFinished.Invoke();
                return;
            }
            loadingPanel.gameObject.SetActive(false);
            stage = Stage.Field;
            elapsed = 0f;
            if (!wheel.HasWipingTool && wheel.Selection == ToolWheel.ETool.Mop)
            {
                wheel.Equip(ToolWheel.ETool.Mop);
            }
            Show("의뢰 수락   /   " + AcceptedLetter.Place, AcceptedLetter.Objectives[0].Description);
        }
    }

    // 실제 준비 단계별 완료율이다. 카메라가 현장을 그리기 전에는 암전을 풀지 않는다.
    private void PrepareDestination()
    {
        switch (loadStep)
        {
            case LoadStep.Departing:
            {
                ShowLoading(LoadStep.Activating, "현장 준비 중");
                break;
            }
            case LoadStep.Activating:
            {
                room.SetActive(false);
                destination.SetActive(true);
                ShowLoading(LoadStep.Positioning, "도착 위치 설정 중");
                break;
            }
            case LoadStep.Positioning:
            {
                MoveTo(arrival);
                firstFrameRendered = false;
                RenderPipelineManager.endCameraRendering += OnCameraRendered;
                ShowLoading(LoadStep.Rendering, "첫 화면 렌더링 중");
                break;
            }
            case LoadStep.Rendering:
            {
                if (firstFrameRendered)
                {
                    ShowLoading(LoadStep.Ready, "현장 준비 완료");
                }
                break;
            }
        }
    }

    private void MoveTo(Transform _target)
    {
        body.enabled = false;
        body.transform.SetPositionAndRotation(_target.position, Quaternion.Euler(0f, _target.eulerAngles.y, 0f));
        eyes.transform.rotation = _target.rotation;
        body.enabled = true;
    }

    private void OnCameraRendered(ScriptableRenderContext _context, Camera _camera)
    {
        if (_camera != eyes)
        {
            return;
        }
        firstFrameRendered = true;
        RenderPipelineManager.endCameraRendering -= OnCameraRendered;
    }

    private void OnDisable()
    {
        RenderPipelineManager.endCameraRendering -= OnCameraRendered;
    }

    private void ShowLoading(LoadStep _step, string _message)
    {
        loadStep = _step;
        float fraction = (float)_step / (int)LoadStep.Ready;
        loadingProgress.anchorMax = new Vector2(fraction, 1f);
        loadingStatus.text = _message;
        loadingPercent.text = $"{Mathf.RoundToInt(fraction * 100f)}%";
    }

    private void TrackContract()
    {
        int remaining = 0;
        FloorDirt next = null;
        foreach (FloorDirt dirt in hoofprints)
        {
            if (dirt.gameObject.activeSelf)
            {
                remaining++;
                if (next == null)
                {
                    next = dirt;
                }
            }
        }
        if (remaining == 0)
        {
            marker.gameObject.SetActive(false);
            Show("청소 완료   /   " + AcceptedLetter.Place, "[E]  마을로 돌아가기");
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
            Show(AcceptedLetter.Place + "   /   " + (hoofprints.Length - remaining) + " / " + hoofprints.Length,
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
        paper.SetActive(true);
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
