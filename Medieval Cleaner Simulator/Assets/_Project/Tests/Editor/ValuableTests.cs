using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class ValuableTests
{
    // 선 자세와 앉은 자세의 눈높이, 손이 닿는 거리
    private const float EyeHeight = 1.6f;
    private const float CrouchEyeHeight = 0.85f;
    private const float Reach = 2f;
    private const float ItemHeight = 0.05f;
    private const float FloorGap = 0.03f;
    private const float SpotGap = 0.4f;
    private const float WorkGap = 0.12f;
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly Type roll = typeof(QuestField).Assembly.GetType("QuestValuables");
    private static readonly ConstructorInfo draw = roll.GetConstructor(Hidden, null, new[] { typeof(int), typeof(int) }, null);
    private static readonly MethodInfo place = roll.GetMethod("Place", Hidden);
    private static readonly FieldInfo tierField = roll.GetField("tiers", Hidden);
    private static readonly FieldInfo slotField = roll.GetField("slots", Hidden);

    [Test]
    public void InventoryIconsMatchGradeOrder()
    {
        const string path = "Assets/_Project/Art/Valuables/ValuablesAtlas.png";
        string[] names = { "SunCrown", "GarnetKey", "NorthstarBrooch", "EmeraldPendant", "RubySignet" };
        Sprite[] icons = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(_icon => _icon.rect.x).ToArray();
        Assert.AreEqual(names.Length, icons.Length);
        for (int i = 0; i < names.Length; i++)
        {
            Assert.AreEqual("Icon_" + names[i], icons[i].name);
            Assert.AreEqual(new Rect(i * 256, 0, 256, 256), icons[i].rect);
            Assert.AreEqual(new Vector2(128, 128), icons[i].pivot);
        }
    }

    private static readonly int[][] gradePlan =
    {
        new[] { 100 },
        new[] { 60, 40 },
        new[] { 45, 35, 20 },
        new[] { 38, 30, 21, 11 },
        new[] { 30, 28, 22, 13, 7 }
    };

    [TestCase(1, 90, 10, 0, 0)]
    [TestCase(2, 80, 20, 0, 0)]
    [TestCase(3, 70, 25, 5, 0)]
    [TestCase(4, 60, 30, 10, 0)]
    [TestCase(5, 50, 35, 15, 0)]
    public void CountAndGradeRules(int _level, int _none, int _one, int _two, int _three)
    {
        int[] counts = new int[4];
        int[] grades = new int[5];
        const int samples = 10000;
        for (int seed = 0; seed < samples; seed++)
        {
            object plan = draw.Invoke(new object[] { _level, seed });
            int[] tiers = (int[])tierField.GetValue(plan);
            counts[tiers.Length]++;
            if (tiers.Length == 0)
            {
                continue;
            }
            grades[tiers[0]]++;
            Assert.IsTrue(tiers.All(_t => _t >= 0 && _t < _level));
            Assert.LessOrEqual(tiers.Count(_t => _t >= 3), 1);
            Assert.IsTrue(tiers.Where(_t => _t != 0).GroupBy(_t => _t).All(_g => _g.Count() == 1));
            place.Invoke(plan, new object[] { 6 });
            int[] slots = (int[])slotField.GetValue(plan);
            Assert.AreEqual(tiers.Length, slots.Distinct().Count());
            Assert.IsTrue(slots.All(_s => _s >= 0 && _s < 6));
        }
        int[] percentages = { _none, _one, _two, _three };
        for (int i = 0; i < 4; i++)
        {
            Assert.AreEqual(percentages[i] * samples / 100, counts[i], percentages[i] == 0 ? 0 : 12);
        }
        int[] weights = gradePlan[_level - 1];
        for (int i = 0; i < _level; i++)
        {
            Assert.AreEqual(weights[i] / 100d, (double)grades[i] / grades.Sum(), .025);
        }
    }

    [Test]
    public void ReturnReputationFollowsThePlan()
    {
        var items = (Array)roll.GetField("items", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        CollectionAssert.AreEqual(new[] { ("VA-01", 1), ("VA-02", 2), ("VA-03", 4), ("VA-04", 7), ("VA-05", 10) }, items);
    }

    [Test]
    public void SameUnsettledLetterKeepsItsRoll()
    {
        var plans = roll.GetMethod("ForLetter", BindingFlags.NonPublic | BindingFlags.Static);
        var letters = QuestLetterReader.Read(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/QuestLetters.csv").text);
        var history = new List<LedgerRow>();
        foreach (QuestLetter letter in letters)
        {
            object first = plans.Invoke(null, new object[] { letter, history, "local" });
            object second = plans.Invoke(null, new object[] { letter, history, "local" });
            place.Invoke(first, new object[] { 6 });
            place.Invoke(second, new object[] { 6 });
            CollectionAssert.AreEqual((int[])slotField.GetValue(first), (int[])slotField.GetValue(second));
            CollectionAssert.AreEqual((int[])tierField.GetValue(first), (int[])tierField.GetValue(second));
        }
    }

    // 숨긴 자리는 모두 걸어가서 집을 수 있고, 청소할 것이나 서로 겹치지 않아야 한다
    [Test]
    public void EveryLetterHasSixReachableHidingSpots()
    {
        var letters = QuestLetterReader.Read(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/QuestLetters.csv").text);
        // 조경 의뢰에는 숨은 귀중품이 없다
        letters.RemoveAll(_letter => _letter.Licenses.Count > 0);
        Assert.AreEqual(53, letters.Count);
        var problems = new List<string>();
        foreach (QuestLetter letter in letters)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            GameObject copy = Object.Instantiate(Resources.Load<GameObject>("QuestFields/Field" + letter.Id));
            copy.SetActive(true);
            Physics.SyncTransforms();
            QuestField field = copy.GetComponent<QuestField>();
            var spots = (ValuableSpot[])typeof(QuestField).GetField("valuables", Hidden).GetValue(field);
            Assert.AreEqual(6, spots.Distinct().Count(), letter.Id);
            List<Vector3> walkable = FieldMixTests.WalkableSpots(field.Entry.position);
            var work = copy.GetComponentsInChildren<HandItem>(true).Select(_item => _item.gameObject).Concat(copy.GetComponentsInChildren<DirtSurface>(true).Select(_dirt => _dirt.gameObject)).ToArray();
            foreach (ValuableSpot spot in spots)
            {
                Vector3 item = spot.transform.position + Vector3.up * ItemHeight;
                if (!walkable.Any(_place => CanReach(_place + Vector3.up * EyeHeight, item) || CanReach(_place + Vector3.up * CrouchEyeHeight, item)))
                {
                    problems.Add(letter.Id + " " + spot.name + " 손이 닿지 않는다");
                }
                if (!Physics.Raycast(item, Vector3.down, ItemHeight + FloorGap, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !RestsOnMesh(copy, item))
                {
                    problems.Add(letter.Id + " " + spot.name + " 떠 있다");
                }
                if (spots.Any(_other => _other != spot && Vector3.Distance(_other.transform.position, spot.transform.position) < SpotGap))
                {
                    problems.Add(letter.Id + " " + spot.name + " 다른 자리와 가깝다");
                }
                if (work.Any(_work => Vector3.Distance(_work.transform.position, spot.transform.position) < WorkGap))
                {
                    problems.Add(letter.Id + " " + spot.name + " 청소할 것과 겹친다");
                }
                var models = (GameObject[])typeof(ValuableSpot).GetField("models", Hidden).GetValue(spot);
                CollectionAssert.AreEqual(new[] { "04_SunCrown", "05_GarnetKey", "02_NorthstarBrooch", "03_EmeraldPendant", "01_RubySignet" }, models.Select(_model => _model.name));
                foreach (GameObject model in models)
                {
                    Assert.IsFalse(model.activeSelf);
                    Assert.IsTrue(model.GetComponentInChildren<MeshRenderer>(true).sharedMaterials.All(_m => _m && _m.shader && _m.shader.name == "Universal Render Pipeline/Lit"));
                    Assert.IsNull(model.GetComponentInChildren<Collider>(true));
                }
            }
        }
        Assert.IsEmpty(problems, string.Join("\n", problems));
    }

    private static bool CanReach(Vector3 _eye, Vector3 _item)
    {
        return Vector3.Distance(_eye, _item) < Reach && !Physics.Linecast(_eye, _item, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    // 선반처럼 충돌체가 없는 가구는 보이는 모양으로 확인한다
    private static bool RestsOnMesh(GameObject _field, Vector3 _item)
    {
        return _field.GetComponentsInChildren<MeshRenderer>().Any(_renderer => _renderer.bounds.Contains(_item + Vector3.down * (ItemHeight + FloorGap)) || (_renderer.bounds.Contains(new Vector3(_item.x, _renderer.bounds.center.y, _item.z)) && Mathf.Abs(_renderer.bounds.max.y - _item.y + ItemHeight) < FloorGap));
    }
}
