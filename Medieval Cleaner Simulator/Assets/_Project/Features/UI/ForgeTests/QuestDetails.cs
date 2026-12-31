using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class QuestDetails : MonoBehaviour
{
    [SerializeField] private Text heading;
    [SerializeField] private Text title;
    [SerializeField] private Text client;
    [SerializeField] private Text story;
    [SerializeField] private Text tasks;
    [SerializeField] private Text reward;
    [SerializeField] private Text status;
    [SerializeField] private Button accept;
    [SerializeField] private Text acceptLabel;
    [SerializeField] private Button decline;
    [SerializeField] private Text declineLabel;

    [SerializeField] private Text growthLabel;

    private string acceptText;

    internal void Bind(UnityEngine.Events.UnityAction _accept, UnityEngine.Events.UnityAction _decline)
    {
        acceptText = acceptLabel.text;
        accept.onClick.AddListener(_accept);
        decline.onClick.AddListener(_decline);
    }

    // 자격만 부족하면 수락 단추가 필요한 라이선스를 여는 단추로 바뀐다
    internal void Show(QuestLetter _letter, string _reason, bool _opensLicense = false)
    {
        heading.text = $"버들나루    /    의뢰서  {_letter.Id}     {new string('★', _letter.Level)}";
        title.text = _letter.Title;
        client.text = _letter.Place + "    ·    " + _letter.Client;
        story.text = _letter.Story;
        tasks.text = string.Join("\n", _letter.Objectives.Select(_item => "◆  " + _item.Description + "   /   " + string.Join(" · ", _item.Tools)));
        reward.text = "보상    " + UIManager.RewardLabel(_letter);
        // 46번 조경은 원안에만 있고 현장에 심기 동작이 없다.
        bool planned = _letter.Id == "46" && _letter.Warning?.StartsWith("선택 조경", System.StringComparison.Ordinal) == true;
        status.text = string.IsNullOrEmpty(_reason) ? (planned ? string.Empty : _letter.Warning) : _reason;
        bool acceptable = string.IsNullOrEmpty(_reason);
        growthLabel.text = GrowthGoalView.Describe(QuestManager.Instance, _letter.Id, true);
        accept.interactable = acceptable || _opensLicense;
        acceptLabel.text = _opensLicense ? $"필요 자격   [{GameControls.Label(GameAction.Interact)}]" : GameControls.Hint(acceptText);
        declineLabel.text = acceptable ? "거절   [Esc]" : "닫기   [Esc]";
        gameObject.SetActive(true);
    }
}

// 정산 카드와 의뢰서 하단은 같은 목표를 서로 다른 길이로 표시한다.
public static class GrowthGoalView
{
    public static string Describe(QuestManager _quest, string _letterId, bool _compact)
    {
        if (_quest is null)
        {
            return string.Empty;
        }
        var goal = _quest.GetGrowthGoal();
        string separator = _compact ? " · " : "\n";
        string purchase;
        switch (goal.Stage)
        {
            case QuestManager.EGrowthStage.Equipment:
            {
                purchase = PurchaseHint(goal.Check);
                string broom = $"{goal.Equipment.Name} {goal.Equipment.SilverPrice}닢";
                return _compact ? $"장비 추천 · {broom} · 넓게 쓸기 · {purchase}" :
                    $"선택 목표  1/3\n\n상점 · {broom}\n넓은 바닥 쓸기\n{purchase}\n\n다음 · 조경 자격";
            }
            case QuestManager.EGrowthStage.License:
            {
                int levels = System.Math.Max(0, goal.License.Level - goal.User.Level);
                int silver = System.Math.Max(0, goal.License.SilverPrice - goal.User.Silver);
                purchase = goal.Check.Reason == EPurchaseFailReason.Level && silver > 0 ?
                    $"레벨 {levels}단계 · 은화 {silver}닢 부족" : PurchaseHint(goal.Check);
                string license = $"{goal.License.Name} 라이선스 · {goal.License.SilverPrice}닢";
                return _compact ? $"상점 · {license} · {purchase}" :
                    $"선택 목표  2/3\n\n상점 · {license}\n필요 레벨 {goal.License.Level}\n{purchase}\n\n구매 후 실습";
            }
            case QuestManager.EGrowthStage.Training:
            {
                string progress = $"{goal.License.Name} 실습 {goal.User.TrainedSteps(goal.License.Id)}/{goal.License.Steps.Count}";
                return $"상점 → 자격 관리{separator}{progress}{separator}다음 · 고난도 의뢰";
            }
            case QuestManager.EGrowthStage.Board:
            {
                return "조경 자격 취득 완료\n\n다음 · 게시판에서\n고난도 의뢰 확인";
            }
            case QuestManager.EGrowthStage.Tower:
            {
                string tower = $"{goal.Tower.Level}성 {goal.Tower.Id}번 {goal.Tower.Place}";
                return _letterId == goal.Tower.Id ?
                    "선택 조경 · 입구 뒤 돌계단 위 금색 끈 담쟁이 3곳 · 자격 불필요" :
                    $"다른 의뢰 추천 · {tower} · 자격 불필요";
            }
            case QuestManager.EGrowthStage.Complete:
            {
                return _letterId == goal.Tower.Id ? $"성장 목표 달성{separator}조경 자격 취득{separator}{goal.Tower.Place} 청소 완료" : string.Empty;
            }
            default:
            {
                return string.Empty;
            }
        }
    }

    private static string PurchaseHint(PurchaseResult _check)
    {
        if (_check.Ok)
        {
            return "구매 가능";
        }
        return _check.Reason == EPurchaseFailReason.Silver ? $"은화 {_check.Shortfall}닢 부족" : _check.Message;
    }
}
