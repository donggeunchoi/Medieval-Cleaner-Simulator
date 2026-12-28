using System;
using System.Collections.Generic;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 라이선스의 요구 레벨에 처음 도달하면 작업을 멈추지 않는 알림을 한 번 띄운다.
public sealed class LicenseNotice : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private Text message;
    [SerializeField, Min(0f)] private float seconds = 5f;

    private readonly SerialDisposable hideTimer = new SerialDisposable();
    private readonly HashSet<string> announced = new HashSet<string>();
    private UserManager user;

    private void Start()
    {
        user = UserManager.Instance;
        MarkReached();
        user.GameReset.Subscribe(_ => MarkReached()).AddTo(this);
        user.Changed.Subscribe(_ => Announce()).AddTo(this);
    }

    private void OnDestroy()
    {
        hideTimer.Dispose();
    }

    // 시작할 때 이미 살 수 있는 라이선스는 새로 도달한 것이 아니므로 알리지 않는다
    private void MarkReached()
    {
        announced.Clear();
        foreach (LicenseDef license in EconomyCatalog.LicenseList)
        {
            if (user.Level >= license.Level)
            {
                announced.Add(license.Id);
            }
        }
    }

    private void Announce()
    {
        List<string> names = new List<string>();
        foreach (LicenseDef license in EconomyCatalog.LicenseList)
        {
            if (license.Ready && user.Level >= license.Level && announced.Add(license.Id) && !user.OwnsLicense(license.Id))
            {
                names.Add(license.Name);
            }
        }
        if (names.Count == 0)
        {
            return;
        }
        message.text = $"레벨 {user.Level} · {string.Join(", ", names)} 라이선스를 살 수 있습니다";
        panel.SetActive(true);
        hideTimer.Disposable = Observable.Timer(TimeSpan.FromSeconds(seconds)).Subscribe(_ => panel.SetActive(false));
    }
}
