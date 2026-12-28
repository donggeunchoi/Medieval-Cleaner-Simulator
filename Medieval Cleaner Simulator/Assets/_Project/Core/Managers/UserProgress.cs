using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

// 데이터 파일에는 콘텐츠 ID를 기록하고 의뢰 본문과 가격은 현재 카탈로그에서 다시 읽는다.
internal sealed class UserProgress
{
    internal int Gold { get; set; }
    internal int Silver { get; set; }
    internal int Reputation { get; set; }
    internal double Experience { get; set; }
    internal int HomeTier { get; set; }
    internal int DepotLevel { get; set; }
    internal bool HasCart { get; set; }
    internal Dictionary<string, int> Items { get; } = new Dictionary<string, int>();
    internal Dictionary<string, int?> Furniture { get; } = new Dictionary<string, int?>();
    internal Dictionary<string, HashSet<int>> Trainings { get; } = new Dictionary<string, HashSet<int>>();
    internal HashSet<string> Licenses { get; } = new HashSet<string>();
    internal HashSet<string> Controls { get; } = new HashSet<string>();
    internal List<QuestLetter> QuestLetters { get; } = new List<QuestLetter>();

    internal XElement Encode()
    {
        return new XElement("user",
            new XAttribute("gold", Gold), new XAttribute("silver", Silver), new XAttribute("reputation", Reputation),
            new XAttribute("experience", Experience), new XAttribute("home", HomeTier), new XAttribute("depot", DepotLevel), new XAttribute("cart", HasCart),
            new XElement("items", Items.Select(_item => new XElement("item", new XAttribute("id", _item.Key), new XAttribute("count", _item.Value)))),
            new XElement("furniture", Furniture.Select(_item => new XElement("item", new XAttribute("id", _item.Key), new XAttribute("cell", _item.Value ?? -1)))),
            new XElement("training", Trainings.Select(_course => new XElement("course", new XAttribute("id", _course.Key), _course.Value.Select(_step => new XElement("step", _step))))),
            new XElement("licenses", Licenses.Select(_id => new XElement("id", _id))),
            new XElement("controls", Controls.Select(_id => new XElement("id", _id))),
            new XElement("letters", QuestLetters.Select(_letter => new XElement("id", _letter.Id))));
    }

    internal static UserProgress Decode(XElement _node, IReadOnlyDictionary<string, QuestLetter> _letters)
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
            result.Items.Add(id, count);
        }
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
        return result;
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
