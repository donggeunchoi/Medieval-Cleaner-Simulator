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
        accept.interactable = acceptable || _opensLicense;
        acceptLabel.text = _opensLicense ? $"필요 자격   [{GameControls.Label(GameAction.Interact)}]" : GameControls.Hint(acceptText);
        declineLabel.text = acceptable ? "거절   [Esc]" : "닫기   [Esc]";
        gameObject.SetActive(true);
    }
}