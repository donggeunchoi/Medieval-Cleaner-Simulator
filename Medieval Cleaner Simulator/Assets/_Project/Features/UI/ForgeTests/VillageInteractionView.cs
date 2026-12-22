using System.Collections.Generic;
using System.Linq;
using UniRx;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class VillageInteractionView : MonoBehaviour
{
    [SerializeField] private Transform eyes;
    [SerializeField] private Transform board;
    [SerializeField] private Transform[] products;
    [SerializeField] private string[] itemIds;
    [SerializeField] private GameObject panel;
    [SerializeField] private Text heading;
    [SerializeField] private Text title;
    [SerializeField] private Text detail;
    [SerializeField] private Text action;
    [SerializeField] private float reach = 3f;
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
        OnQuestChanged();
    }

    // 게시판으로 돌아올 때마다 아직 해 보지 않은 의뢰서를 먼저 펼친다
    private void OnQuestChanged()
    {
        if (quest.Phase == EQuestPhase.Board)
        {
            letters = quest.BoardLetters();
            page = Mathf.Max(0, letters.ToList().FindIndex(_letter => !quest.IsCompleted(_letter.Id)));
        }
        Refresh();
    }

    private void Update()
    {
        int next = Cursor.lockState == CursorLockMode.Locked && Application.isFocused ? FocusedTarget() : None;
        if (current != next)
        {
            current = next;
            panel.SetActive(current != None);
            Refresh();
        }
        var keys = Keyboard.current;
        if (keys == null || current == None)
        {
            return;
        }
        if (current == Board)
        {
            if (letters.Count == 0)
            {
                return;
            }
            int step = keys.rightArrowKey.wasPressedThisFrame ? 1 : keys.leftArrowKey.wasPressedThisFrame ? -1 : 0;
            if (step != 0)
            {
                page = (page + step + letters.Count) % letters.Count;
                Refresh();
            }
            if (keys.eKey.wasPressedThisFrame)
            {
                quest.Accept(letters[page].Id);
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
        Vector3 offset = board.position - origin;
        if (offset.sqrMagnitude <= reach * reach && Vector3.Dot(forward, offset.normalized) > 0.65f)
        {
            return Board;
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

    private void ShowBoard()
    {
        if (letters.Count == 0)
        {
            heading.text = "의뢰 게시판";
            title.text = "붙어 있는 의뢰가 없습니다";
            detail.text = "";
            action.text = "";
            return;
        }
        heading.text = $"의뢰 게시판   {page + 1} / {letters.Count}" + (letters.Count > 1 ? "     [←] [→]" : "");
        ShowLetter(letters[page]);
    }

    private void ShowLetter(QuestLetter _letter)
    {
        title.text = _letter.Title;
        detail.text = $"{_letter.Place}   ·   은화 {_letter.RewardSilver}닢\n{_letter.ObjectiveSummary}";
        ActionResult check = quest.CheckAccept(_letter.Id);
        action.text = check.Ok ? "[E] 의뢰 수락" : string.Join(" · ", check.Errors);
    }
}