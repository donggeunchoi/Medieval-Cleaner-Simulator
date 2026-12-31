using UniRx;
using UnityEngine;

// 상인이나 잠긴 상품에서 상점 화면을 열고, 닫으면 조작을 되돌린다. 실습을 고르면 실습 장소로 옮겨 시작한다.
public sealed class ShopVisit : MonoBehaviour
{
    [SerializeField] private ShopScreen screen;
    [SerializeField] private FirstPersonPlayer movement;
    [SerializeField] private PlayerHands hands;
    [SerializeField] private HomeEntrance entrance;
    [SerializeField] private LicenseTraining training;

    private string pending;

    private void Start()
    {
        screen.Closed.Subscribe(_ => Observable.NextFrame().Subscribe(_ => Resume()).AddTo(this)).AddTo(this);
        screen.TrainingRequested.Subscribe(_license => pending = _license).AddTo(this);
    }

    public void Open()
    {
        LockControls();
        screen.Open();
    }

    public void OpenLicense(string _licenseId)
    {
        LockControls();
        screen.OpenLicense(_licenseId);
    }

    // 이동을 끄면 커서가 풀려 화면을 누를 수 있다
    private void LockControls()
    {
        movement.enabled = false;
        hands.enabled = false;
    }

    // 화면을 닫은 Esc가 커서를 다시 풀지 않도록 다음 프레임에 되돌린다
    private void Resume()
    {
        hands.enabled = true;
        movement.enabled = true;
        if (pending != null)
        {
            StartTraining(pending);
        }
    }

    internal void StartTraining(string _licenseId)
    {
        pending = _licenseId;
        entrance.EnterTraining(_licenseId);
    }

    private void Update()
    {
        if (pending == null || screen.IsOpen || !movement.enabled || entrance.Place != training.PlaceOf(pending))
        {
            return;
        }
        string license = pending;
        pending = null;
        training.Begin(license);
    }
}
