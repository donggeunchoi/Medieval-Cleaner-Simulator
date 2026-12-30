using System;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

// 집 벽의 자격증 게시판. 실습을 모두 마쳐 얻은 자격만 증서로 걸고, 나머지 자리에는 물음표만 둔다.
public sealed class LicenseBoard : MonoBehaviour
{
    [Serializable]
    private sealed class Slot
    {
        [SerializeField] internal string licenseId;
        [SerializeField] internal GameObject certificate;
        [SerializeField] internal Text certificateName;
        [SerializeField] internal Text certificateWork;
        [SerializeField] internal GameObject vacancy;
    }

    [SerializeField] private Slot[] slots;

    private UserManager user;

    private void Start()
    {
        user = UserManager.Instance;
        Refresh();
        // 저장된 진행을 불러오거나 새로 시작할 때도 Changed가 함께 온다.
        user.Changed.Subscribe(_ => Refresh()).AddTo(this);
    }

    private void Refresh()
    {
        foreach (Slot slot in slots)
        {
            LicenseDef license = EconomyCatalog.Licenses[slot.licenseId];
            bool earned = user.HasLicense(license.Id);
            slot.certificate.SetActive(earned);
            slot.vacancy.SetActive(!earned);
            slot.certificateName.text = license.Name;
            slot.certificateWork.text = license.Work;
        }
    }
}
