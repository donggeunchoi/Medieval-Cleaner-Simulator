using System.Linq;
using UnityEngine;

// Economy_Test 씬 전용. Play하면 기획서의 도달 검산 7건을 두 매니저로 진행하고 단계별 잔액을 Console에 남긴다.
// 기대값은 7일, 955금화, 평판 65, 미납 0이다(features/systems.md 도달 검산).
public sealed class EconomyTest : MonoBehaviour
{
    private static readonly string[][] Steps =
    {
        new[] { "ST-01" },
        new[] { "WS-01", "DEPOT" },
        new[] { "WS-01", "GR-01", "SH-01" },
        new[] { "HM-01" },
        new[] { "LS-01", "LT-01" },
        new[] { "BF-01", "SB-01" },
        new[] { "PL-01" },
    };

    private void Start()
    {
        StoreManager store = StoreManager.Instance;
        UserManager user = UserManager.Instance;
        foreach (string[] step in Steps)
        {
            Complete(store, user, step[0]);
            foreach (string itemId in step.Skip(1))
            {
                PurchaseResult purchase = store.Purchase(itemId);
                if (!purchase.Ok)
                {
                    Debug.LogError("[Economy_Test] " + itemId + " 구매 실패: " + purchase.Message);
                }
            }
            Debug.Log("[Economy_Test] " + string.Join(", ", step) + " → " + store.Day + "일, " + user.Gold + "금화, 평판 " + user.Reputation + ", 미납 " + store.Arrears);
        }
        bool matched = store.Day == 7 && user.Gold == 955 && user.Reputation == 65 && store.Arrears == 0;
        if (matched)
        {
            Debug.Log("[Economy_Test] 통과");
        }
        else
        {
            Debug.LogError("[Economy_Test] 기대값과 다릅니다");
        }
    }

    // 구매를 시험할 은화를 준다. 의뢰 보상과 같은 경로를 쓴다.
    public static void GrantSilver(UserManager _user, int _amount)
    {
        _user.ApplyQuestReward(new QuestLetter { Id = "test", RewardSilver = _amount });
        _user.NotifyChanged();
    }

    public static void Complete(StoreManager _store, UserManager _user, string _contractId)
    {
        ContractDef contract = EconomyCatalog.ContractById[_contractId];
        string[] equipment = contract.Tools.Select(_group => _group.FirstOrDefault(_user.Has)).Where(_id => _id != null).Distinct().ToArray();
        ActionResult accepted = _store.Accept(_contractId, equipment);
        if (!accepted.Ok)
        {
            Debug.LogError("[Economy_Test] " + _contractId + " 수락 실패: " + string.Join(", ", accepted.Errors));
            return;
        }
        foreach (TargetDef target in contract.Targets.Where(_target => _target.Required))
        {
            _store.ReportProgress(accepted.RunId, target.Id, target.Amount);
        }
        _store.Settle(accepted.RunId, out SettleResult _);
        _store.CloseResult();
    }
}
