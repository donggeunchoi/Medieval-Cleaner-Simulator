using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

// 데이터 파일에는 콘텐츠 ID를 기록하고 의뢰 본문과 가격은 현재 카탈로그에서 다시 읽는다.
internal sealed class UserProgress
{
    // 가방 칸을 따로 기록하기 시작한 저장 형식
    internal const int InventoryVersion = 3;

    internal int Gold { get; set; }
    internal int Silver { get; set; }
    internal int Reputation { get; set; }
    internal double Experience { get; set; }
    internal int HomeTier { get; set; }
    internal int DepotLevel { get; set; }
    internal bool HasCart { get; set; }
    internal Dictionary<string, int> Items { get; } = new Dictionary<string, int>();
    // 소모품과 귀중품. 장비를 담는 Items와 겹치지 않는다
    internal InventorySlots Inventory { get; } = new InventorySlots();
    internal Dictionary<string, int?> Furniture { get; } = new Dictionary<string, int?>();
    internal Dictionary<string, HashSet<int>> Trainings { get; } = new Dictionary<string, HashSet<int>>();
    internal HashSet<string> Licenses { get; } = new HashSet<string>();
    internal HashSet<string> Controls { get; } = new HashSet<string>();
    internal List<QuestLetter> QuestLetters { get; } = new List<QuestLetter>();

    internal int Day { get; set; }
    internal bool TutorialDone { get; set; }
    // 정산하지 않은 의뢰에서 이미 주운 귀중품 번호. 정산하면 지운다
    internal Dictionary<string, HashSet<int>> PickedFinds { get; } = new Dictionary<string, HashSet<int>>();
    internal HashSet<string> Completed { get; } = new HashSet<string>();
    internal List<LedgerRow> Ledger { get; } = new List<LedgerRow>();
    internal int NextPurchase { get; set; } = 1;
    internal int NextSale { get; set; } = 1;
    internal int NextQuest { get; set; } = 1;
    internal int NextRun { get; set; } = 1;

    private static XElement EncodeRow(LedgerRow _row)
    {
        return new XElement("row", new XAttribute("key", _row.Key), new XAttribute("seq", _row.Seq),
            new XAttribute("day", _row.Day), new XAttribute("item", _row.Item), new XAttribute("currency", _row.Currency),
            new XAttribute("before", _row.Before), new XAttribute("delta", _row.Delta), new XAttribute("rep", _row.RepDelta),
            new XAttribute("note", _row.Note));
    }

    internal XElement Encode()
    {
        return new XElement("user",
            new XAttribute("gold", Gold), new XAttribute("silver", Silver), new XAttribute("reputation", Reputation),
            new XAttribute("experience", Experience), new XAttribute("home", HomeTier), new XAttribute("depot", DepotLevel), new XAttribute("cart", HasCart),
            new XAttribute("day", Day), new XAttribute("tutorial", TutorialDone),
            new XElement("completed", Completed.Select(_id => new XElement("id", _id))),
            new XElement("ledger", Ledger.Select(EncodeRow)),
            new XElement("finds", PickedFinds.SelectMany(_letter => _letter.Value.Select(_index => new XElement("find", new XAttribute("letter", _letter.Key), new XAttribute("index", _index))))),
            new XElement("items", Items.Select(_item => new XElement("item", new XAttribute("id", _item.Key), new XAttribute("count", _item.Value)))),
            new XElement("inventory", Enumerable.Range(0, InventorySlots.Capacity).Where(_index => !Inventory[_index].IsEmpty).Select(_index => new XElement("slot", new XAttribute("index", _index), new XAttribute("id", Inventory[_index].ItemId), new XAttribute("count", Inventory[_index].Count)))),
            new XElement("furniture", Furniture.Select(_item => new XElement("item", new XAttribute("id", _item.Key), new XAttribute("cell", _item.Value ?? -1)))),
            new XElement("training", Trainings.Select(_course => new XElement("course", new XAttribute("id", _course.Key), _course.Value.Select(_step => new XElement("step", _step))))),
            new XElement("licenses", Licenses.Select(_id => new XElement("id", _id))),
            new XElement("controls", Controls.Select(_id => new XElement("id", _id))),
            new XElement("letters", QuestLetters.Select(_letter => new XElement("id", _letter.Id))));
    }

    internal static UserProgress Decode(XElement _node, IReadOnlyDictionary<string, QuestLetter> _letters, int _version)
    {
        Require(_node != null && _node.Name == "user", "사용자 데이터");
        UserProgress result = new UserProgress
        {
            Gold = (int)_node.Attribute("gold"),
            Silver = (int)_node.Attribute("silver"),
            Reputation = (int)_node.Attribute("reputation"),
            Experience = (double)_node.Attribute("experience"),
            HomeTier = (int)_node.Attribute("home"),
            DepotLevel = (int)_node.Attribute("depot"),
            HasCart = (bool)_node.Attribute("cart")
        };
        Require(result.Gold >= 0 && result.Silver >= 0 && result.Reputation >= 0, "재화 또는 평판");
        Require(result.Experience >= 0 && result.Experience < UserManager.ExperiencePerReputation, "잔여 경험치");
        Require(result.HomeTier >= 0 && result.HomeTier < EconomyConfig.HomeCells.Length, "주택 단계");
        Require(result.DepotLevel >= 0 && result.DepotLevel < EconomyConfig.DepotSlots.Length, "거점 단계");

        foreach (XElement entry in Entries(_node, "items", "item"))
        {
            string id = (string)entry.Attribute("id");
            int count = (int)entry.Attribute("count");
            Require(EconomyCatalog.Items.TryGetValue(id, out ItemDef item) && (item.Kind == EItemKind.Equipment || item.Kind == EItemKind.Consumable) && count >= 0, "물품");
            Require(count <= (item.Kind == EItemKind.Consumable ? EconomyConfig.CleanerStack : 1), "보유 한도");
            if (item.Kind == EItemKind.Equipment)
            {
                result.Items.Add(id, count);
                continue;
            }
            // 형식 2까지는 소모품을 장비와 함께 적었다. 한 번 가방으로 옮기면 다음 저장부터 inventory에만 적는다.
            Require(_version < InventoryVersion && result.Inventory.CountOf(id) == 0, "소모품 위치");
            Require(count == 0 || result.Inventory.TryAdd(id, count, EconomyConfig.CleanerStack), "소모품 이전");
        }
        if (_version >= InventoryVersion)
        {
            foreach (XElement entry in Entries(_node, "inventory", "slot"))
            {
                string id = (string)entry.Attribute("id");
                int count = (int)entry.Attribute("count");
                Require(id != null && EconomyCatalog.Items.TryGetValue(id, out ItemDef item) && (item.Kind == EItemKind.Consumable || (item.Kind == EItemKind.Valuable && count == 1)), "가방 물품");
                Require(result.Inventory.Restore((int)entry.Attribute("index"), id, count), "가방 칸");
            }
        }
        Require(result.Items.Count(_pair => _pair.Value > 0) <= EconomyConfig.DepotSlots[result.DepotLevel], "거점 보관 칸");
        HashSet<int> occupied = new HashSet<int>();
        foreach (XElement entry in Entries(_node, "furniture", "item"))
        {
            string id = (string)entry.Attribute("id");
            int cell = (int)entry.Attribute("cell");
            Require(EconomyCatalog.Items.TryGetValue(id, out ItemDef item) && item.Kind == EItemKind.Furniture, "가구");
            Require(cell == -1 || (cell >= 0 && cell < EconomyConfig.HomeCells[result.HomeTier] && occupied.Add(cell)), "가구 배치");
            result.Furniture.Add(id, cell == -1 ? (int?)null : cell);
        }
        foreach (XElement course in Entries(_node, "training", "course"))
        {
            string id = (string)course.Attribute("id");
            Require(EconomyCatalog.Licenses.TryGetValue(id, out LicenseDef license), "실습");
            HashSet<int> steps = new HashSet<int>();
            foreach (XElement step in course.Elements())
            {
                int index = (int)step;
                Require(step.Name == "step" && index >= 0 && index < license.Steps.Count && steps.Add(index), "실습 단계");
            }
            result.Trainings.Add(id, steps);
        }
        foreach (XElement entry in Entries(_node, "licenses", "id"))
        {
            string id = entry.Value;
            Require(result.Trainings.TryGetValue(id, out HashSet<int> steps) && steps.Count == EconomyCatalog.Licenses[id].Steps.Count && result.Licenses.Add(id), "취득 자격");
        }
        foreach (XElement entry in Entries(_node, "controls", "id"))
        {
            Require(result.Controls.Add(entry.Value), "학습 조작");
        }
        HashSet<string> received = new HashSet<string>();
        foreach (XElement entry in Entries(_node, "letters", "id"))
        {
            Require(_letters.TryGetValue(entry.Value, out QuestLetter letter) && received.Add(entry.Value), "수락한 의뢰");
            result.QuestLetters.Add(letter);
        }
        if (_version == 1)
        {
            result.TutorialDone = result.QuestLetters.Count > 0;
            return result;
        }
        result.Day = (int)_node.Attribute("day");
        result.TutorialDone = (bool)_node.Attribute("tutorial");
        Require(result.Day >= 0 && result.Day <= int.MaxValue - EconomyConfig.MonthDays, "작업일");
        foreach (XElement entry in Entries(_node, "completed", "id"))
        {
            Require(_letters.ContainsKey(entry.Value) && result.Completed.Add(entry.Value), "완료 의뢰");
        }
        // 형식 3의 처음 저장에는 이 항목이 없다
        if (_node.Element("finds") != null)
        {
            foreach (XElement entry in Entries(_node, "finds", "find"))
            {
                string id = (string)entry.Attribute("letter");
                int index = (int)entry.Attribute("index");
                Require(id != null && _letters.ContainsKey(id) && index >= 0, "주운 귀중품");
                if (!result.PickedFinds.TryGetValue(id, out HashSet<int> picked))
                {
                    picked = new HashSet<int>();
                    result.PickedFinds.Add(id, picked);
                }
                Require(picked.Add(index), "주운 귀중품");
            }
        }
        var sequences = new Dictionary<string, int>();
        foreach (XElement entry in Entries(_node, "ledger", "row"))
        {
            LedgerRow row = result.ReadRow(entry);
            sequences.TryGetValue(row.Key, out int previous);
            Require(row.Seq == previous + 1, "장부 거래 순서");
            sequences[row.Key] = row.Seq;
            result.Ledger.Add(row);
        }
        return result;
    }

    private LedgerRow ReadRow(XElement _entry)
    {
        string key = (string)_entry.Attribute("key") ?? "";
        int split = key.IndexOf('-');
        Require(split > 0, "장부 키");
        string digits = key.Substring(split + 1);
        int number = int.Parse(digits, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture);
        Require(number > 0 && number < int.MaxValue - 1 && digits == number.ToString(System.Globalization.CultureInfo.InvariantCulture), "거래 번호");
        switch (key.Substring(0, split))
        {
            case "buy":
            {
                NextPurchase = Math.Max(NextPurchase, number + 1);
                break;
            }
            case "sell":
            {
                NextSale = Math.Max(NextSale, number + 1);
                break;
            }
            case "quest":
            {
                NextQuest = Math.Max(NextQuest, number + 1);
                break;
            }
            case "run":
            {
                NextRun = Math.Max(NextRun, number + 1);
                break;
            }
            default:
            {
                throw new InvalidDataException("장부 거래 유형");
            }
        }
        string currency = (string)_entry.Attribute("currency");
        Require(currency == nameof(ECurrency.Gold) || currency == nameof(ECurrency.Silver), "장부 통화");
        LedgerRow row = new LedgerRow
        {
            Key = key,
            Seq = (int)_entry.Attribute("seq"),
            Day = (int)_entry.Attribute("day"),
            Item = (string)_entry.Attribute("item"),
            Currency = currency == nameof(ECurrency.Gold) ? ECurrency.Gold : ECurrency.Silver,
            Before = (int)_entry.Attribute("before"),
            Delta = (int)_entry.Attribute("delta"),
            RepDelta = (int)_entry.Attribute("rep"),
            Note = (string)_entry.Attribute("note")
        };
        row.After = checked(row.Before + row.Delta);
        Require(row.Seq > 0 && row.Day >= 0 && row.Day <= Day && row.Before >= 0 && row.After >= 0 && row.Item != null && row.Note != null, "장부 내역");
        return row;
    }

    private static IEnumerable<XElement> Entries(XElement _user, string _group, string _entry)
    {
        XElement group = _user.Elements(_group).Single();
        Require(group.Elements().All(_child => _child.Name == _entry), _group);
        return group.Elements();
    }

    internal static void Require(bool _valid, string _field)
    {
        if (!_valid)
        {
            throw new InvalidDataException("유효하지 않은 저장 항목: " + _field);
        }
    }
}
