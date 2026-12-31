using Core.Managers;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public sealed class FirstPersonPlayer : MonoBehaviour
{
    [SerializeField, Min(0f)] private float walkSpeed = 3f;
    [SerializeField, Min(0f)] private float runSpeed = 5.5f;
    [SerializeField, Min(0f)] private float crouchSpeed = 1.5f;
    [SerializeField, Min(0f)] private float crouchHeight = 1.1f;
    [SerializeField, Min(0.01f)] private float crouchSeconds = 0.3f;
    [SerializeField, Min(0f)] private float sensitivity = 1f;
    [SerializeField, Range(0f, 89f)] private float pitchLimit = 80f;
    // 작업하는 손 쪽으로 돌리는 비율과 걸리는 시간. 이보다 옆에 있는 것은 끝까지 따라가지 않는다
    [SerializeField, Range(0f, 1f)] private float glanceShare = 0.6f;
    [SerializeField, Min(0.05f)] private float glanceSeconds = 0.5f;
    [SerializeField, Range(0f, 90f)] private float glanceLimit = 60f;

    internal event System.Action EscapeRequested;
    internal float LookSensitivity
    {
        get => sensitivity;
        set => sensitivity = Mathf.Max(0f, value);
    }

    [SerializeField] private SoundManager.Footsteps footsteps = new SoundManager.Footsteps();
    private int enabledFrame;
    private CharacterController controller;
    private Transform view;
    private PlayerHands hands;
    private float pitch;
    private float glanceBlend;
    private Vector3 glancePoint;
    private bool waitingForRelease;
    private bool crouching;
    private bool wantsCrouch;
    private bool scrubbing;
    private bool keepAim;
    // 0은 선 눈높이, 1은 앉은 눈높이
    private float crouchBlend;
    private float verticalSpeed;
    private float standingHeight;
    private Vector3 standingCenter;
    private Vector3 standingView;
    // 플레이어 자신과 머리 위 장애물 하나만 구별하면 된다.
    private readonly Collider[] overlaps = new Collider[2];

    private void Awake()
    {
        float savedSensitivity = PlayerPrefs.GetFloat(GamePauseMenu.SensitivityKey, LookSensitivity);
        if (float.IsFinite(savedSensitivity))
        {
            LookSensitivity = Mathf.Clamp(savedSensitivity, 0.1f, 2.5f);
        }
        controller = GetComponent<CharacterController>();
        view = GetComponentInChildren<Camera>().transform;
        hands = view.GetComponent<PlayerHands>();
        standingHeight = controller.height;
        standingCenter = controller.center;
        standingView = view.localPosition;
    }

    private void OnEnable()
    {
        enabledFrame = Time.frameCount;
        pitch = Mathf.DeltaAngle(0f, view.localEulerAngles.x);
        SetCursorLocked(true);
    }

    private void OnDisable()
    {
        SetCursorLocked(false);
    }

    private void OnApplicationFocus(bool _focused)
    {
        if (!_focused)
        {
            SetCursorLocked(false);
        }
    }

    private void SetCursorLocked(bool _locked)
    {
        if (_locked)
        {
            // 연출 뒤 남은 수평 오프셋으로 시점이 몸 주위를 돌지 않도록 눈높이만 유지한다.
            view.localPosition = new Vector3(standingView.x, view.localPosition.y, standingView.z);
        }
        else
        {
            footsteps.Stop();
        }
        Cursor.lockState = _locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !_locked;
        waitingForRelease = !_locked;
    }

    private void Update()
    {
        if (hands != null)
        {
            hands.HandLook = Vector2.zero;
        }
        if (!Application.isFocused)
        {
            return;
        }

#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        bool openWheel = mouse != null && mouse.rightButton.wasPressedThisFrame;
        bool holdingWheel = mouse != null && mouse.rightButton.isPressed;
        float scroll = mouse == null ? 0f : mouse.scroll.ReadValue().y;
        bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
        bool wipe = mouse != null && mouse.leftButton.isPressed;
        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
        bool forward = keyboard != null && keyboard.wKey.isPressed;
        bool back = keyboard != null && keyboard.sKey.isPressed;
        bool left = keyboard != null && keyboard.aKey.isPressed;
        bool right = keyboard != null && keyboard.dKey.isPressed;
        bool run = keyboard != null && keyboard.shiftKey.isPressed;
        bool toggleCrouch = keyboard != null && keyboard.cKey.wasPressedThisFrame;
        const float degreesPerPixel = 0.1f;
        Vector2 look = mouse != null ? mouse.delta.ReadValue() * degreesPerPixel : Vector2.zero;
#else
        bool openWheel = Input.GetMouseButtonDown(1);
        bool holdingWheel = Input.GetMouseButton(1);
        float scroll = Input.mouseScrollDelta.y;
        bool escape = Input.GetKeyDown(KeyCode.Escape);
        bool wipe = Input.GetMouseButton(0);
        bool click = Input.GetMouseButtonDown(0);
        bool forward = Input.GetKey(KeyCode.W);
        bool back = Input.GetKey(KeyCode.S);
        bool left = Input.GetKey(KeyCode.A);
        bool right = Input.GetKey(KeyCode.D);
        bool run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        bool toggleCrouch = Input.GetKeyDown(KeyCode.C);
        Vector2 look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
#endif
        if (hands != null && hands.Window.Active)
        {
            hands.Window.Tick(look * sensitivity, wipe, escape || openWheel);
            waitingForRelease = true;
            return;
        }

        if (hands != null && hands.Assembly.Active)
        {
            hands.HandLook = look * sensitivity;
            hands.Assembly.Tick(look * sensitivity, escape || openWheel);
            hands.Arms.Move(Vector3.zero, true, crouching, runSpeed);
            waitingForRelease = true;
            return;
        }

        if (escape)
        {
            // 상점이나 의뢰서를 닫은 키로 메뉴가 다시 열리지 않게 한다.
            if (enabledFrame == Time.frameCount)
            {
                return;
            }
            if (EscapeRequested != null)
            {
                EscapeRequested.Invoke();
                return;
            }
            SetCursorLocked(false);
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            if (click)
            {
                SetCursorLocked(true);
                waitingForRelease = true;
            }
            return;
        }

        if (hands != null && hands.HandleWheel(openWheel, holdingWheel, look, scroll))
        {
            waitingForRelease = true;
            Move(Vector2.zero, false, false);
            return;
        }

        if (hands != null && hands.HoldsView)
        {
            hands.HandLook = look * sensitivity;
            waitingForRelease = true;
            Move(Vector2.zero, false, false);
            return;
        }

        waitingForRelease = waitingForRelease && (forward || back || left || right || run);
        Vector2 move = new Vector2((right ? 1 : 0) - (left ? 1 : 0), (forward ? 1 : 0) - (back ? 1 : 0));
        ApplyLook(look);
        Move(waitingForRelease ? Vector2.zero : move, run, toggleCrouch && !waitingForRelease);
    }

    // 풀무질처럼 손이 화면 밖에서 움직이는 작업은 그쪽으로 시점을 조금 돌린다. 몸과 조준 방향은 그대로다
    private void TurnToGlance()
    {
        if (hands == null || (!hands.Glance.HasValue && glanceBlend <= 0f))
        {
            return;
        }
        if (hands.Glance.HasValue)
        {
            glancePoint = hands.Glance.Value;
        }
        glanceBlend = Mathf.MoveTowards(glanceBlend, hands.Glance.HasValue ? 1f : 0f, Time.deltaTime / glanceSeconds);
        Vector3 offset = transform.InverseTransformPoint(glancePoint) - view.localPosition;
        float distance = new Vector2(offset.x, offset.z).magnitude;
        float share = glanceShare * Mathf.SmoothStep(0f, 1f, glanceBlend);
        float yaw = Mathf.Clamp(Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg, -glanceLimit, glanceLimit) * share;
        float tilt = Mathf.Lerp(pitch, Mathf.Atan2(-offset.y, distance) * Mathf.Rad2Deg, share);
        Quaternion straight = Quaternion.Euler(pitch, 0f, 0f);
        view.localRotation = Quaternion.Euler(tilt, yaw, 0f);
        hands.GlanceTurn = Quaternion.Inverse(straight) * view.localRotation;
    }

    private void ApplyLook(Vector2 _look)
    {
        if (_look == Vector2.zero)
        {
            return;
        }

        transform.Rotate(Vector3.up, _look.x * sensitivity);
        pitch = Mathf.Clamp(pitch - _look.y * sensitivity, -pitchLimit, pitchLimit);
        view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void SetCrouching(bool _crouch)
    {
        if (crouching == _crouch)
        {
            return;
        }

        if (!_crouch)
        {
            Vector3 top = transform.TransformPoint(standingCenter + Vector3.up * (standingHeight * 0.5f - controller.radius));
            Vector3 bottom = top - Vector3.up * (standingHeight - controller.height);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, controller.radius, overlaps, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (overlaps[i] != controller)
                {
                    return;
                }
            }
            SetBodyDrop(0f);
        }
        crouching = _crouch;
    }

    private void SetBodyDrop(float _drop)
    {
        controller.height = standingHeight - _drop;
        controller.center = standingCenter + Vector3.down * (_drop * 0.5f);
    }

    // 앉을 때는 몸이 눈높이를 따라 낮아진다. 몸이 먼저 작아지면 눈이 몸 밖으로 나와 조준이 자기 몸에 막힌다.
    // 일어설 때는 공간을 확인한 몸이 먼저 커지고 눈이 따라간다. 솔질로 앉고 설 때는 닦던 곳이 화면 중앙에 남도록 고개를 맞춘다.
    private void EaseView()
    {
        float target = crouching ? 1f : 0f;
        if (crouchBlend == target)
        {
            keepAim = false;
            return;
        }

        RaycastHit hit = default;
        bool aimed = keepAim && hands.TryAim(out hit);
        crouchBlend = Mathf.MoveTowards(crouchBlend, target, Time.deltaTime / crouchSeconds);
        float depth = standingHeight - Mathf.Clamp(crouchHeight, controller.radius * 2f, standingHeight);
        float drop = Mathf.SmoothStep(0f, depth, crouchBlend);
        view.localPosition = standingView + Vector3.down * drop;
        if (crouching)
        {
            SetBodyDrop(drop);
        }
        if (!aimed)
        {
            return;
        }

        Vector3 offset = hit.point - view.position;
        float distance = new Vector2(offset.x, offset.z).magnitude;
        pitch = Mathf.Clamp(Mathf.Atan2(-offset.y, distance) * Mathf.Rad2Deg, -pitchLimit, pitchLimit);
        view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void Move(Vector2 _input, bool _run, bool _toggleCrouch)
    {
        // 현장 전환 중 입력과 충돌체가 서로 다른 프레임에 복구될 수 있다.
        if (!controller.enabled)
        {
            verticalSpeed = 0f;
            return;
        }
        bool grounded = controller.isGrounded;
        if (_toggleCrouch)
        {
            wantsCrouch = !wantsCrouch;
        }

        // 낮은 천장 아래에서는 일어서기 요청을 유지한다.
        if (scrubbing != (hands != null && hands.WorksLow))
        {
            scrubbing = !scrubbing;
            keepAim = true;
        }
        SetCrouching(wantsCrouch || scrubbing);
        EaseView();
        TurnToGlance();
        float speed = crouching ? crouchSpeed : (_run ? runSpeed : walkSpeed);
        Vector2 direction = Vector2.ClampMagnitude(_input, 1f);
        Vector3 velocity = (transform.right * direction.x + transform.forward * direction.y) * speed;
        float gravity = Physics.gravity.y;
        if (grounded)
        {
            verticalSpeed = 0f;
        }

        float deltaTime = Time.deltaTime;
        velocity.y = verticalSpeed + gravity * deltaTime * 0.5f;
        verticalSpeed += gravity * deltaTime;
        CollisionFlags hits = controller.Move(velocity * deltaTime);
        Vector3 actual = controller.velocity;
        float horizontalSpeed = controller.isGrounded && direction.sqrMagnitude > 0f
            ? Mathf.Min(new Vector2(actual.x, actual.z).magnitude, speed)
            : 0f;
        footsteps.Move(horizontalSpeed, _run && !crouching && horizontalSpeed > walkSpeed, crouching);
        if (hands != null && hands.isActiveAndEnabled)
        {
            hands.Arms.Move(controller.velocity, controller.isGrounded, crouching, runSpeed);
        }
        // 떨어지는 중에도 단을 넘으려고 몸을 들어 올리다 천장에 닿는다. 이때 속도를 지우면 떠서 움직이므로 바닥만 확인한다
        if ((hits & CollisionFlags.Below) != 0)
        {
            verticalSpeed = 0f;
        }
    }
}
