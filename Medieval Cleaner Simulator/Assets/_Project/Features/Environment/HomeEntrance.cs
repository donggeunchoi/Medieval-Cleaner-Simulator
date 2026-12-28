using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 집의 현관문과 상점 간판으로 마을과 상점 내부를 잇고, 상점에서 고른 실습의 실습장으로 옮기며, 의뢰를 마치고 집으로 돌아왔을 때 장소 표시를 맞춘다.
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
    // 상점 내부는 안에 있을 때만 켠다. 조명과 진열품이 집과 마을에서 그려지지 않는다.
    [SerializeField] private GameObject shop;
    [SerializeField] private Transform shopSign;
    [SerializeField] private Vector2 shopSignSize = new Vector2(0.54f, 0.67f);
    [SerializeField] private Transform shopArrival;
    [SerializeField] private Transform shopDoor;
    [SerializeField] private Transform shopReturn;
    // 상점에서 고른 실습을 하는 곳. 안에 있을 때만 켜고, 나가면 상점으로 돌아온다
    [Serializable]
    private sealed class PracticeGround
    {
        [SerializeField] internal EPlace place;
        [SerializeField] internal string label;
        [SerializeField] internal GameObject root;
        [SerializeField] internal Transform arrival;
        [SerializeField] internal Transform exit;
    }

    [SerializeField] private PracticeGround[] grounds;
    [SerializeField] private float reach = 2.35f;
    [SerializeField] private Image fade;
    [SerializeField] private GameObject prompt;
    [SerializeField] private Text promptText;
    [SerializeField] private GameObject villageMap;
    [SerializeField] private Text placeName;
    [SerializeField] private Text areaName;

    private const string HomeName = "내 집";
    private const string HomeArea = "버들나루";
    private const string ShopName = "도구 상점";
    private const float FadeDuration = 0.4f;
    private string villageName;
    private string villageArea;
    private float elapsed;
    private EPlace place = EPlace.Home;
    private Transform aimed;
    private Transform arrival;
    private EPlace destination;
    private bool crossing;
    private bool moved;

    internal EPlace Place => place;

    // 간판이나 문을 조준하지 않고도 실습 장소로 옮긴다
    internal void Enter(EPlace _place)
    {
        PracticeGround ground = GroundAt(_place);
        CrossTo(_place, ground == null ? shopArrival : ground.arrival);
    }

    private PracticeGround GroundAt(EPlace _place)
    {
        return Array.Find(grounds, _ground => _ground.place == _place);
    }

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
        place = _toField ? EPlace.Village : EPlace.Home;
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
        shop.SetActive(place == EPlace.Shop);
        foreach (PracticeGround ground in grounds)
        {
            ground.root.SetActive(place == ground.place);
        }
        villageMap.SetActive(place == EPlace.Village);
        placeName.text = place switch
        {
            EPlace.Home => HomeName,
            EPlace.Shop => ShopName,
            _ => GroundAt(place)?.label ?? villageName
        };
        areaName.text = place == EPlace.Village ? villageArea : HomeArea;
    }

    private void Update()
    {
        if (crossing)
        {
            Cross(Time.deltaTime);
            return;
        }
        Transform next = CanCross() ? AimedExit() : null;
        if (aimed != next)
        {
            aimed = next;
            prompt.SetActive(aimed != null);
            if (aimed != null)
            {
                promptText.text = PromptFor(aimed);
            }
        }
        if (aimed != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            BeginCrossing(aimed);
        }
    }

    private bool CanCross()
    {
        return Application.isFocused && Cursor.lockState == CursorLockMode.Locked && QuestManager.Instance.Phase == EQuestPhase.Board && movement.enabled && hands.enabled && !wheel.IsOpen;
    }

    // 지금 있는 장소에서 조준한 출구를 찾는다.
    private Transform AimedExit()
    {
        if (place == EPlace.Home)
        {
            return IsAimingAt(insideDoor) ? insideDoor : IsAimingAt(shopSign) ? shopSign : null;
        }
        Transform exit = place == EPlace.Shop ? shopDoor : GroundAt(place)?.exit ?? outsideDoor;
        return IsAimingAt(exit) ? exit : null;
    }

    private string PromptFor(Transform _exit)
    {
        if (_exit == shopSign)
        {
            return "[E]  상점으로 가기";
        }
        if (_exit == shopDoor)
        {
            return "[E]  집으로 돌아가기";
        }
        if (GroundAt(place) != null)
        {
            return "[E]  상점으로 돌아가기";
        }
        return _exit == insideDoor ? "[E]  마을로 나가기" : "[E]  집으로 들어가기";
    }

    private bool IsAimingAt(Transform _door)
    {
        var ray = new Ray(eyes.position, eyes.forward);
        if (Vector3.Dot(ray.direction, _door.forward) <= 0f || !new Plane(_door.forward, _door.position).Raycast(ray, out float distance) || distance > reach)
        {
            return false;
        }
        Vector3 point = _door.InverseTransformPoint(ray.GetPoint(distance));
        Vector2 size = _door == shopSign ? shopSignSize : doorSize;
        return Mathf.Abs(point.x) <= size.x * 0.5f && Mathf.Abs(point.y) <= size.y * 0.5f;
    }

    private void BeginCrossing(Transform _exit)
    {
        if (_exit == shopSign || GroundAt(place) != null)
        {
            CrossTo(EPlace.Shop, shopArrival);
        }
        else if (_exit == insideDoor)
        {
            CrossTo(EPlace.Village, outsideArrival);
        }
        else
        {
            CrossTo(EPlace.Home, _exit == shopDoor ? shopReturn : insideArrival);
        }
    }

    private void CrossTo(EPlace _destination, Transform _arrival)
    {
        destination = _destination;
        arrival = _arrival;
        aimed = null;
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
            place = destination;
            // 도착한 프레임에 바닥 충돌체가 있도록 상점을 먼저 켠다.
            ShowPlace();
            body.enabled = false;
            body.transform.SetPositionAndRotation(arrival.position, arrival.rotation);
            eyes.localRotation = Quaternion.identity;
            body.enabled = true;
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
