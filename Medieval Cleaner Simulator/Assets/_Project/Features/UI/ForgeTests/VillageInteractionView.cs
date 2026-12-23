using System.Collections.Generic;
using System.Linq;
using UniRx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class VillageInteractionView : MonoBehaviour
{
    [SerializeField] private Transform eyes;
    // 상점 실내처럼 게시판이 없는 씬에서는 비워 둔다.
    [SerializeField] private Transform board;
    [SerializeField] private Transform[] products;
    [SerializeField] private string[] itemIds;
    [SerializeField] private GameObject panel;
    [SerializeField] private Text heading;
    [SerializeField] private Text title;
    [SerializeField] private Text detail;
    [SerializeField] private Text action;
    [SerializeField] private float reach = 3f;
    [SerializeField] private FirstPersonPlayer movement;
    [SerializeField] private PlayerHands hands;
    [SerializeField] private QuestDetails popup;
    [SerializeField] private string[] letterIds;
    [SerializeField] private RectTransform[] papers;
    [SerializeField] private GameObject[] highlights;
    [SerializeField] private NpcTalkView npcTalk;
    [SerializeField] private CanvasGroup pollution;
    [SerializeField] private CanvasGroup remaining;
    private int highlighted = -1;
    private const int None = -2;
    private const int Board = -1;
    private int current = None;
    private int page;
    private StoreManager store;
    private UserManager user;
    private QuestManager quest;
    private IReadOnlyList<QuestLetter> letters;

    private void Start()
    {
        store = StoreManager.Instance;
        user = UserManager.Instance;
        quest = QuestManager.Instance;
        store.Changed.Subscribe(_ => Refresh()).AddTo(this);
        quest.Changed.Subscribe(_ => OnQuestChanged()).AddTo(this);
        popup.Bind(AcceptLetter, CloseLetter);
        letters = letterIds.Select(_id => quest.Letters.First(_letter => _letter.Id == _id)).ToArray();
        OnQuestChanged();
    }

    // 게시판으로 돌아올 때마다 아직 해 보지 않은 의뢰서를 먼저 펼친다
    private void OnQuestChanged()
    {
        bool working = quest.Phase == EQuestPhase.Working || quest.Phase == EQuestPhase.Ready;
        pollution.alpha = remaining.alpha = working ? 1f : 0f;
        if (quest.Phase == EQuestPhase.Board)
        {
            var posted = quest.BoardLetters();
            var first = posted.FirstOrDefault(_letter => !quest.IsCompleted(_letter.Id)) ?? posted.FirstOrDefault();
            page = first == null ? 0 : Mathf.Max(0, System.Array.IndexOf(letterIds, first.Id));
        }
        else
        {
            current = None;
            panel.SetActive(false);
            Highlight(-1);
        }
        Refresh();
    }

    private void Update()
    {
        var keys = Keyboard.current;
        if (popup.gameObject.activeSelf)
        {
            if (!Application.isFocused || keys == null)
            {
                return;
            }
            if (keys.escapeKey.wasPressedThisFrame)
            {
                CloseLetter();
            }
            else if (keys.eKey.wasPressedThisFrame)
            {
                AcceptLetter();
            }
            return;
        }
        int next = quest.Phase == EQuestPhase.Board && Cursor.lockState == CursorLockMode.Locked && Application.isFocused ? FocusedTarget() : None;
        if (current != next)
        {
            current = next;
            Highlight(-1);
            panel.SetActive(current != None);
            Refresh();
        }
        if (keys == null || current == None)
        {
            return;
        }
        if (current == Board)
        {
            if (keys.eKey.wasPressedThisFrame || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))
            {
                OpenLetter();
            }
            return;
        }
        if (keys.eKey.wasPressedThisFrame)
        {
            var result = store.Purchase(itemIds[current]);
            action.text = result.Ok ? "구매 완료" : result.Message;
        }
    }

    private int FocusedTarget()
    {
        Vector3 origin = eyes.position;
        Vector3 forward = eyes.forward;
        Vector3 offset = board ? board.position - origin : Vector3.zero;
        if (board && offset.sqrMagnitude <= reach * reach && Vector3.Dot(board.forward, offset) > 0f && Vector3.Dot(forward, offset.normalized) > 0.65f)
        {
            int hit = PaperAt(origin, forward);
            if (hit < 0)
            {
                return None;
            }
            if (page != hit)
            {
                page = hit;
                if (current == Board)
                {
                    Refresh();
                }
            }
            return Board;
        }
        // 상인 뒤 진열품이 동시에 E 입력을 받지 않도록 한다.
        if (npcTalk != null && npcTalk.IsAimingAtNpc)
        {
            return None;
        }
        int best = None;
        float alignment = 0.88f;
        for (int i = 0; i < products.Length; i++)
        {
            offset = products[i].position - origin;
            if (offset.sqrMagnitude > reach * reach || Vector3.Dot(products[i].forward, offset) <= 0f)
            {
                continue;
            }
            float score = Vector3.Dot(forward, offset.normalized);
            if (score > alignment)
            {
                best = i;
                alignment = score;
            }
        }
        return best;
    }

    private void Refresh()
    {
        if (current == None)
        {
            return;
        }
        if (current == Board)
        {
            ShowBoard();
            return;
        }
        var item = EconomyCatalog.Items[itemIds[current]];
        var check = store.CheckPurchase(item.Id);
        heading.text = $"도구 상점   ·   보유 {user.CountOf(item.Id)}";
        title.text = item.Name;
        detail.text = $"{ShopItemCard.PriceLabel(item.Price, item.SilverPrice)}\n{item.Effect}";
        action.text = check.Ok ? "[E] 구매" : check.Message;
    }

    // 게시판 옆이나 종이 사이의 빈 공간에서는 의뢰를 열지 않는다.
    private int PaperAt(Vector3 _origin, Vector3 _forward)
    {
        var ray = new Ray(_origin, _forward);
        if (!new Plane(board.forward, papers[0].position).Raycast(ray, out float distance))
        {
            return -1;
        }
        Vector3 point = ray.GetPoint(distance);
        for (int i = 0; i < papers.Length; i++)
        {
            if (papers[i].rect.Contains(papers[i].InverseTransformPoint(point)))
            {
                return i;
            }
        }
        return -1;
    }

    private void Highlight(int _index)
    {
        if (highlighted == _index)
        {
            return;
        }
        if (highlighted >= 0)
        {
            highlights[highlighted].SetActive(false);
        }
        highlighted = _index;
        if (_index >= 0)
        {
            highlights[_index].SetActive(true);
        }
    }

    private void ShowBoard()
    {
        var letter = letters[page];
        Highlight(page);
        heading.text = $"의뢰 게시판    {page + 1:00} / {letters.Count}";
        title.text = letter.Title;
        detail.text = $"{letter.Place}   ·   {UIManager.RewardLabel(letter)}\n{letter.ObjectiveSummary}";
        action.text = "[E]  상세보기   ·   좌클릭";
    }

    private void OpenLetter()
    {
        var letter = letters[page];
        panel.SetActive(false);
        movement.enabled = false;
        hands.enabled = false;
        popup.Show(letter, string.Join(" · ", quest.CheckAccept(letter.Id).Errors));
    }

    private void CloseLetter()
    {
        popup.gameObject.SetActive(false);
        hands.enabled = true;
        movement.enabled = true;
        panel.SetActive(current == Board);
    }

    private void AcceptLetter()
    {
        var letter = letters[page];
        if (!quest.CheckAccept(letter.Id).Ok)
        {
            return;
        }
        // 이동을 잠그는 WorkCycle의 수락 이벤트보다 먼저 읽기 모드를 종료한다.
        CloseLetter();
        var result = quest.Accept(letter.Id);
        if (!result.Ok)
        {
            action.text = string.Join(" · ", result.Errors);
        }
    }
}
