using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// LicenseBoard_Test 씬 전용. 숫자 1~5로 라이선스마다 구매와 실습을 한 단계씩 진행하고, 0으로 처음부터 다시 한다.
public sealed class LicenseBoardTest : MonoBehaviour
{
    private static readonly Key[] LicenseKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }
        if (keyboard[Key.Digit0].wasPressedThisFrame)
        {
            StoreManager.Instance.StartNewGame();
            return;
        }
        for (int i = 0; i < LicenseKeys.Length; i++)
        {
            if (keyboard[LicenseKeys[i]].wasPressedThisFrame)
            {
                Advance(UserManager.Instance, EconomyCatalog.LicenseList[i]);
            }
        }
    }

    // 상점과 훈련장이 쓰는 것과 같은 메서드로 구매와 실습을 기록한다.
    public static void Advance(UserManager _user, LicenseDef _license)
    {
        if (!_user.OwnsLicense(_license.Id))
        {
            _user.ApplyLicense(_license.Id);
            _user.NotifyChanged();
            return;
        }
        int next = Enumerable.Range(0, _license.Steps.Count).FirstOrDefault(_step => !_user.IsStepTrained(_license.Id, _step));
        _user.CompleteTrainingStep(_license.Id, next);
    }
}
