using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// 의뢰서 13번, 03번, 66번, 16번을 이어서 돌리고 완료한 의뢰를 다시 맡는다.
public sealed class WorkCycleTests
{
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/WorkCycle_Test.unity";
    private const float TravelLimit = 10f;

    private static object Call(object _target, string _method, params object[] _arguments)
    {
        return _target.GetType().GetMethod(_method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_target, _arguments);
    }

    private static string ShownLetter()
    {
        var view = Object.FindAnyObjectByType<VillageInteractionView>();
        int page = (int)typeof(VillageInteractionView).GetField("page", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view);
        return ((string[])typeof(VillageInteractionView).GetField("letterIds", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(view))[page];
    }

    private static string Posted()
    {
        return string.Join(",", QuestManager.Instance.BoardLetters().Select(_letter => _letter.Id));
    }

    private static void Clean(FloorDirt _dirt, string _tool, float _amount)
    {
        Call(_dirt, "Clean", System.Enum.Parse(typeof(ToolWheel).GetNestedType("ETool", BindingFlags.NonPublic), _tool), _amount);
    }

    private static void Mop(FloorDirt _dirt, float _amount)
    {
        Clean(_dirt, "Mop", _amount);
    }

    // 배치 모드는 포커스가 없어 손 입력이 멈추므로 보자기를 직접 진행시킨다
    private static IEnumerator Collect(HandItem _item)
    {
        var hands = Object.FindAnyObjectByType<PlayerHands>();
        object bag = Bag();
        Call(bag, "Collect", _item, hands.transform);
        while (_item.gameObject.activeSelf)
        {
            object full = Call(bag, "Tick");
            if (full != null)
            {
                Call(hands, "PickUp", full);
            }
            yield return null;
        }
    }

    private static object Bag()
    {
        return typeof(PlayerHands).GetField("bag", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Object.FindAnyObjectByType<PlayerHands>());
    }

    private static int BagCount()
    {
        object bag = Bag();
        return (int)bag.GetType().GetProperty("Count", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(bag);
    }

    private static int BundleCount()
    {
        return Object.FindObjectsByType<HandItem>(FindObjectsInactive.Include).Count(_item => _item.gameObject.scene.IsValid() && _item.Kind == HandItem.EKind.Bundle && _item.name.EndsWith("(Clone)"));
    }

    private static IEnumerator WaitFor(EQuestPhase _phase)
    {
        float limit = Time.realtimeSinceStartup + TravelLimit;
        while (QuestManager.Instance.Phase != _phase && Time.realtimeSinceStartup < limit)
        {
            yield return null;
        }
        Assert.AreEqual(_phase, QuestManager.Instance.Phase);
    }

    [TestCase(Main)]
    [TestCase(TestScene)]
    [TestCase("Assets/_Project/Scenes/TestScenes/Village_Test.unity")]
    public void BoardTargetsTenIndividualPapers(string _path)
    {
        var roots = EditorSceneManager.OpenScene(_path).GetRootGameObjects();
        var view = roots.SelectMany(_root => _root.GetComponentsInChildren<VillageInteractionView>(true)).Single();
        var data = new SerializedObject(view);
        var papers = data.FindProperty("papers");
        var ids = data.FindProperty("letterIds");
        var board = (Transform)data.FindProperty("board").objectReferenceValue;
        var popup = (QuestDetails)data.FindProperty("popup").objectReferenceValue;
        Assert.IsFalse(popup.gameObject.activeSelf);
        Assert.AreEqual(2, popup.GetComponentsInChildren<Button>(true).Length);
        Assert.AreEqual(10, papers.arraySize);
        Assert.AreEqual(10, ids.arraySize);
        Assert.AreEqual(10, data.FindProperty("highlights").arraySize);
        var rows = new System.Collections.Generic.List<float>();
        var numbers = new System.Collections.Generic.HashSet<string>();
        Vector3 origin = board.position - board.forward * 2f;
        for (int i = 0; i < 10; i++)
        {
            var paper = (RectTransform)papers.GetArrayElementAtIndex(i).objectReferenceValue;
            var id = ids.GetArrayElementAtIndex(i).stringValue;
            Assert.IsTrue(numbers.Add(id));
            Assert.AreEqual("Letter " + id, paper.name);
            rows.Add(paper.anchoredPosition.y);
            Assert.AreEqual(i, Call(view, "PaperAt", origin, (paper.position - origin).normalized));
        }
        CollectionAssert.AreEqual(new[] { 5, 5 }, rows.GroupBy(_y => _y).Select(_row => _row.Count()));
        Assert.AreEqual(-1, Call(view, "PaperAt", origin, board.forward));
    }

    [TestCase(Main)]
    [TestCase(TestScene)]
    public void SceneConnectsTheWholeCycle(string _path)
    {
        var roots = EditorSceneManager.OpenScene(_path).GetRootGameObjects();
        var cycle = roots.SelectMany(_root => _root.GetComponentsInChildren<WorkCycle>(true)).Single();
        var fields = roots.SelectMany(_root => _root.GetComponentsInChildren<QuestField>(true)).ToArray();
        foreach (var component in fields.Cast<MonoBehaviour>().Append(cycle))
        {
            var property = new SerializedObject(component).GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference)
                {
                    Assert.IsTrue(property.objectReferenceValue != null, component.name + "." + property.propertyPath);
                }
            }
        }
        Assert.IsTrue(fields.All(_field => !_field.gameObject.activeSelf));
        var order = new SerializedObject(cycle).FindProperty("fields");
        Assert.AreEqual(4, order.arraySize);
        CheckField((QuestField)order.GetArrayElementAtIndex(0).objectReferenceValue, "13", 6, 0);
        CheckField((QuestField)order.GetArrayElementAtIndex(1).objectReferenceValue, "03", 6, 6);
        CheckField((QuestField)order.GetArrayElementAtIndex(2).objectReferenceValue, "66", 18, 10);
        CheckField((QuestField)order.GetArrayElementAtIndex(3).objectReferenceValue, "16", 10, 0);
        // 빗자루가 없으면 도구 휠에서 골라도 먼지를 쓸 수 없다
        var hands = roots.SelectMany(_root => _root.GetComponentsInChildren<PlayerHands>(true)).Single();
        Assert.IsNotNull(new SerializedObject(hands).FindProperty("broomItem").objectReferenceValue);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    // 배치만 하고 연결을 빠뜨린 오염이 없는지 함께 확인한다
    private static void CheckField(QuestField _field, string _letterId, int _surfaces, int _litter)
    {
        var data = new SerializedObject(_field);
        Assert.AreEqual(_letterId, _field.LetterId);
        Assert.AreEqual(_surfaces, data.FindProperty("surfaces").arraySize);
        Assert.AreEqual(_litter, data.FindProperty("litter").arraySize);
        Assert.AreEqual(_surfaces, _field.GetComponentsInChildren<DirtSurface>(true).Length);
        Assert.AreEqual(_litter, _field.GetComponentsInChildren<HandItem>(true).Length);
    }

    [UnityTest]
    public IEnumerator LettersRunFromBoardToNextLetterAndPayOnce()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        var quest = QuestManager.Instance;
        var user = UserManager.Instance;
        var cycle = Object.FindAnyObjectByType<WorkCycle>();
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        var hud = Object.FindAnyObjectByType<SurfaceProgressView>().transform.parent;
        var remaining = hud.Find("Remaining/Count").GetComponent<Text>();
        var map = hud.Find("MapFrame").gameObject;
        int silver = user.Silver;
        Assert.AreEqual("13", ShownLetter());
        Assert.AreEqual("13", Posted(), "처음에는 마구간만 붙는다");
        Assert.IsFalse(quest.Accept("66").Ok);
        Assert.AreEqual("의뢰 대기 중", remaining.text);

        Assert.IsFalse(quest.Accept("18").Ok, "현장이 없는 의뢰는 수락할 수 없다");
        Assert.IsFalse(quest.Settle().Ok);
        Assert.IsTrue(quest.Accept("13").Ok);
        Assert.IsFalse(quest.Accept("13").Ok, "이동 중 반복 수락");
        Assert.IsFalse(player.enabled);
        yield return WaitFor(EQuestPhase.Working);
        Assert.IsTrue(player.enabled);
        Assert.IsTrue(map.activeInHierarchy);
        Assert.IsTrue(map.transform.Find("Plan 13").gameObject.activeInHierarchy);
        Assert.IsFalse(map.transform.Find("Village_Test-Plan").gameObject.activeSelf);
        Assert.Less(((RectTransform)map.transform.Find("Pin-Player")).anchoredPosition.magnitude, 140f);
        var field = Object.FindAnyObjectByType<QuestField>();
        Assert.Less(Vector3.Distance(player.transform.position, field.Entry.position), 0.5f);
        StringAssert.Contains("6 / 6", remaining.text);
        Assert.IsTrue(hud.GetComponentsInChildren<Text>().Any(_text => _text.text == "남문 마구간"));
        Assert.IsTrue(hud.GetComponentsInChildren<Text>().Any(_text => _text.text == "의뢰 현장"));

        var dirt = field.GetComponentsInChildren<FloorDirt>();
        Assert.AreEqual(6, dirt.Length);
        for (int i = 0; i < 5; i++)
        {
            Mop(dirt[i], 1f);
        }
        Mop(dirt[5], 0.5f);
        Assert.AreEqual(EQuestPhase.Working, quest.Phase);
        Assert.IsFalse(quest.Settle().Ok, "남은 오염이 있으면 정산할 수 없다");
        Assert.AreEqual(silver, user.Silver);
        Mop(dirt[5], 0.5f);
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Assert.IsTrue(cycle.transform.Find("Finish prompt").gameObject.activeSelf);

        int rows = StoreManager.Instance.Ledger.Count;
        Call(cycle, "Finish");
        Call(cycle, "Finish");
        Assert.IsFalse(quest.Settle().Ok);
        Assert.AreEqual(silver + 15, user.Silver);
        Assert.AreEqual(rows + 1, StoreManager.Instance.Ledger.Count);
        Assert.AreEqual(EQuestPhase.Result, quest.Phase);
        Assert.IsFalse(cycle.transform.Find("Finish prompt").gameObject.activeSelf);
        Assert.IsTrue(cycle.transform.Find("Result").gameObject.activeSelf);
        Assert.IsFalse(player.enabled);

        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);
        Assert.IsTrue(player.enabled);
        Assert.IsTrue(map.activeSelf);
        Assert.IsTrue(map.transform.Find("Village_Test-Plan").gameObject.activeSelf);
        Assert.IsFalse(map.transform.Find("Plan 13").gameObject.activeSelf);
        Assert.IsTrue(field == null);
        Assert.Less(Vector3.Distance(player.transform.position, new Vector3(35f, 0f, 21.65f)), 0.5f);
        Assert.AreEqual("의뢰 대기 중", remaining.text);
        Assert.IsTrue(hud.GetComponentsInChildren<Text>().Any(_text => _text.text == "버들나루"));
        Assert.IsNull(quest.Current);
        Assert.AreEqual("03,66,16", Posted());
        Assert.IsFalse(quest.Accept("13").Ok, "모두 열리기 전 재수락");

        Assert.AreEqual("03", ShownLetter());
        Assert.IsTrue(quest.Accept("03").Ok);
        yield return WaitFor(EQuestPhase.Working);
        var tower = Object.FindAnyObjectByType<QuestField>();
        Assert.IsTrue(map.transform.Find("Plan 03").gameObject.activeInHierarchy);
        Assert.AreEqual("03", tower.LetterId);
        Assert.Less(Vector3.Distance(player.transform.position, tower.Entry.position), 0.5f);
        StringAssert.Contains("12 / 12", remaining.text);
        var feathers = tower.GetComponentsInChildren<HandItem>();
        var droppings = tower.GetComponentsInChildren<FloorDirt>();
        Clean(droppings[0], "Mop", 1f);
        StringAssert.Contains("12 / 12", remaining.text);
        foreach (var dropping in droppings)
        {
            Clean(dropping, "Brush", 1f);
        }
        StringAssert.Contains("6 / 12", remaining.text);
        Assert.AreEqual(EQuestPhase.Working, quest.Phase);
        foreach (var feather in feathers)
        {
            Assert.AreEqual(EQuestPhase.Working, quest.Phase);
            yield return Collect(feather);
        }
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Assert.AreEqual("오염 제거 완료", remaining.text);
        Call(cycle, "Finish");
        Assert.AreEqual(silver + 15 + 22, user.Silver);
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);
        Assert.AreEqual("의뢰 대기 중", remaining.text);
        Assert.AreEqual(0, BagCount(), "종탑의 깃털을 다음 현장에 가져가지 않는다");

        Assert.AreEqual("13,03,66,16", Posted());
        Assert.AreEqual("66", ShownLetter());
        Assert.IsTrue(quest.Accept("66").Ok);
        yield return WaitFor(EQuestPhase.Working);
        var bakery = Object.FindAnyObjectByType<QuestField>();
        Assert.IsTrue(map.transform.Find("Plan 66").gameObject.activeInHierarchy);
        Assert.AreEqual("66", bakery.LetterId);
        Assert.Less(Vector3.Distance(player.transform.position, bakery.Entry.position), 0.5f);
        StringAssert.Contains("28 / 28", remaining.text);
        foreach (var scrap in bakery.GetComponentsInChildren<HandItem>())
        {
            yield return Collect(scrap);
        }
        StringAssert.Contains("18 / 28", remaining.text);
        Assert.AreEqual(1, BundleCount());
        var stains = bakery.GetComponentsInChildren<FloorDirt>();
        Assert.AreEqual(14, stains.Length);
        foreach (var stain in stains)
        {
            Clean(stain, "Broom", 1f);
        }
        StringAssert.Contains("13 / 28", remaining.text);
        foreach (var stain in stains)
        {
            Clean(stain, "Mop", 1f);
        }
        StringAssert.Contains("9 / 28", remaining.text);
        foreach (var stain in stains)
        {
            Clean(stain, "Brush", 1f);
        }
        StringAssert.Contains("4 / 28", remaining.text);
        foreach (var pane in bakery.GetComponentsInChildren<WindowDirt>())
        {
            Assert.AreEqual(EQuestPhase.Working, quest.Phase);
            Call(pane, "Wipe", Vector2.zero, Vector2.zero, 10f);
        }
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Call(cycle, "Finish");
        Assert.AreEqual(silver + 15 + 22 + 32, user.Silver);
        Assert.IsTrue(cycle.GetComponentsInChildren<Text>().Any(_text => _text.text == "바닥의 밀가루 먼지 쓸기 외 4건"));
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);
        yield return null;
        Assert.AreEqual(0, BundleCount(), "들고 있던 보따리는 마을로 가져오지 않는다");
        Assert.AreEqual(0, BagCount());
        Assert.AreEqual("13,03,66,16", Posted());
        Assert.IsFalse(quest.Accept("18").Ok);

        // 필경소의 잉크는 작은 천으로만 닦인다
        silver = user.Silver;
        Assert.IsTrue(quest.Accept("16").Ok);
        yield return WaitFor(EQuestPhase.Working);
        var scriptorium = Object.FindAnyObjectByType<QuestField>();
        Assert.IsTrue(map.transform.Find("Plan 16").gameObject.activeInHierarchy);
        Assert.Less(Vector3.Distance(player.transform.position, scriptorium.Entry.position), 0.5f);
        StringAssert.Contains("10 / 10", remaining.text);
        foreach (var spill in scriptorium.GetComponentsInChildren<FloorDirt>())
        {
            Clean(spill, "Mop", 1f);
            Assert.AreEqual(EQuestPhase.Working, quest.Phase);
            Clean(spill, "Cloth", 1f);
        }
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Call(cycle, "Finish");
        Assert.AreEqual(silver + 18, user.Silver);
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);

        // 완료한 의뢰를 다시 맡으면 현장이 처음 상태로 돌아오고 보상도 다시 나온다
        silver = user.Silver;
        yield return Repeat("13", "6 / 6");
        Assert.AreEqual(silver + 15, user.Silver);
        yield return Repeat("03", "12 / 12");
        Assert.AreEqual(silver + 15 + 22, user.Silver);
        yield return Repeat("66", "28 / 28");
        yield return Repeat("66", "28 / 28");
        yield return Repeat("16", "10 / 10");
        Assert.AreEqual(silver + 15 + 22 + 32 * 2 + 18, user.Silver);
        Assert.AreEqual("13,03,66,16", Posted());
        yield return new ExitPlayMode();
    }

    private static IEnumerator Repeat(string _letterId, string _count)
    {
        var quest = QuestManager.Instance;
        var cycle = Object.FindAnyObjectByType<WorkCycle>();
        var remaining = Object.FindAnyObjectByType<SurfaceProgressView>().transform.parent.Find("Remaining/Count").GetComponent<Text>();
        Assert.IsTrue(quest.Accept(_letterId).Ok);
        yield return WaitFor(EQuestPhase.Working);
        StringAssert.Contains(_count, remaining.text);
        var field = Object.FindAnyObjectByType<QuestField>();
        foreach (var item in field.GetComponentsInChildren<HandItem>())
        {
            yield return Collect(item);
        }
        foreach (var dirt in field.GetComponentsInChildren<FloorDirt>())
        {
            foreach (string tool in new[] { "Broom", "Mop", "Brush", "Cloth" })
            {
                Clean(dirt, tool, 1f);
            }
        }
        foreach (var pane in field.GetComponentsInChildren<WindowDirt>())
        {
            Call(pane, "Wipe", Vector2.zero, Vector2.zero, 10f);
        }
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Call(cycle, "Finish");
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);
        yield return null;
        // 씬에 배치한 원본 네 개만 남고 사본과 주운 쓰레기는 쌓이지 않는다
        Assert.AreEqual(4, Object.FindObjectsByType<QuestField>(FindObjectsInactive.Include).Count(_field => _field.gameObject.scene.IsValid()));
        Assert.AreEqual(16, Object.FindObjectsByType<HandItem>(FindObjectsInactive.Include).Count(_item => _item.gameObject.scene.IsValid() && _item.Kind == HandItem.EKind.Litter));
        Assert.AreEqual(0, BundleCount());
        Assert.AreEqual(0, BagCount());
    }

    // 두 번째 의뢰는 어느 쪽을 먼저 끝내도 세 장이 모두 붙는다
    [UnityTest]
    public IEnumerator BakeryFirstAlsoOpensEveryLetter()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/TestScenes/Village_Test.unity");
        yield return new EnterPlayMode();
        yield return null;
        var quest = QuestManager.Instance;
        Assert.AreEqual("", Posted(), "현장이 없는 씬의 게시판은 비어 있다");
        quest.SetFields(new[] { "13", "03", "66" });
        foreach (string id in new[] { "13", "66" })
        {
            Assert.IsTrue(quest.Accept(id).Ok);
            Assert.IsTrue(quest.BeginWork());
            Assert.IsTrue(quest.ReportFieldClean());
            Assert.IsTrue(quest.Settle().Ok);
            Assert.IsTrue(quest.ReturnToBoard());
        }
        Assert.AreEqual("13,03,66", Posted());
        Assert.AreEqual("03", ShownLetter());
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator RunningGoldContractBlocksLetter()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        var store = StoreManager.Instance;
        int runId = store.Accept("ST-01", new[] { "BR-01" }).RunId;
        Assert.IsFalse(QuestManager.Instance.Accept("13").Ok);
        Assert.IsTrue(store.Abandon(runId));
        Assert.IsTrue(QuestManager.Instance.CheckAccept("13").Ok);
        yield return new ExitPlayMode();
    }
}
