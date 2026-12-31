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
    // 대걸레는 기본 지급 도구라 판매 목록과 분리한다.
    [SerializeField] private Transform mopDisplay;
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
    // 상점 화면이 없는 씬에서는 비워 둔다
    [SerializeField] private ShopVisit shop;
    [SerializeField] private CanvasGroup pollution;
    [SerializeField] private CanvasGroup remaining;
    // 집 안처럼 같은 의뢰서를 붙인 다른 게시판. 순서는 letterIds와 같다.
    [System.Serializable]
    private class BoardSpot
    {
        [SerializeField] internal Transform surface;
        [SerializeField] internal RectTransform[] papers;
        [SerializeField] internal GameObject[] highlights;
    }

    [SerializeField] private BoardSpot[] otherBoards;
    private BoardSpot spot;
    private int highlighted = -1;
    private const float IndoorAlignment = 0.96f;
    private const float DefaultAlignment = 0.88f;
    private const int Mop = -3;
    private const int None = -2;
    private const int Board = -1;
    // 게시판 한 장에 붙는 의뢰서 수. letterIds의 순서대로 장을 나눈다
    private const int PapersPerSheet = 12;
    private int current = None;
    private int page;
    private int sheet;
    private readonly HashSet<string> postedIds = new HashSet<string>();
    private bool[] occupiedSheets;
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
        letters = letterIds.Select(quest.LetterById).ToArray();
        occupiedSheets = new bool[(letterIds.Length + PapersPerSheet - 1) / PapersPerSheet];
        OnQuestChanged();
    }

    // 게시판으로 돌아올 때마다 아직 해 보지 않은 의뢰서를 먼저 펼친다
    private void OnQuestChanged()
    {
        bool working = quest.Phase == EQuestPhase.Working || quest.Phase == EQuestPhase.Ready;
        pollution.alpha = remaining.alpha = working ? 1f : 0f;
        var posted = quest.BoardLetters();
        postedIds.Clear();
        foreach (QuestLetter letter in posted)
        {
            postedIds.Add(letter.Id);
        }
        System.Array.Clear(occupiedSheets, 0, occupiedSheets.Length);
        for (int i = 0; i < letterIds.Length; i++)
        {
            if (postedIds.Contains(letterIds[i]))
            {
                occupiedSheets[i / PapersPerSheet] = true;
            }
        }
        if (quest.Phase == EQuestPhase.Board)
        {
            var first = posted.FirstOrDefault(_letter => !quest.IsCompleted(_letter.Id)) ?? posted.FirstOrDefault();
            page = first == null ? 0 : Mathf.Max(0, System.Array.IndexOf(letterIds, first.Id));
            sheet = page / PapersPerSheet;
        }
        else
        {
            current = None;
            panel.SetActive(false);
            Highlight(-1);
        }
        ShowPostedPapers();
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
            else if (GameControls.AllowsMenuShortcut(GameAction.Interact) && GameControls.Down(GameAction.Interact))
            {
                AcceptLetter();
            }
            return;
        }
        bool ready = quest.Phase == EQuestPhase.Board && Cursor.lockState == CursorLockMode.Locked && Application.isFocused;
        if (ready && keys != null && GameControls.Down(GameAction.Page) && IsFacingBoard())
        {
            if (GameControls.Held(GameAction.Run))
            {
                MoveSheet(-1);
            }
            else
            {
                TurnSheet();
            }
        }
        int next = ready ? FocusedTarget() : None;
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
            if (GameControls.Down(GameAction.Interact) || GameControls.Down(GameAction.Use))
            {
                OpenLetter();
            }
            return;
        }
        if (current >= 0 && GameControls.Down(GameAction.Interact))
        {
            if (NeedsLicense(itemIds[current]))
            {
                shop.OpenLicense(EconomyCatalog.Items[itemIds[current]].License);
                return;
            }
            var result = store.Purchase(itemIds[current]);
            action.text = result.Ok ? "구매 완료" : result.Message;
        }
    }

    private int FocusedTarget()
    {
        Vector3 origin = eyes.position;
        Vector3 forward = eyes.forward;
        if (IsFacingBoard())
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
        // 나란히 진열된 작은 솔과 대걸레는 정면에 가깝게 조준할 때 선택한다.
        bool insideShop = mopDisplay && mopDisplay.gameObject.activeInHierarchy;
        float alignment = DefaultAlignment;
        if (insideShop)
        {
            float score = AimScore(mopDisplay, origin, forward);
            if (score > IndoorAlignment)
            {
                best = Mop;
                alignment = score;
            }
        }
        for (int i = 0; i < products.Length; i++)
        {
            float score = AimScore(products[i], origin, forward);
            if (insideShop && itemIds[i] == "SB-01" && score <= IndoorAlignment)
            {
                continue;
            }
            if (score > alignment)
            {
                best = i;
                alignment = score;
            }
        }
        return best;
    }

    private bool IsFacingBoard()
    {
        Vector3 origin = eyes.position;
        SelectBoard(origin);
        Transform surface = Surface;
        if (!surface)
        {
            return false;
        }
        Vector3 offset = surface.position - origin;
        return offset.sqrMagnitude <= reach * reach && Vector3.Dot(surface.forward, offset) > 0f && Vector3.Dot(eyes.forward, offset.normalized) > 0.65f;
    }

    // 붙일 의뢰서가 있는 다음 장. 마지막 장 다음은 첫 장이고, 넘길 장이 없으면 지금 장이다
    private int NextSheet(int _direction = 1)
    {
        int count = occupiedSheets.Length;
        for (int step = 1; step < count; step++)
        {
            int next = (sheet + step * _direction + count) % count;
            if (occupiedSheets[next])
            {
                return next;
            }
        }
        return sheet;
    }

    private void TurnSheet()
    {
        MoveSheet(1);
    }

    private void MoveSheet(int _direction)
    {
        int next = NextSheet(_direction);
        if (next == sheet)
        {
            return;
        }
        sheet = next;
        current = None;
        panel.SetActive(false);
        Highlight(-1);
        ShowPostedPapers();
    }

    private float AimScore(Transform _target, Vector3 _origin, Vector3 _forward)
    {
        if (!_target || !_target.gameObject.activeInHierarchy)
        {
            return 0f;
        }
        Vector3 offset = _target.position - _origin;
        if (offset.sqrMagnitude > reach * reach || Vector3.Dot(_target.forward, offset) <= 0f)
        {
            return 0f;
        }
        return Vector3.Dot(_forward, offset.normalized);
    }

    private bool NeedsLicense(string _itemId)
    {
        return shop != null && store.CheckPurchase(_itemId).Reason == EPurchaseFailReason.License;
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
        if (current == Mop)
        {
            heading.text = "도구 상점   ·   기본 지급";
            title.text = "대걸레";
            detail.text = "바닥의 진흙 발자국을 닦습니다.";
            action.text = $"{GameControls.Label(GameAction.Wheel)} 유지   |   도구 선택";
            return;
        }
        var item = EconomyCatalog.Items[itemIds[current]];
        var check = store.CheckPurchase(item.Id);
        heading.text = $"도구 상점   ·   보유 {user.OwnedQuantity(item.Id)}";
        title.text = item.Name;
        detail.text = $"{ShopItemCard.PriceLabel(item.Price, item.SilverPrice)}\n{item.Effect}";
        action.text = check.Ok ? $"[{GameControls.Label(GameAction.Interact)}] 구매" : NeedsLicense(item.Id) ? $"{check.Message}   ·   [{GameControls.Label(GameAction.Interact)}] 자격 보기" : check.Message;
    }

    // 지금 맡을 수 있는 의뢰서만 붙인다. 처음에는 마구간 한 장, 이후에는 현장이 연결된 의뢰서 가운데 펼친 장이다.
    private void ShowPostedPapers()
    {
        for (int i = 0; i < letterIds.Length; i++)
        {
            bool visible = i / PapersPerSheet == sheet && postedIds.Contains(letterIds[i]);
            papers[i].gameObject.SetActive(visible);
            foreach (BoardSpot other in otherBoards)
            {
                other.papers[i].gameObject.SetActive(visible);
            }
        }
    }

    private Transform Surface => spot == null ? board : spot.surface;
    private RectTransform[] Papers => spot == null ? papers : spot.papers;
    private GameObject[] Highlights => spot == null ? highlights : spot.highlights;

    private void SelectBoard(Vector3 _origin)
    {
        BoardSpot next = null;
        foreach (BoardSpot other in otherBoards)
        {
            if ((other.surface.position - _origin).sqrMagnitude <= reach * reach)
            {
                next = other;
                break;
            }
        }
        if (spot != next)
        {
            Highlight(-1);
            spot = next;
        }
    }

    // 게시판 옆이나 종이 사이의 빈 공간에서는 의뢰를 열지 않는다.
    private int PaperAt(Vector3 _origin, Vector3 _forward)
    {
        var ray = new Ray(_origin, _forward);
        RectTransform[] targets = Papers;
        if (!new Plane(Surface.forward, targets[0].position).Raycast(ray, out float distance))
        {
            return -1;
        }
        Vector3 point = ray.GetPoint(distance);
        // Start 이전의 씬 미리보기에서는 활성 종이가 표시 중인 장을 결정한다.
        int start = occupiedSheets == null ? 0 : sheet * PapersPerSheet;
        int end = occupiedSheets == null ? targets.Length : Mathf.Min(start + PapersPerSheet, targets.Length);
        for (int i = start; i < end; i++)
        {
            if (targets[i].gameObject.activeSelf && targets[i].rect.Contains(targets[i].InverseTransformPoint(point)))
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
            Highlights[highlighted].SetActive(false);
        }
        highlighted = _index;
        if (_index >= 0)
        {
            Highlights[_index].SetActive(true);
        }
    }

    private void ShowBoard()
    {
        var letter = letters[page];
        Highlight(page);
        bool multiple = NextSheet() != sheet;
        int count = occupiedSheets.Length;
        heading.text = multiple ? $"의뢰 {letter.Id}번    ·    {sheet + 1}/{count}장" : $"의뢰 게시판    {letter.Id}번";
        title.text = letter.Title;
        detail.text = $"{letter.Place}   ·   {UIManager.RewardLabel(letter)}\n{letter.ObjectiveSummary}";
        action.text = multiple ? $"[{GameControls.Label(GameAction.Interact)}] 상세   [{GameControls.Label(GameAction.Run)}+{GameControls.Label(GameAction.Page)}] 이전   [{GameControls.Label(GameAction.Page)}] 다음" : $"[{GameControls.Label(GameAction.Interact)}]  상세보기   ·   {GameControls.Label(GameAction.Use)}";
    }

    private void OpenLetter()
    {
        var letter = letters[page];
        panel.SetActive(false);
        movement.enabled = false;
        hands.enabled = false;
        popup.Show(letter, string.Join(" · ", quest.CheckAccept(letter.Id).Errors), LicenseToShow(letter.Id) != null);
        hands.PlayLetterSound();
    }

    // 자격 말고도 막힌 이유가 있으면 그 이유를 먼저 보여 준다
    private string LicenseToShow(string _letterId)
    {
        bool posted = quest.Phase == EQuestPhase.Board && postedIds.Contains(_letterId);
        return shop != null && posted ? quest.MissingLicense(_letterId) : null;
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
        string license = LicenseToShow(letter.Id);
        if (license != null)
        {
            CloseLetter();
            shop.OpenLicense(license);
            return;
        }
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
