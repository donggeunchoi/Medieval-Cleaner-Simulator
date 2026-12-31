using Core.Managers;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class PlayerHands : MonoBehaviour
{
    [SerializeField] private AudioSource letterTurn;
    [SerializeField] private AudioSource toolWheelOpen;
    [SerializeField] private AudioSource toolSwitch;
    [SerializeField] private Transform handRoot;
    [SerializeField] private Transform crateGrip;
    [SerializeField] private Transform broomGrip;
    [SerializeField, Min(0f)] private float reach = 2f;
    [SerializeField, Min(0f)] private float placementReach = 4f;

    [SerializeField, Min(0f)] private float pickupDelay = 0.35f;
    [SerializeField] private Shader glowShader;

    [Header("치울 것 테두리")]
    [SerializeField] private Shader messShader;
    [SerializeField] private Color messColor = new Color(1f, 0.08f, 0.05f);
    // 1080p 화면 기준 픽셀
    [SerializeField, Min(0f)] private float messLineWidth = 3f;

    [SerializeField] private HandItem broomItem;
    [SerializeField] private LitterBag bag = new LitterBag();
    private ToolWheel wheelMenu;
    internal float PracticeReach { get; set; }
    // 켜져 있으면 마우스로 시점 대신 손에 든 실습 도구를 움직인다. 움직인 각도는 HandLook에 담긴다
    internal bool HoldsView { get; set; }
    internal Vector2 HandLook { get; set; }
    // 작업하는 동안 시점을 살짝 돌려 보여 줄 곳. 없으면 원래 보던 곳으로 돌아간다
    internal Vector3? Glance { get; set; }
    // 보여 주려고 돌린 만큼. 조준은 이것을 뺀 원래 방향으로 한다
    internal Quaternion GlanceTurn { get; set; } = Quaternion.identity;
    internal Vector3 AimDirection => transform.rotation * Quaternion.Inverse(GlanceTurn) * Vector3.forward;
    private WindowCleaning window;
    // Play 중 스크립트가 다시 로드되면 Awake 없이 일반 C# 객체만 사라질 수 있다.
    internal WindowCleaning Window => window ??= new WindowCleaning(GetComponent<Camera>(), wheelMenu.ClothGrip, wheelMenu.Cloth, wheelMenu.Sounds);
    private AssemblyView assembly;
    internal AssemblyView Assembly => assembly ??= new AssemblyView(transform);
    private readonly FindGrab grab = new FindGrab();
    private HandItem target;
    private PullAway pull;
    private float holdTime;
    private const float dropNoticeTime = 1.5f;
    private float dropBlockedUntil;
    private GUIStyle hintStyle;
    private int displayedLitterCount = -1;
    private string litterCountText;
    private readonly GUIContent hintContent = new GUIContent();
    private bool valid;
    private const float throwDelay = 0.25f;
    private const float throwChargeTime = 0.9f;
    private static readonly Vector3 throwSwing = new Vector3(-0.03f, 0.05f, -0.16f);
    private bool charging;
    private float chargeTime;
    private ThrownBundle thrown;
    // 짧게 누르면 내려놓기라서 잠깐 지난 뒤부터 힘이 모인다.
    private float ThrowPower => charging ? Mathf.Clamp01((chargeTime - throwDelay) / throwChargeTime) : 0f;
    private InteractionGlow glow;
    private LitterBin bin;
    private MessOutline outline;
    private IMess mess;
    private HandItem held;
    private bool ready;
    [SerializeField] private UniversalAdditionalCameraData cameraData;
    [SerializeField] private Transform bareGrip;
    [SerializeField] private Transform leftHand;
    [SerializeField] private Transform rightHand;
    private BareArms arms;
    internal BareArms Arms => arms ??= new BareArms(leftHand, rightHand);
    private Vector3 gripRest;
    private bool CarryingBundle => held != null && held.Kind == HandItem.EKind.Bundle;
    private bool CarryingBody => held != null && held.Kind == HandItem.EKind.Body;
    private static bool Controlling => Application.isFocused && Cursor.lockState == CursorLockMode.Locked;

    private void Awake()
    {
        gripRest = crateGrip.localPosition;
        bareGrip.gameObject.SetActive(true);
        wheelMenu = GetComponent<ToolWheel>();
    }

    private void OnEnable()
    {
        glow = new InteractionGlow(glowShader);
        outline = new MessOutline(messShader);
        RenderPipelineManager.beginCameraRendering += DrawGlow;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= DrawGlow;
        charging = false;
        grab.Finish(Arms, handRoot);
        wheelMenu.Close();
        wheelMenu.EndStroke();
        window?.Restore();
        assembly?.Restore();
        bareGrip.gameObject.SetActive(false);
        glow.Dispose();
        outline.Dispose();
    }

    private void DrawGlow(ScriptableRenderContext _context, Camera _camera)
    {
        if (_camera.gameObject != gameObject)
        {
            return;
        }

        if (mess != null)
        {
            outline.Draw(mess, _camera, cameraData, messColor, messLineWidth);
            return;
        }

        bool placing = held != null && held.UsesPlacement;
        HandItem item = placing ? held : target;
        Renderer[] parts = pull != null ? pull.Parts : item != null && item.isActiveAndEnabled ? item.Parts : null;
        glow.Draw(parts, !placing || valid, cameraData);
    }

    internal bool HandleWheel(bool _pressed, bool _holding, Vector2 _delta, float _scroll)
    {
        // 운반 중 우클릭은 배치 취소에만 사용한다.
        if (bag.Busy || (held != null && (held.IsCargo || held.UsesPlacement)))
        {
            return false;
        }

        if (_pressed && !wheelMenu.IsOpen)
        {
            wheelMenu.Open(held != null);
            SoundManager.PlayUiEffect(toolWheelOpen);
            target = null;
            holdTime = 0f;
            ready = false;
        }
        if (!wheelMenu.IsOpen)
        {
            return false;
        }

        wheelMenu.Select(_delta, _scroll);
        if (!_holding)
        {
            ToolWheel.ETool previous = wheelMenu.CurrentTool(held != null);
            Equip(wheelMenu.Selection);
            wheelMenu.Close();
            if (previous != wheelMenu.CurrentTool(held != null))
            {
                SoundManager.PlayUiEffect(toolSwitch);
            }
        }
        return true;
    }

    private void Equip(ToolWheel.ETool _tool)
    {
        if (held != null)
        {
            if (_tool == ToolWheel.ETool.Broom)
            {
                return;
            }
            // 빗자루를 보관했다가 같은 인스턴스를 다시 꺼낸다.
            held.gameObject.SetActive(false);
            Release();
        }

        wheelMenu.Equip(_tool);
        if (_tool == ToolWheel.ETool.Broom && broomItem != null)
        {
            broomItem.gameObject.SetActive(true);
            PickUp(broomItem);
            return;
        }

        crateGrip.gameObject.SetActive(false);
        broomGrip.gameObject.SetActive(false);
        handRoot.gameObject.SetActive(wheelMenu.HasWipingTool);
    }

    private void LateUpdate()
    {
        UpdateInteraction();
        // 조립 중에는 조준하지 않아도 다음에 만질 부품을 알려 준다
        mess = !Controlling ? null : Assembly.Active ? Assembly.Shown : FindMess();
        bool empty = (held == null || CarryingBundle) && !wheelMenu.HasWipingTool && !Window.Active;
        bool open = empty && !CarryingBundle && (bag.Busy || bag.Count > 0 || HoldsBag);
        bag.Show(open);
        if (open || CarryingBundle)
        {
            Vector3 swing = throwSwing * ThrowPower;
            Arms.HoldBag(CarryingBundle, swing);
            if (CarryingBundle)
            {
                held.SwingBundle(swing);
            }
            if (bag.Busy)
            {
                Arms.Deposit(bag.Progress);
            }
        }
        if (bareGrip.gameObject.activeSelf != (empty || grab.Busy))
        {
            bareGrip.gameObject.SetActive(empty || grab.Busy);
        }
        grab.Tick(Arms, handRoot);
    }

    private void UpdateInteraction()
    {
        pull = null;
        bin = null;
        if (!Controlling)
        {
            wheelMenu.Close();
            Window.Restore();
            Assembly.Restore();
            charging = false;
            wheelMenu.EndStroke();
            holdTime = 0f;
            target = null;
            ready = false;
            return;
        }

        if (grab.Busy)
        {
            return;
        }

        if (bag.Busy)
        {
            HandItem full = bag.Tick();
            if (!bag.Busy)
            {
                wheelMenu.Sounds.Pickup();
            }
            if (full != null)
            {
                PickUp(full);
            }
            return;
        }

        if (wheelMenu.IsOpen || Window.Active || Assembly.Active)
        {
            target = null;
            return;
        }

#if ENABLE_INPUT_SYSTEM
        bool interact = GameControls.Down(GameAction.Interact);
        bool click = GameControls.Down(GameAction.Use);
        bool cancel = GameControls.Down(GameAction.Wheel);
        float wheel = Mouse.current == null ? 0f : Mouse.current.scroll.ReadValue().y;
        bool fine = GameControls.Held(GameAction.Run);
        bool use = GameControls.Held(GameAction.Use);
        bool aiming = GameControls.Held(GameAction.Wheel);
#else
        bool interact = Input.GetKeyDown(KeyCode.E);
        bool click = Input.GetMouseButtonDown(0);
        bool cancel = Input.GetMouseButtonDown(1);
        float wheel = Input.mouseScrollDelta.y;
        bool fine = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        bool use = Input.GetMouseButton(0);
        bool aiming = Input.GetMouseButton(1);
#endif
        // 커서를 다시 잠그는 클릭으로 쓰레기를 치우지 않는다.
        if (!ready)
        {
            ready = !use;
            return;
        }

        // 줍는 클릭이 걸레질이나 물건 집기로 이어지지 않도록 버튼을 뗄 때까지 다른 동작을 막는다
        Transform find = click && PickFind != null ? PickFind() : null;
        if (find != null)
        {
            grab.Begin(find, transform);
            target = null;
            holdTime = 0f;
            ready = false;
            wheelMenu.EndStroke();
            return;
        }

        if (click && held == null && wheelMenu.CanWashWindow && Window.TryBegin())
        {
            target = null;
            holdTime = 0f;
            ready = false;
            return;
        }

        if (wheelMenu.HasWipingTool)
        {
            target = null;
            if (interact && wheelMenu.BrushEquipped && UserManager.Instance && wheelMenu.TryGetFloorTarget(out FloorDirt stain) && UserManager.Instance.UseFieldCleaner(stain))
            {
                wheelMenu.Sounds.Pour();
                return;
            }
            wheelMenu.Wipe(use);
            return;
        }

        if (CarryingBundle && ChargeThrow(cancel, aiming))
        {
            return;
        }

        float turn = wheel == 0f ? 0f : Mathf.Sign(wheel) * (fine ? 1f : 15f);
        Interact(interact, click, use, cancel, turn);
    }

    // 우클릭을 누르는 동안 힘을 모으고 떼는 순간 던진다. 짧게 누르면 내려놓는다. 우클릭을 처리했으면 참을 반환한다.
    private bool ChargeThrow(bool _pressed, bool _holding)
    {
        if (_pressed)
        {
            charging = true;
            chargeTime = 0f;
        }
        if (!charging)
        {
            return false;
        }

        target = null;
        if (_holding)
        {
            chargeTime += Time.deltaTime;
            return true;
        }

        float power = ThrowPower;
        bool longPress = chargeTime >= throwDelay;
        charging = false;
        if (longPress)
        {
            Throw(power);
        }
        else
        {
            Drop();
        }
        return true;
    }

    private void Throw(float _power)
    {
        ThrownBundle bundle = held.GetComponent<ThrownBundle>();
        if (!bundle.TryLaunch(transform, GetComponentInParent<CharacterController>(), _power, reach))
        {
            dropBlockedUntil = Time.time + dropNoticeTime;
            return;
        }
        thrown = bundle;
        Release();
    }

    private void Drop()
    {
        if (!held.TryDrop(transform))
        {
            dropBlockedUntil = Time.time + dropNoticeTime;
            return;
        }
        Release();
    }

    // 화면 중앙 점이 닿은 치울 것. 손과 도구가 실제로 닿는 거리에서만 찾는다.
    private IMess FindMess()
    {
        if (Window.Active)
        {
            return Unfinished(Window.Pane);
        }
        if (held != null && held.Kind != HandItem.EKind.Broom)
        {
            return null;
        }
        if (pull != null)
        {
            return pull;
        }
        if (target != null)
        {
            return Unfinished(target);
        }
        if (!wheelMenu.TryAim(out RaycastHit hit))
        {
            return null;
        }
        if (hit.collider.TryGetComponent(out PracticeArea area))
        {
            PracticeTarget ready = area.Ready;
            return ready != null && hit.distance <= PracticeReach ? Unfinished(ready) : null;
        }
        if (!hit.collider.TryGetComponent(out IMess found))
        {
            return null;
        }
        float limit = found is PracticeTarget ? PracticeReach : reach;
        return found is DirtSurface || hit.distance <= limit ? Unfinished(found) : null;
    }

    private static IMess Unfinished(IMess _mess)
    {
        return _mess.NeedsCleaning ? _mess : null;
    }

    private RaycastHit Aim()
    {
        // 바닥을 조준할 때는 눈높이까지 포함한 사선 거리가 필요하다.
        float distance = held == null ? reach : placementReach;
        if (!Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            hit.point = transform.position + transform.forward * distance;
        }

        return hit;
    }

    private void Interact(bool _interact, bool _click, bool _use, bool _cancel, float _turn)
    {
        RaycastHit hit = Aim();
        if (held != null)
        {
            if (held.Kind == HandItem.EKind.Broom)
            {
                // 장비는 도구 휠로만 바꾸거나 넣는다. E로 떨어뜨리지 않는다.
                wheelMenu.Sweep(broomGrip, _use);
                return;
            }

            if (_cancel)
            {
                if (held.IsCargo)
                {
                    Drop();
                    return;
                }
                held.Restore();
                Release();
                return;
            }

            if (held.IsCargo)
            {
                target = null;
                if (hit.collider != null && hit.collider.TryGetComponent(out HandItem cart) && cart.CanReceive(held))
                {
                    target = cart;
                    if (_click && held.TryDeliverTo(cart))
                    {
                        Release();
                    }
                }
                return;
            }

            valid = held.Preview(hit, _turn);
            if ((_click || _interact) && valid && held.TryPlace(hit))
            {
                Release();
            }
            return;
        }

        if (hit.collider != null && hit.collider.TryGetComponent(out pull))
        {
            target = null;
            holdTime = 0f;
            if (_use)
            {
                Arms.Pull(pull.Progress);
                if (pull.Pull(Time.deltaTime))
                {
                    pull = null;
                }
            }
            return;
        }

        bin = null;
        if (hit.collider != null && bag.Count > 0 && hit.collider.TryGetComponent(out bin))
        {
            target = null;
            holdTime = 0f;
            if (_click || _interact)
            {
                bin.Receive(bag.Count);
                bag.Clear();
                bin = null;
            }
            return;
        }

        HandItem item = null;
        if (hit.collider != null)
        {
            hit.collider.TryGetComponent(out item);
        }
        if (item != null && (item.Kind == HandItem.EKind.Cart || item.InFlight))
        {
            item = null;
        }
        if (item != target || !_use)
        {
            holdTime = 0f;
        }
        target = item;
        if (target == null)
        {
            return;
        }

        if (target.IsCargo)
        {
            if (_click || (_interact && target.Kind == HandItem.EKind.Body && UserManager.Instance && UserManager.Instance.Has("LT-01")))
            {
                PickUp(target);
            }
            return;
        }

        if (target.Kind == HandItem.EKind.Litter)
        {
            if (_click)
            {
                bag.Collect(target, transform);
                target = null;
            }
            return;
        }

        bool broom = target.Kind == HandItem.EKind.Broom;
        if (!broom)
        {
            holdTime += _use ? Time.deltaTime : 0f;
        }
        if (!_interact && (broom || !_use || holdTime < pickupDelay))
        {
            return;
        }

        PickUp(target);
    }

    private void PickUp(HandItem _item)
    {
        bool broom = _item.Kind == HandItem.EKind.Broom;
        if (broom)
        {
            broomItem = _item;
            wheelMenu.HoldBroom(_item.Parts);
        }
        held = _item;
        charging = false;
        dropBlockedUntil = 0f;
        target = null;
        holdTime = 0f;
        crateGrip.localPosition = CarryingBody ? new Vector3(-0.445f, -0.195f, 0.68f) : gripRest;
        crateGrip.gameObject.SetActive(!broom && !CarryingBundle);
        broomGrip.gameObject.SetActive(broom);
        handRoot.gameObject.SetActive(true);
        held.Hold(held.IsCargo ? transform : broomGrip);
        if (!broom && !held.IsCargo)
        {
            // 운반 대상의 충돌체를 끈 뒤 그 뒤쪽 바닥을 다시 조준한다.
            valid = held.Preview(Aim(), 0f);
        }
    }

    private void Release()
    {
        target = null;
        crateGrip.localPosition = gripRest;
        held = null;
        handRoot.gameObject.SetActive(false);
        wheelMenu.EndStroke();
    }

    // 도구도 물건도 들지 않아 실습 도구를 잡을 수 있는 상태
    internal bool HasTool => wheelMenu.Selection != ToolWheel.ETool.Empty;
    internal bool IsFree => isActiveAndEnabled && Controlling && held == null && !wheelMenu.HasWipingTool && !wheelMenu.IsOpen && !Window.Active && !bag.Busy;
    internal int LitterCount => bag.Count;
    internal bool CanOpenScreen => isActiveAndEnabled && !wheelMenu.IsOpen && !Window.Active;
    internal void PlayLetterSound()
    {
        SoundManager.PlayUiEffect(letterTurn);
    }

    internal void PlayPracticeSound(EPracticeWork _work)
    {
        wheelMenu.Sounds.Practice(_work);
    }

    internal float Reach => reach;
    // 귀중품을 집는 동안 팔은 내려놓은 도구가 아니라 맨손 자리를 따라간다
    internal bool IsGrabbing => grab.Busy;
    // 현장에서 조준한 귀중품을 가방에 넣고 손으로 가져올 모델을 돌려준다. 줍지 못하면 null이다
    internal System.Func<Transform> PickFind { get; set; }
    internal string FindHint { get; set; }
    internal Transform FloorGrip => wheelMenu != null ? wheelMenu.FloorGrip : null;
    internal bool ScrubbingFloor => wheelMenu.ScrubbingFloor;
    // 실습에서 낫질처럼 낮은 곳을 작업하는 동안 켠다
    internal bool Kneels { get; set; }
    internal bool WorksLow => wheelMenu.ScrubbingFloor || Kneels;
    // 실습에서 뽑은 잡초를 담는 동안 왼손에 보자기를 든다
    internal bool HoldsBag
    {
        get => Arms.CarriesBag;
        set => Arms.CarryBag(value);
    }
    internal Vector3 BagMouth => bag.Mouth;

    internal void FillBag(int _count)
    {
        bag.Fill(_count);
    }

    internal bool TryAim(out RaycastHit _hit)
    {
        return wheelMenu.TryAim(out _hit);
    }

    // 의뢰를 마치고 현장을 떠날 때 부른다. 쓰던 도구와 보따리를 치우고 맨손으로 돌아간다
    internal void EmptyHands()
    {
        // 옮기던 물건은 현장 밖에 나와 있다. 제자리로 돌려보내야 현장과 함께 치워진다
        if (held != null && held.UsesPlacement)
        {
            held.Restore();
            Release();
        }
        if (held == null || CarryingBundle || CarryingBody || held.Kind == HandItem.EKind.Broom)
        {
            Equip(ToolWheel.ETool.Empty);
        }
        target = null;
        bag.Clear();
    }

    private void DrawHint(string _text, int _row, bool _bottomLeft = false)
    {
        // 1080p 기준 30px. 4K 게임 뷰를 1/4로 축소해도 글자 높이를 확보한다.
        const float referenceHeight = 1080f;
        const float referenceSize = 30f;
        int size = Mathf.Max(16, Mathf.RoundToInt(Screen.height * referenceSize / referenceHeight));
        hintStyle ??= new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(),
            wordWrap = false,
            normal = { textColor = new Color(1f, 0.96f, 0.85f) }
        };
        hintStyle.fontSize = size;
        hintContent.text = _text;
        float width = Mathf.Min(Screen.width * 0.94f, Mathf.Ceil(hintStyle.CalcSize(hintContent).x + size * 1.6f));
        float height = Mathf.Ceil(size * 1.6f);
        float top = Screen.height * 0.5f + size + _row * (height + size * 0.15f);
        float left = (Screen.width - width) * 0.5f;
        if (_bottomLeft)
        {
            left = size * 0.6f;
            top = Screen.height - height - left;
        }
        Rect area = new Rect(Mathf.Round(left), Mathf.Round(top), width, height);
        GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.09f, 0.05f, 0.025f, 0.9f), 0f, size * 0.25f);
        GUI.Label(area, hintContent, hintStyle);
    }

    private void OnGUI()
    {
        if (wheelMenu.IsOpen || Cursor.lockState != CursorLockMode.Locked || Event.current.type != EventType.Repaint)
        {
            return;
        }

        if (Window.Active)
        {
            Window.DrawProgress();
            return;
        }

        if (FindHint != null)
        {
            DrawHint(FindHint, 0);
        }
        else if (wheelMenu.BrushEquipped && mess is FloorDirt stain && stain.CanUseCleaner && UserManager.Instance &&
            UserManager.Instance.Has(EconomyConfig.CleanerId) && QuestManager.Instance && QuestManager.Instance.Phase == EQuestPhase.Working)
        {
            DrawHint($"{GameControls.Label(GameAction.Use)}   솔질     {GameControls.Label(GameAction.Interact)}   세정제 1개 사용", 0);
        }
        else if (pull != null)
        {
            DrawHint($"{GameControls.Label(GameAction.Use)} 길게   " + pull.Prompt, 0);
            DrawHint($"{Mathf.FloorToInt(pull.Progress * 100f)}%", 1);
        }
        else if (bin != null)
        {
            DrawHint($"{GameControls.Label(GameAction.Use)}   쓰레기 {bag.Count}개 넣기", 0);
        }
        else if (CarryingBundle)
        {
            DrawHint(target == null ? "쓰레기 보따리   수레에 싣거나 내려놓으세요" : $"{GameControls.Label(GameAction.Use)}   수레에 싣기", 0);
            string hint = $"{GameControls.Label(GameAction.Wheel)}   내려놓기     길게   던지기";
            if (Time.time < dropBlockedUntil)
            {
                hint = "이곳에는 내려놓거나 던질 수 없습니다";
            }
            else if (charging && chargeTime >= throwDelay)
            {
                hint = $"던지는 힘   {Mathf.RoundToInt(ThrowPower * 100f)}%";
            }
            DrawHint(hint, 1);
        }
        else if (target != null && target.Kind == HandItem.EKind.Bundle)
        {
            DrawHint($"{GameControls.Label(GameAction.Use)}   쓰레기 보따리 들기", 0);
        }
        else if (CarryingBody)
        {
            DrawHint(target == null ? "수레로 운반하세요" : $"{GameControls.Label(GameAction.Use)}   천으로 감싸 수레에 싣기", 0);
            DrawHint(Time.time < dropBlockedUntil ? "내려놓을 자리가 없습니다" : $"{GameControls.Label(GameAction.Wheel)}   내려놓기", 1);
        }
        else if (target != null && target.Kind == HandItem.EKind.Body)
        {
            DrawHint(UserManager.Instance && UserManager.Instance.Has("LT-01") ? $"{GameControls.Label(GameAction.Use)} / {GameControls.Label(GameAction.Interact)}   들것으로 들기" : $"{GameControls.Label(GameAction.Use)}   시체 들기", 0);
        }
        else if (held != null && held.UsesPlacement)
        {
            DrawHint(valid ? $"{GameControls.Label(GameAction.Use)} / {GameControls.Label(GameAction.Interact)}   놓기" : "이곳에는 놓을 수 없습니다", 0);
            DrawHint($"휠   회전     {GameControls.Label(GameAction.Run)} + 휠   미세 회전", 1);
            DrawHint($"{GameControls.Label(GameAction.Wheel)}   원위치", 2);
        }
        else if (target != null && target.UsesPlacement)
        {
            DrawHint($"{GameControls.Label(GameAction.Use)} 길게 / {GameControls.Label(GameAction.Interact)}   옮기기", 0);
        }

        if (held == null && target == null && pull == null && thrown != null && thrown.WasReturned)
        {
            DrawHint("보따리를 집을 수 있는 자리로 옮겼습니다", 0);
        }

        if (held == null && !wheelMenu.HasWipingTool && (bag.Count > 0 || bag.Busy || (target != null && target.Kind == HandItem.EKind.Litter)))
        {
            if (displayedLitterCount != bag.Count)
            {
                displayedLitterCount = bag.Count;
                litterCountText = $"쓰레기 보자기   {bag.Count} / {LitterBag.Capacity}";
            }
            DrawHint(litterCountText, 0, _bottomLeft: true);
        }

        const float size = 4f;
        Rect dot = new Rect((Screen.width - size) * 0.5f, (Screen.height - size) * 0.5f, size, size);
        GUI.DrawTexture(new Rect(dot.x - 1f, dot.y - 1f, size + 2f, size + 2f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Color.black, 0f, 0f);
        GUI.DrawTexture(dot, Texture2D.whiteTexture);
    }
}
