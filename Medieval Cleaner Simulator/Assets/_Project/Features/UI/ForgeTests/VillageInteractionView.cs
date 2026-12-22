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

    private void Start()
    {
        store = StoreManager.Instance;
        user = UserManager.Instance;
        store.Changed.Subscribe(_ => Refresh()).AddTo(this);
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
            int step = keys.rightArrowKey.wasPressedThisFrame ? 1 : keys.leftArrowKey.wasPressedThisFrame ? -1 : 0;
            if (step != 0)
            {
                int length = EconomyCatalog.Contracts.Length;
                page = (page + step + length) % length;
                Refresh();
            }
            if (keys.eKey.wasPressedThisFrame && store.Run == null)
            {
                var contract = EconomyCatalog.Contracts[page];
                var equipment = contract.Tools.Select(_group => _group.FirstOrDefault(user.Has)).Where(_id => _id != null).Distinct().ToArray();
                var result = store.Accept(contract.Id, equipment);
                if (!result.Ok)
                {
                    action.text = string.Join(" · ", result.Errors);
                }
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
            var contract = EconomyCatalog.Contracts[page];
            heading.text = $"의뢰 게시판   {page + 1} / {EconomyCatalog.Contracts.Length}     [←] [→]";
            title.text = contract.Title;
            string goals = string.Join(" · ", contract.Targets.Where(_t => _t.Required).Select(_t => $"{_t.Label} {_t.Amount}"));
            detail.text = $"{contract.Client}   ·   {contract.Gold} 금화   ·   평판 +{contract.Rep}\n{goals}";
            action.text = store.Run != null ? $"진행 중 · {store.Run.Contract.Title}" : store.IsUnlocked(contract.Id) ? "[E] 의뢰 수락" : "해금 조건 미충족";
            return;
        }
        var item = EconomyCatalog.Items[itemIds[current]];
        var check = store.CheckPurchase(item.Id);
        heading.text = $"도구 상점   ·   보유 {user.CountOf(item.Id)}";
        title.text = item.Name;
        detail.text = $"{ShopItemCard.PriceLabel(item.Price, item.SilverPrice)}\n{item.Effect}";
        action.text = check.Ok ? "[E] 구매" : check.Message;
    }
}