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

    [TestCase(1, 90, 10, 0, 0)]
    [TestCase(2, 80, 20, 0, 0)]
    [TestCase(3, 70, 25, 5, 0)]
    [TestCase(4, 60, 30, 10, 0)]
    [TestCase(5, 50, 35, 13, 2)]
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
        int[] weights = { 50, 25, 15, 7, 3 };
        for (int i = 0; i < _level; i++)
        {
            Assert.AreEqual((double)weights[i] / weights.Take(_level).Sum(), (double)grades[i] / grades.Sum(), .025);
        }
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
