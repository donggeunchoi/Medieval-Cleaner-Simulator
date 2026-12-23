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
    [SerializeField] private Button decline;
    [SerializeField] private Text declineLabel;

    internal void Bind(UnityEngine.Events.UnityAction _accept, UnityEngine.Events.UnityAction _decline)
    {
        accept.onClick.AddListener(_accept);
        decline.onClick.AddListener(_decline);
    }

    internal void Show(QuestLetter _letter, string _reason)
    {
        heading.text = $"버들나루    /    의뢰서  {_letter.Id}     {new string('★', _letter.Level)}";
        title.text = _letter.Title;
        client.text = _letter.Place + "    ·    " + _letter.Client;
        story.text = _letter.Story;
        tasks.text = string.Join("\n", _letter.Objectives.Select(_item => "◆  " + _item.Description + "   /   " + string.Join(" · ", _item.Tools)));
        reward.text = "보상    " + UIManager.RewardLabel(_letter);
        status.text = string.IsNullOrEmpty(_reason) ? _letter.Warning : _reason;
        accept.interactable = string.IsNullOrEmpty(_reason);
        declineLabel.text = accept.interactable ? "거절   [Esc]" : "닫기   [Esc]";
        gameObject.SetActive(true);
    }
}