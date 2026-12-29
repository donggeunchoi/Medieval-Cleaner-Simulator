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
    [SerializeField, Min(0f)] private float jumpHeight = 1.2f;
    [SerializeField, Min(0f)] private float crouchHeight = 1.1f;
    [SerializeField, Min(0f)] private float sensitivity = 1f;
    [SerializeField, Range(0f, 89f)] private float pitchLimit = 80f;

    internal event System.Action EscapeRequested;
    internal float LookSensitivity
    {
        get => sensitivity;
        set => sensitivity = Mathf.Max(0f, value);
    }

    private int enabledFrame;
    private CharacterController controller;
    private Transform view;
    private PlayerHands hands;
    private float pitch;
    private bool waitingForRelease;
    private bool crouching;
    private bool wantsCrouch;
    private float verticalSpeed;
    private float standingHeight;
    private Vector3 standingCenter;
    private Vector3 standingView;
    // 플레이어 자신과 머리 위 장애물 하나만 구별하면 된다.
    private readonly Collider[] overlaps = new Collider[2];

    private void Awake()
    {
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
        Cursor.lockState = _locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !_locked;
        waitingForRelease = !_locked;
    }

    private void Update()
    {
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
        bool jump = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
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
        bool jump = Input.GetKeyDown(KeyCode.Space);
        bool toggleCrouch = Input.GetKeyDown(KeyCode.C);
        Vector2 look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
#endif
        if (hands != null && hands.Window.Active)
        {
            hands.Window.Tick(look, wipe, escape || openWheel);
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
            Move(Vector2.zero, false, false, false);
            return;
        }

        waitingForRelease = waitingForRelease && (forward || back || left || right || run || jump);
        Vector2 move = new Vector2((right ? 1 : 0) - (left ? 1 : 0), (forward ? 1 : 0) - (back ? 1 : 0));
        ApplyLook(look);
        Move(waitingForRelease ? Vector2.zero : move, run, jump && !waitingForRelease, toggleCrouch && !waitingForRelease);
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
        }

        crouching = _crouch;
        float height = crouching ? Mathf.Clamp(crouchHeight, controller.radius * 2f, standingHeight) : standingHeight;
        Vector3 drop = Vector3.down * (standingHeight - height);
        controller.height = height;
        controller.center = standingCenter + drop * 0.5f;
        view.localPosition = standingView + drop;
    }

    private void Move(Vector2 _input, bool _run, bool _jump, bool _toggleCrouch)
    {
        bool grounded = controller.isGrounded;
        if (_toggleCrouch)
        {
            wantsCrouch = !wantsCrouch;
        }

        // 낮은 천장 아래에서는 일어서기 요청을 유지한다.
        SetCrouching(wantsCrouch);
        float speed = crouching ? crouchSpeed : (_run ? runSpeed : walkSpeed);
        Vector2 direction = Vector2.ClampMagnitude(_input, 1f);
        Vector3 velocity = (transform.right * direction.x + transform.forward * direction.y) * speed;
        float gravity = Physics.gravity.y;
        if (grounded)
        {
            verticalSpeed = _jump && !crouching ? Mathf.Sqrt(-2f * gravity * jumpHeight) : 0f;
        }

        float deltaTime = Time.deltaTime;
        velocity.y = verticalSpeed + gravity * deltaTime * 0.5f;
        verticalSpeed += gravity * deltaTime;
        CollisionFlags hits = controller.Move(velocity * deltaTime);
        if (hands != null && hands.isActiveAndEnabled)
        {
            hands.Arms.Move(controller.velocity, controller.isGrounded, crouching, runSpeed);
        }
        // 떨어지는 중에도 단을 넘으려고 몸을 들어 올리다 천장에 닿는다. 이때 속도를 지우면 천장 밑에 떠서 움직인다
        bool hitCeiling = (hits & CollisionFlags.Above) != 0 && verticalSpeed > 0f;
        if (hitCeiling || (hits & CollisionFlags.Below) != 0)
        {
            verticalSpeed = 0f;
        }
    }
}
