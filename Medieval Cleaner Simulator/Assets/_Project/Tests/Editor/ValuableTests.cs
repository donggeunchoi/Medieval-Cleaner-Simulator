using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class ValuableTests
{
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

    // 난이도는 발견 확률만 바꾸고, 어떤 물건인지는 모든 난이도에서 같은 비율이다
    [TestCase(1, 5)]
    [TestCase(2, 10)]
    [TestCase(3, 15)]
    [TestCase(4, 20)]
    [TestCase(5, 25)]
    public void FindChanceAndGradeRules(int _level, int _chance)
    {
        int[] grades = new int[5];
        const int samples = 40000;
        for (int seed = 0; seed < samples; seed++)
        {
            object plan = draw.Invoke(new object[] { _level, seed });
            int[] tiers = (int[])tierField.GetValue(plan);
            Assert.LessOrEqual(tiers.Length, 1, "의뢰당 최대 1개");
            if (tiers.Length == 0)
            {
                continue;
            }
            grades[tiers[0]]++;
            place.Invoke(plan, new object[] { 6 });
            Assert.That(((int[])slotField.GetValue(plan)).Single(), Is.InRange(0, 5));
        }
        int found = grades.Sum();
        Assert.AreEqual(_chance / 100d, (double)found / samples, .01);
        int[] weights = { 50, 25, 15, 7, 3 };
        for (int i = 0; i < weights.Length; i++)
        {
            Assert.AreEqual(weights[i] / 100d, (double)grades[i] / found, .035);
        }
    }

    [Test]
    public void ReturnReputationFollowsTheCatalogue()
    {
        var items = (Array)roll.GetField("items", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
        CollectionAssert.AreEqual(new[] { ("VA-01", 1, 50), ("VA-02", 2, 25), ("VA-03", 4, 15), ("VA-04", 7, 7), ("VA-05", 10, 3) }, items);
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

    [Test]
    public void EveryLetterHasSixSeparateHiddenFinds()
    {
        var letters = QuestLetterReader.Read(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/QuestLetters.csv").text);
        // 조경 의뢰에는 숨은 귀중품이 없다
        letters.RemoveAll(_letter => _letter.Licenses.Count > 0);
        Assert.AreEqual(51, letters.Count);
        foreach (QuestLetter letter in letters)
        {
            QuestField field = Resources.Load<GameObject>("QuestFields/Field" + letter.Id).GetComponent<QuestField>();
            var spots = (ValuableSpot[])typeof(QuestField).GetField("valuables", Hidden).GetValue(field);
            var surfaces = (DirtSurface[])typeof(QuestField).GetField("surfaces", Hidden).GetValue(field);
            Assert.AreEqual(6, spots.Length, letter.Id);
            var used = new HashSet<FloorDirt>();
            foreach (ValuableSpot spot in spots)
            {
                var cover = (FloorDirt)typeof(ValuableSpot).GetField("cover", Hidden).GetValue(spot);
                Assert.IsTrue(cover && used.Add(cover) && surfaces.Contains(cover), letter.Id);
                Assert.Less(Vector3.Distance(spot.transform.position, cover.transform.position), .03f, letter.Id);
                var models = (GameObject[])typeof(ValuableSpot).GetField("models", Hidden).GetValue(spot);
                Assert.AreEqual(5, models.Length, letter.Id);
                CollectionAssert.AreEqual(new[] { "04_SunCrown", "05_GarnetKey", "02_NorthstarBrooch", "03_EmeraldPendant", "01_RubySignet" }, models.Select(_model => _model.name));
                foreach (GameObject model in models)
                {
                    Assert.IsFalse(model.activeSelf);
                    Assert.IsTrue(model.GetComponentInChildren<MeshRenderer>(true).sharedMaterials.All(_m => _m && _m.shader && _m.shader.name == "Universal Render Pipeline/Lit"));
                    Assert.IsNull(model.GetComponentInChildren<Collider>(true));
                }
            }
        }
    }
}
