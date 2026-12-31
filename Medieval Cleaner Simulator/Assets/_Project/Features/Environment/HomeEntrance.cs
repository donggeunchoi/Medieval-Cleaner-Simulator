using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 집에서 간판을 통해 상점에 가고, 상점의 표지판이나 고른 실습으로 길드 훈련장에 옮기며, 의뢰를 마치고 집으로 돌아왔을 때 장소 표시를 맞춘다.
public sealed class HomeEntrance : MonoBehaviour
{
    [SerializeField] private CharacterController body;
    [SerializeField] private FirstPersonPlayer movement;
    [SerializeField] private PlayerHands hands;
    [SerializeField] private Transform eyes;
    [SerializeField] private ToolWheel wheel;
    [SerializeField] private WorkCycle cycle;
    // 문 중앙에 두고 forward가 문을 바라보는 방향을 향하게 한다.
    [SerializeField] private Transform outsideDoor;
    [SerializeField] private Transform insideArrival;
    [SerializeField] private Vector2 doorSize = new Vector2(1.3f, 2.4f);
    // 상점 내부는 안에 있을 때만 켠다. 조명과 진열품이 집과 마을에서 그려지지 않는다.
    [SerializeField] private GameObject shop;
    [SerializeField] private Transform shopSign;
    [SerializeField] private Vector2 shopSignSize = new Vector2(0.54f, 0.67f);
    [SerializeField] private Transform shopArrival;
    [SerializeField] private Transform shopDoor;
    [SerializeField] private Transform shopReturn;
    [Serializable]
    private sealed class Station
    {
        [SerializeField] internal TrainingCourse course;
        [SerializeField] internal Transform arrival;
        [SerializeField] internal GameObject display;
    }

    [SerializeField] private GameObject hall;
    // 상점 벽의 훈련장 표지판. 크기는 상점 간판과 같다
    [SerializeField] private Transform hallSign;
    [SerializeField] private Transform hallArrival;
    [SerializeField] private Transform hallExit;
    [SerializeField] private ShopVisit shopVisit;
    [SerializeField] private LicenseTraining training;
    [SerializeField] private Station[] stations;
    private string displayedCourse;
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
    internal event Action<EPlace> PlaceChanged;

    internal void EnterTraining(string _licenseId)
    {
        Station station = Array.Find(stations, _entry => _entry.course.LicenseId == _licenseId);
        CrossTo(EPlace.GuildHall, station.arrival);
    }

    // 실습 중에는 조작 가능한 교구가 같은 자리의 전시물을 대신한다.
    private void RefreshDisplays()
    {
        if (displayedCourse == training.ActiveId)
        {
            return;
        }
        displayedCourse = training.ActiveId;
        foreach (Station station in stations)
        {
            if (station.display != null)
            {
                station.display.SetActive(station.course.LicenseId != displayedCourse);
            }
        }
    }

    private Station StationAt(Transform _point)
    {
        return Array.Find(stations, _station => _station.arrival == _point);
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
        hall.SetActive(place == EPlace.GuildHall);
        villageMap.SetActive(place == EPlace.Village);
        placeName.text = place switch
        {
            EPlace.Home => HomeName,
            EPlace.Shop => ShopName,
            EPlace.GuildHall => "야외 길드 훈련장",
            _ => villageName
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
        if (place == EPlace.GuildHall)
        {
            RefreshDisplays();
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
        if (aimed != null && GameControls.Down(GameAction.Interact))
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
            return IsAimingAt(shopSign) ? shopSign : null;
        }
        if (place == EPlace.GuildHall)
        {
            foreach (Station station in stations)
            {
                Vector3 offset = station.arrival.InverseTransformPoint(body.transform.position);
                if (station.course.LicenseId != training.ActiveId && Mathf.Abs(offset.x) < 1.7f && Mathf.Abs(offset.z) < 1.15f)
                {
                    return station.arrival;
                }
            }
            return IsAimingAt(hallExit) ? hallExit : null;
        }
        if (place == EPlace.Shop)
        {
            return IsAimingAt(shopDoor) ? shopDoor : IsAimingAt(hallSign) ? hallSign : null;
        }
        return IsAimingAt(outsideDoor) ? outsideDoor : null;
    }

    private string PromptFor(Transform _exit)
    {
        if (_exit == shopSign)
        {
            return $"[{GameControls.Label(GameAction.Interact)}]  상점으로 가기";
        }
        if (_exit == hallSign)
        {
            return "[E]  길드 훈련장으로 가기";
        }
        if (_exit == shopDoor)
        {
            return $"[{GameControls.Label(GameAction.Interact)}]  집으로 돌아가기";
        }
        if (place == EPlace.GuildHall)
        {
            Station station = StationAt(_exit);
            if (station != null)
            {
                return $"[{GameControls.Label(GameAction.Interact)}]  " + EconomyCatalog.Licenses[station.course.LicenseId].Name + " 실습 선택";
            }
            return $"[{GameControls.Label(GameAction.Interact)}]  상점으로 돌아가기";
        }
        return $"[{GameControls.Label(GameAction.Interact)}]  집으로 들어가기";
    }

    private bool IsAimingAt(Transform _door)
    {
        var ray = new Ray(eyes.position, eyes.forward);
        if (Vector3.Dot(ray.direction, _door.forward) <= 0f || !new Plane(_door.forward, _door.position).Raycast(ray, out float distance) || distance > reach)
        {
            return false;
        }
        Vector3 point = _door.InverseTransformPoint(ray.GetPoint(distance));
        Vector2 size = _door == shopSign || _door == hallSign ? shopSignSize : doorSize;
        return Mathf.Abs(point.x) <= size.x * 0.5f && Mathf.Abs(point.y) <= size.y * 0.5f;
    }

    private void BeginCrossing(Transform _exit)
    {
        if (place == EPlace.GuildHall && _exit != hallExit)
        {
            Station station = StationAt(_exit);
            if (station != null)
            {
                aimed = null;
                prompt.SetActive(false);
                shopVisit.OpenLicense(station.course.LicenseId);
            }
            return;
        }
        if (_exit == shopSign || _exit == hallExit)
        {
            CrossTo(EPlace.Shop, shopArrival);
        }
        else if (_exit == hallSign)
        {
            CrossTo(EPlace.GuildHall, hallArrival);
        }
        else if (_exit == shopDoor || _exit == outsideDoor)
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
            PlaceChanged?.Invoke(place);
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
