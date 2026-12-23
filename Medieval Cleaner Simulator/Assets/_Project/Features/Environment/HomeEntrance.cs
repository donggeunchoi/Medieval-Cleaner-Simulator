using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 집 안과 마을의 현관문을 잇고, 의뢰를 마치고 집으로 돌아왔을 때 장소 표시를 맞춘다.
public sealed class HomeEntrance : MonoBehaviour
{
    [SerializeField] private CharacterController body;
    [SerializeField] private FirstPersonPlayer movement;
    [SerializeField] private PlayerHands hands;
    [SerializeField] private Transform eyes;
    [SerializeField] private ToolWheel wheel;
    [SerializeField] private WorkCycle cycle;
    // 문 중앙에 두고 forward가 문을 바라보는 방향을 향하게 한다.
    [SerializeField] private Transform insideDoor;
    [SerializeField] private Transform outsideDoor;
    [SerializeField] private Transform insideArrival;
    [SerializeField] private Transform outsideArrival;
    [SerializeField] private Vector2 doorSize = new Vector2(1.3f, 2.4f);
    [SerializeField] private float reach = 2.35f;
    [SerializeField] private Image fade;
    [SerializeField] private GameObject prompt;
    [SerializeField] private Text promptText;
    [SerializeField] private GameObject villageMap;
    [SerializeField] private Text placeName;
    [SerializeField] private Text areaName;

    private const string HomeName = "내 집";
    private const string HomeArea = "버들나루";
    private const float FadeDuration = 0.4f;
    private string villageName;
    private string villageArea;
    private float elapsed;
    private bool indoors = true;
    private bool crossing;
    private bool moved;

    private void Start()
    {
        villageName = placeName.text;
        villageArea = areaName.text;
        cycle.PlayerMoved += OnPlayerMoved;
        ShowPlace();
    }

    private void OnDestroy()
    {
        cycle.PlayerMoved -= OnPlayerMoved;
    }

    private void OnPlayerMoved(bool _toField)
    {
        indoors = !_toField;
        if (_toField)
        {
            // 현장 이름은 WorkCycle이 이미 적었다.
            villageMap.SetActive(true);
            return;
        }
        ShowPlace();
    }

    private void ShowPlace()
    {
        villageMap.SetActive(!indoors);
        placeName.text = indoors ? HomeName : villageName;
        areaName.text = indoors ? HomeArea : villageArea;
    }

    private void Update()
    {
        if (crossing)
        {
            Cross(Time.deltaTime);
            return;
        }
        bool available = CanCross();
        if (prompt.activeSelf != available)
        {
            prompt.SetActive(available);
            promptText.text = indoors ? "[E]  마을로 나가기" : "[E]  집으로 들어가기";
        }
        if (available && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            BeginCrossing();
        }
    }

    private bool CanCross()
    {
        if (!Application.isFocused || Cursor.lockState != CursorLockMode.Locked || QuestManager.Instance.Phase != EQuestPhase.Board || !movement.enabled || !hands.enabled || wheel.IsOpen)
        {
            return false;
        }
        return IsAimingAt(indoors ? insideDoor : outsideDoor);
    }

    private bool IsAimingAt(Transform _door)
    {
        var ray = new Ray(eyes.position, eyes.forward);
        if (Vector3.Dot(ray.direction, _door.forward) <= 0f || !new Plane(_door.forward, _door.position).Raycast(ray, out float distance) || distance > reach)
        {
            return false;
        }
        Vector3 point = _door.InverseTransformPoint(ray.GetPoint(distance));
        return Mathf.Abs(point.x) <= doorSize.x * 0.5f && Mathf.Abs(point.y) <= doorSize.y * 0.5f;
    }

    private void BeginCrossing()
    {
        prompt.SetActive(false);
        movement.enabled = false;
        hands.enabled = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        crossing = true;
        moved = false;
        elapsed = 0f;
    }

    // 화면이 완전히 어두운 순간에만 플레이어를 옮긴다.
    private void Cross(float _delta)
    {
        elapsed += _delta;
        if (!moved && elapsed >= FadeDuration)
        {
            elapsed = FadeDuration;
            moved = true;
            indoors = !indoors;
            Transform arrival = indoors ? insideArrival : outsideArrival;
            body.enabled = false;
            body.transform.SetPositionAndRotation(arrival.position, arrival.rotation);
            eyes.localRotation = Quaternion.identity;
            body.enabled = true;
            ShowPlace();
        }
        fade.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(elapsed / FadeDuration - 1f)));
        if (elapsed < FadeDuration * 2f)
        {
            return;
        }
        crossing = false;
        movement.enabled = true;
        hands.enabled = true;
    }
}
