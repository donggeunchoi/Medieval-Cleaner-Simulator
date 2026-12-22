using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class FirstMorning : MonoBehaviour
{
    private enum Stage { Wake, Walk, Wash, Exit, Crossing, Board, Reading, Done }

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
    [SerializeField] private Transform door;
    [SerializeField] private Transform outside;
    [SerializeField] private Transform board;
    [SerializeField] private TextAsset letters;
    [SerializeField] private string letterId = "13";
    [SerializeField] private Image fade;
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
    private Stage stage;
    private Vector3 bedside;
    private Vector3 standingEye;
    private Quaternion standingLook;
    private float elapsed;
    private bool outdoors;

    private void Start()
    {
        BakeryEntrance.PromptChanged += OnBakeryPrompt;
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
        bool use = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        bool use = Input.GetKeyDown(KeyCode.E);
#endif
        bool acceptsInput = Application.isFocused && (stage == Stage.Reading || Cursor.lockState == CursorLockMode.Locked);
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
        if (stage == Stage.Crossing)
        {
            CrossDoor();
            return;
        }
        if (stage == Stage.Reading)
        {
            if (_use)
            {
                paper.SetActive(false);
                SetControls(true);
                stage = Stage.Done;
                elapsed = 0f;
                Show("첫 아침   /   완료", "의뢰서를 확인했습니다. 잠시 후 게시판에서 의뢰를 맡아 보세요.");
            }
            return;
        }
        if (stage == Stage.Done)
        {
            if (elapsed > 3f)
            {
                guide.SetActive(false);
                enabled = false;
                onFinished.Invoke();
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
            washTrack.SetActive(false);
            stage = Stage.Exit;
        }
        if (stage == Stage.Exit)
        {
            bool near = PointAt(door);
            Show("첫 아침   /   03   외출", near ? "[E]  현관문 열고 나가기" : "청소를 마쳤습니다. 현관문 앞으로 가서 문을 바라보세요.");
            if (free && near && _use)
            {
                HideGuide();
                SetControls(false);
                stage = Stage.Crossing;
                elapsed = 0f;
            }
            return;
        }
        if (stage == Stage.Board)
        {
            bool near = PointAt(board);
            Show("첫 아침   /   04   마을 게시판", near ? "[E]  의뢰서 읽기" : "금색 표시를 따라가서 게시판을 바라보세요.");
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

    private void CrossDoor()
    {
        float t = elapsed / FadeDuration;
        fade.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(t - 1f)));
        if (!outdoors && t >= 1f)
        {
            body.enabled = false;
            body.transform.SetPositionAndRotation(outside.position, outside.rotation);
            eyes.transform.localRotation = Quaternion.identity;
            body.enabled = true;
            room.SetActive(false);
            outdoors = true;
        }
        if (t >= 2f)
        {
            stage = Stage.Board;
            SetControls(true);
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
        bool visible = point.z > 0f && point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f;
        return visible && Vector3.Distance(eyes.transform.position, _target.position) < 2.35f;
    }

    private void ReadLetter()
    {
        QuestLetter letter = QuestLetterReader.Read(letters.text).Find(item => item.Id == letterId);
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
