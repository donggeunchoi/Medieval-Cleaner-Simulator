using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class BakeryEntrance : MonoBehaviour
{
    [SerializeField] private Transform hinge;
    [SerializeField] private BoxCollider door;
    [SerializeField] private CharacterController body;
    [SerializeField] private FirstPersonPlayer movement;
    [SerializeField] private PlayerHands hands;
    [SerializeField] private Transform view;
    [SerializeField] private ToolWheel wheel;
    [SerializeField] private Transform overlook;
    [SerializeField] private float reach = 2.35f;
    [SerializeField] private float swingSeconds = 1.05f;
    [SerializeField] private float walkSpeed = 2.2f;
    [SerializeField] private float turnDegrees = 61f;

    private const float Swing = 176f;
    private const float ScanSeconds = 4.4f;
    private const float DownwardSpeed = 2f;
    private bool available;
    private bool playing;
    private bool skipScan;
    private float elapsed;
    private float walkSeconds;
    private Quaternion closed;
    private Quaternion startFacing;
    private Quaternion startPitch;
    private Vector3 startPosition;
    private Vector3 eyeOffset;

    private void Update()
    {
        if (!Application.isFocused)
        {
            available = false;
            return;
        }

#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        bool use = keyboard != null && keyboard.eKey.wasPressedThisFrame;
        bool skip = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
#else
        bool use = Input.GetKeyDown(KeyCode.E);
        bool skip = Input.GetKeyDown(KeyCode.Space);
#endif
        if (playing)
        {
            skipScan |= use || skip;
            Advance(Time.deltaTime);
            return;
        }

        available = Cursor.lockState == CursorLockMode.Locked && CanEnter();
        if (available && use)
        {
            Begin();
        }
    }

    private bool CanEnter()
    {
        Vector3 local = transform.InverseTransformPoint(body.transform.position);
        if (local.z < -0.15f || local.z > reach || Mathf.Abs(local.x) > 0.58f ||
            !body.isGrounded || !movement.enabled || !hands.enabled || wheel.IsOpen || hands.Window.Active)
        {
            return false;
        }

        return Physics.Raycast(view.position, view.forward, out RaycastHit hit, reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.collider == door;
    }

    private void Begin()
    {
        playing = true;
        available = false;
        closed = hinge.localRotation;
        eyeOffset = view.localPosition;
        startPosition = body.transform.position;
        startFacing = body.transform.rotation;
        startPitch = view.localRotation;
        walkSeconds = Mathf.Max(0.65f, Vector3.Distance(startPosition, overlook.position) / walkSpeed);
        movement.enabled = false;
        hands.enabled = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Advance(float _delta)
    {
        elapsed += _delta;
        float swing = Mathf.SmoothStep(0f, 1f, elapsed / swingSeconds);
        hinge.localRotation = closed * Quaternion.Euler(0f, Swing * swing, 0f);
        Quaternion forward = overlook.rotation;
        body.transform.rotation = Quaternion.Slerp(startFacing, forward, swing);
        view.localRotation = Quaternion.Slerp(startPitch, Quaternion.identity, swing);

        // 문짝이 통로를 비운 뒤 실제 계단 충돌을 따라 이동한다.
        float walk = Mathf.Clamp01((elapsed - swingSeconds) / walkSeconds);
        Vector3 target = Vector3.Lerp(startPosition, overlook.position, Mathf.SmoothStep(0f, 1f, walk));
        Vector3 shift = target - body.transform.position;
        shift.y = -DownwardSpeed * _delta;
        float previousHeight = view.position.y;
        body.Move(shift);
        // 계단 높이만큼 카메라가 한 프레임에 튀지 않도록 눈높이를 따라간다.
        float correction = previousHeight - body.transform.TransformPoint(eyeOffset).y;
        view.localPosition = eyeOffset + Vector3.up * (correction * Mathf.Exp(-14f * _delta));

        float scan = elapsed - swingSeconds - walkSeconds;
        if (scan < 0f)
        {
            return;
        }

        if (skipScan || scan >= ScanSeconds)
        {
            enabled = false;
            return;
        }

        float yaw = -Sweep(scan, 0.15f, 1.05f) + 2f * Sweep(scan, 1.45f, 3.05f) - Sweep(scan, 3.45f, ScanSeconds);
        body.transform.rotation = forward * Quaternion.Euler(0f, turnDegrees * yaw, 0f);
        float tilt = Sweep(scan, 0f, 0.7f) - Sweep(scan, 3.6f, ScanSeconds);
        view.localRotation = Quaternion.Euler(9f * tilt, 0f, 0f);
    }

    private static float Sweep(float _time, float _start, float _end)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_start, _end, _time));
    }

    private void OnDisable()
    {
        available = false;
        SetPrompt(null);
        if (!playing)
        {
            return;
        }

        playing = false;
        if (movement != null && hands != null && gameObject.activeInHierarchy)
        {
            view.localPosition = eyeOffset;
            hands.enabled = true;
            movement.enabled = true;
        }
    }

    internal static event System.Action<FirstPersonPlayer, string> PromptChanged;
    private string lastPrompt;

    private void LateUpdate()
    {
        SetPrompt(available ? "[E]  빵집 문 열기" : playing && !skipScan ? "[Space]  둘러보기 건너뛰기" : null);
    }

    private void SetPrompt(string _message)
    {
        if (lastPrompt == _message)
        {
            return;
        }
        lastPrompt = _message;
        PromptChanged?.Invoke(movement, _message);
    }
}
