using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UniRx;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// 의뢰서 13번, 03번, 66번, 16번, 19번, 21번, 18번을 이어서 돌리고 완료한 의뢰를 다시 맡는다.
public sealed class WorkCycleTests
{
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const string TestScene = "Assets/_Project/Scenes/TestScenes/WorkCycle_Test.unity";
    private const int CleaningLetters = 53;
    private const int GardenLetters = 9;
    private const float UpperFloor = 3f;
    private const float TravelLimit = 10f;
    private const double WallTimeLimit = 45d;

    // 기존 의뢰 보상만 비교한다. 귀중품을 포함한 총액은 전체 현장 순회에서 별도로 검사한다.
    private static int BaseSilver(UserManager _user)
    {
        return _user.Silver - StoreManager.Instance.Ledger.Where(_row => _row.Seq == 2 && _row.Key.StartsWith("quest-")).Sum(_row => _row.Delta);
    }

    private static T Field<T>(object _target, string _name)
    {
        return (T)_target.GetType().GetField(_name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_target);
    }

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

    // 에디터 검사 코루틴의 반복 횟수와 실제 게임 프레임은 다를 수 있다.
    private static IEnumerator WaitForRewardDisplay()
    {
        int end = Time.frameCount + 2;
        float deadline = Time.realtimeSinceStartup + TravelLimit;
        while (Time.frameCount < end && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        Assert.GreaterOrEqual(Time.frameCount, end);
    }

    private static System.Func<string> ObserveReturnSelection(QuestManager _quest, WorkCycle _cycle)
    {
        string selection = null;
        _quest.Changed.Where(_ => _quest.Phase == EQuestPhase.Board).Subscribe(_ => selection = ShownLetter()).AddTo(_cycle);
        return () => selection;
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

    private const int BagCapacity = 10;

    // 시신을 들고 가다 한 번 내려놓은 뒤 수레마다 실을 수 있는 만큼 싣는다
    private static void DeliverBodies(QuestField _field, int _count, Text _remaining)
    {
        var hands = Object.FindAnyObjectByType<PlayerHands>();
        var items = _field.GetComponentsInChildren<HandItem>();
        var bodies = items.Where(_item => _item.Kind == HandItem.EKind.Body).ToArray();
        if (bodies.Length == 0)
        {
            return;
        }
        var carts = items.Where(_item => _item.Kind == HandItem.EKind.Cart).ToArray();
        int capacity = new SerializedObject(carts[0]).FindProperty("wrappedBodies").arraySize;
        Assert.AreEqual(bodies.Length, carts.Length * capacity);
        int others = _field.GetComponentsInChildren<DirtSurface>().Length + _field.GetComponentsInChildren<PullAway>().Length;
        Assert.AreEqual((_count - others - bodies.Length) / BagCapacity, carts[0].transform.Find("Sacks").childCount, "쓰레기 열 개마다 자루가 하나씩 실린다");
        for (int i = 0; i < bodies.Length; i++)
        {
            Transform view = hands.transform;
            Vector3 position = view.position;
            Quaternion rotation = view.rotation;
            Vector3[] before = MapDebris();
            Call(hands, "PickUp", bodies[i]);
            view.SetPositionAndRotation(_field.Entry.position + Vector3.up * 1.62f, _field.Entry.rotation);
            Physics.SyncTransforms();
            Call(hands, "Interact", false, false, false, true, 0f);
            Assert.IsFalse((bool)Call(hands, "get_CarryingBody"), "바닥에 내려놓는다");
            Assert.Less(bodies[i].GetComponent<MeshFilter>().sharedMesh.bounds.size.y, 0.5f, "기대어 있던 시신도 바닥에서는 눕는다");
            Assert.Less(bodies[i].GetComponent<BoxCollider>().size.y, 0.5f);
            Assert.IsFalse((bool)Call(bodies[i], "get_IsCollected"), "바닥에 놓은 시신은 끝난 일이 아니다");
            CollectionAssert.AreNotEqual(before, MapDebris(), "지도 표식이 내려놓은 자리로 옮겨 간다");
            Call(hands, "PickUp", bodies[i]);
            Assert.AreEqual(i < capacity, Call(carts[0], "CanReceive", bodies[i]), "수레가 차면 더 받지 않는다");
            HandItem cart = carts[i / capacity];
            view.position = cart.transform.position + new Vector3(2.4f, 1.62f, 0f);
            view.LookAt(cart.transform.position + Vector3.up * 0.5f);
            Physics.SyncTransforms();
            Call(hands, "Interact", false, true, true, false, 0f);
            Assert.IsTrue((bool)Call(bodies[i], "get_IsCollected"), cart.name + "에 싣지 못했다");
            Assert.AreEqual(i % capacity + 1, cart.GetComponentsInChildren<MeshRenderer>().Count(_part => _part.name.StartsWith("WrappedBody")), "실은 만큼 천에 감싼 시신이 보인다");
            StringAssert.Contains($"{others + bodies.Length - i - 1} / {_count}", _remaining.text);
            view.SetPositionAndRotation(position, rotation);
        }
    }

    // 쓰레기 열 개로 묶인 자루는 수레 옆면의 선반에 올린다. 시신 자리는 줄지 않는다
    private static void DeliverSack(PlayerHands _hands, HandItem _cart)
    {
        Transform view = _hands.transform;
        Vector3 position = view.position;
        Quaternion rotation = view.rotation;
        int before = _cart.transform.Find("Sacks").childCount;
        view.position = _cart.transform.position + new Vector3(2.4f, 1.62f, 0f);
        view.LookAt(_cart.transform.position + Vector3.up * 0.5f);
        Physics.SyncTransforms();
        Call(_hands, "Interact", false, true, true, false, 0f);
        Assert.IsFalse((bool)Call(_hands, "get_CarryingBundle"), "수레 옆 선반에 자루를 놓는다");
        Assert.AreEqual(before + 1, _cart.transform.Find("Sacks").childCount);
        view.SetPositionAndRotation(position, rotation);
    }

    // 지도에 그린 오염과 쓰레기의 꼭짓점. 모두 도면 안에 있어야 한다
    private static Vector3[] MapDebris()
    {
        var view = Object.FindAnyObjectByType<MapDebrisView>();
        var populate = typeof(MapDebrisView).GetMethod("OnPopulateMesh", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(VertexHelper) }, null);
        var mesh = new Mesh();
        using (var helper = new VertexHelper())
        {
            populate.Invoke(view, new object[] { helper });
            helper.FillMesh(mesh);
        }
        var vertices = mesh.vertices;
        if (vertices.Length > 0)
        {
            var colors = mesh.colors32;
            Assert.IsTrue(Enumerable.Range(0, colors.Length / 4).Any(_i => !colors[4 * _i].Equals(colors[4 * _i + 1]) || !colors[4 * _i].Equals(colors[4 * _i + 3])), "오염 표식 명암 누락");
        }
        Object.DestroyImmediate(mesh);
        var area = ((RectTransform)view.transform).rect;
        Assert.IsTrue(vertices.All(_vertex => area.Contains(_vertex)), "도면 밖에 그린 표식");
        return vertices;
    }

    private static void Equip(string _tool)
    {
        Call(Object.FindAnyObjectByType<PlayerHands>(), "Equip", System.Enum.Parse(typeof(ToolWheel).GetNestedType("ETool", BindingFlags.NonPublic), _tool));
        Assert.IsFalse(IsBareHanded(), _tool);
    }

    private static bool IsBareHanded()
    {
        var hands = Object.FindAnyObjectByType<PlayerHands>();
        object Field(string _name) => typeof(PlayerHands).GetField(_name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hands);
        bool wiping = (bool)typeof(ToolWheel).GetProperty("HasWipingTool", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hands.GetComponent<ToolWheel>());
        return Field("held") == null && !wiping && !((HandItem)Field("broomItem")).gameObject.activeSelf && !((Transform)Field("handRoot")).gameObject.activeSelf;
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

    // 기상과 화면 전환은 게임 시간으로 진행한다. 백그라운드에서 프레임이 멈춰도 실제 대기는 제한한다.
    private static IEnumerator WaitForTransition(System.Func<bool> _complete)
    {
        double gameDeadline = Time.timeAsDouble + TravelLimit;
        double wallDeadline = Time.realtimeSinceStartupAsDouble + WallTimeLimit;
        while (!_complete() && Time.timeAsDouble < gameDeadline && Time.realtimeSinceStartupAsDouble < wallDeadline)
        {
            yield return null;
        }
    }

    // Play 전환 이전에 생성된 열거자가 플레이어를 캡처하지 않게 한다.
    private static IEnumerator WaitForMovement(FirstPersonPlayer _player)
    {
        return WaitForTransition(() => _player.enabled);
    }

    private static IEnumerator WaitFor(EQuestPhase _phase)
    {
        yield return WaitForTransition(() => QuestManager.Instance.Phase == _phase);
        if (QuestManager.Instance.Phase != _phase)
        {
            var loading = Object.FindAnyObjectByType<QuestLoadingView>();
            string step = loading ? QuestCleanupDriver.Read(loading, "step").ToString() : "None";
            Assert.Fail($"의뢰 {QuestManager.Instance.Current?.Id} 전환 시간 초과. 기대 {_phase}, 현재 {QuestManager.Instance.Phase}, 로딩 {step}, 시간 배율 {Time.timeScale}, 포커스 {Application.isFocused}");
        }
    }

    [Test]
    public void AllQuestLettersHaveStreamingFieldMusic()
    {
        var data = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/QuestLetters.csv");
        var letters = QuestLetterReader.Read(data.text);
        Assert.IsNotEmpty(letters);
        foreach (var letter in letters)
        {
            var clip = Resources.Load<AudioClip>("FieldMusic/Field" + letter.Id);
            Assert.IsNotNull(clip, letter.Place);
            Assert.AreEqual(AudioClipLoadType.Streaming, clip.loadType, letter.Place);
            Assert.AreEqual(2, clip.channels, letter.Place);
            Assert.Greater(clip.length, 30f, letter.Place);
        }
    }

    [UnityTest]
    public IEnumerator ThirdRankMusicFollowsFieldAndStopsOnReturn()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable();
        var quest = QuestManager.Instance;
        var cycle = Object.FindAnyObjectByType<WorkCycle>();
        var music = cycle.GetComponent<AudioSource>();
        var letters = quest.Letters.Where(_letter => _letter.Level == 3).ToArray();
        Assert.IsNotEmpty(letters);
        Assert.IsTrue(music.loop);
        Assert.IsFalse(music.playOnAwake);
        Assert.IsNull(music.clip);
        foreach (var letter in letters)
        {
            Assert.IsTrue(quest.Accept(letter.Id).Ok, letter.Place);
            yield return WaitFor(EQuestPhase.Working);
            Assert.IsNotNull(music.clip, letter.Place);
            Assert.AreEqual("Field" + letter.Id, music.clip.name, letter.Place);
            Assert.AreEqual(AudioClipLoadType.Streaming, music.clip.loadType, letter.Place);
            Assert.IsTrue(music.isActiveAndEnabled, letter.Place);
            Call(cycle, "CloseMenu", true);
            yield return WaitFor(EQuestPhase.Board);
            Assert.IsFalse(music.isPlaying, letter.Place);
            Assert.IsNull(music.clip, letter.Place);
            yield return null;
        }
        yield return new ExitPlayMode();
    }

    [TestCase(Main)]
    [TestCase(TestScene)]
    [TestCase("Assets/_Project/Scenes/TestScenes/Village_Test.unity")]
    public void BoardTargetsTwelvePapersOnEachSheet(string _path)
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
        if (_path == Main)
        {
            Assert.AreEqual("Home board surface", board.name, "마을 게시판은 쓰지 않는다");
            Assert.AreEqual(0, data.FindProperty("otherBoards").arraySize);
        }
        // 조경 의뢰는 도구를 빌려주는 메인씬의 게시판에만 붙는다
        int count = _path == Main ? CleaningLetters + GardenLetters : CleaningLetters;
        Assert.AreEqual(count, papers.arraySize);
        Assert.AreEqual(count, ids.arraySize);
        Assert.AreEqual(count, data.FindProperty("highlights").arraySize);
        // 종이에 적힌 보상이 실제 의뢰 보상과 어긋나지 않는지 함께 본다
        var letterFile = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/QuestLetters.csv");
        var rewards = QuestLetterReader.Read(letterFile.text).ToDictionary(_letter => _letter.Id, _letter => _letter.RewardSilver);
        var levels = QuestLetterReader.Read(letterFile.text).ToDictionary(_letter => _letter.Id, _letter => _letter.Level);
        var rows = new System.Collections.Generic.List<float>();
        var sheet = Enumerable.Range(0, count).Select(_i => ((RectTransform)papers.GetArrayElementAtIndex(_i).objectReferenceValue).gameObject).ToArray();
        // 집 게시판은 첫 청소를 끝낼 때까지 비어 있다
        Assert.AreEqual(_path == Main ? 0 : 12, sheet.Take(12).Count(_paper => _paper.activeSelf));
        Assert.IsFalse(sheet.Skip(12).Any(_paper => _paper.activeSelf), "다음 장은 넘길 때 붙는다");
        var numbers = new System.Collections.Generic.HashSet<string>();
        Vector3 origin = board.position - board.forward * 2f;
        for (int i = 0; i < count; i++)
        {
            for (int k = 0; k < count; k++)
            {
                sheet[k].SetActive(k / 12 == i / 12);
            }
            var paper = (RectTransform)papers.GetArrayElementAtIndex(i).objectReferenceValue;
            var id = ids.GetArrayElementAtIndex(i).stringValue;
            Assert.IsTrue(numbers.Add(id));
            Assert.AreEqual("Letter " + id, paper.name);
            Assert.AreEqual(0.7f, paper.localScale.x, 0.001f, "모든 종이의 크기가 같다");
            if (i < 12)
            {
                rows.Add(paper.anchoredPosition.y);
            }
            Assert.Greater(paper.anchoredPosition.x, -400f, "다가섰을 때 왼쪽 HUD에 가려지는 자리다: " + id);
            string silver = paper.GetComponentsInChildren<Text>(true).Single(_text => _text.name == "Silver").text;
            Assert.AreEqual($"은화 {rewards[id]}닢", silver, id);
            Assert.AreEqual(levels[id], paper.Cast<Transform>().Count(_child => _child.name == "star"), "별 개수가 의뢰 등급과 다르다: " + id);
            Assert.AreEqual(i, Call(view, "PaperAt", origin, (paper.position - origin).normalized));
        }
        CollectionAssert.AreEqual(new[] { 6, 6 }, rows.GroupBy(_y => _y).Select(_row => _row.Count()));
        Assert.AreEqual(-1, Call(view, "PaperAt", origin, board.forward));
    }

    internal static QuestField[] LoadFields(WorkCycle _cycle, bool _instantiate = true)
    {
        var data = new SerializedObject(_cycle);
        var ids = data.FindProperty("fieldIds");
        var sun = (Light)data.FindProperty("villageSun").objectReferenceValue;
        var eyes = (Transform)data.FindProperty("eyes").objectReferenceValue;
        var fields = new QuestField[ids.arraySize];
        for (int i = 0; i < ids.arraySize; i++)
        {
            string id = ids.GetArrayElementAtIndex(i).stringValue;
            var asset = Resources.Load<GameObject>("QuestFields/Field" + id);
            Assert.IsNotNull(asset, id);
            var source = asset.GetComponent<QuestField>();
            Assert.AreEqual(id, source.LetterId);
            Assert.IsTrue((bool)Call(source, "get_IsPlayable"), id);
            var links = new SerializedObject(source).FindProperty("sceneBindings");
            var expected = source.GetComponentsInChildren<MonoBehaviour>(true)
                .Where(_component => _component.GetType().GetInterface("IFieldSceneBinding") != null).ToArray();
            var linked = Enumerable.Range(0, links.arraySize).Select(_j => links.GetArrayElementAtIndex(_j).objectReferenceValue).ToArray();
            CollectionAssert.AreEquivalent(expected, linked, id);
            if (_instantiate)
            {
                source = Object.Instantiate(source, source.transform.position, source.transform.rotation);
                Call(source, "BindScene", sun, eyes);
            }
            fields[i] = source;
        }
        return fields;
    }

    [TestCase(Main)]
    [TestCase(TestScene)]
    public void SceneConnectsTheWholeCycle(string _path)
    {
        var roots = EditorSceneManager.OpenScene(_path).GetRootGameObjects();
        var cycle = roots.SelectMany(_root => _root.GetComponentsInChildren<WorkCycle>(true)).Single();
        Assert.IsEmpty(roots.SelectMany(_root => _root.GetComponentsInChildren<QuestField>(true)));
        var fields = LoadFields(cycle, false);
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
        var resultPanel = (GameObject)new SerializedObject(cycle).FindProperty("resultPanel").objectReferenceValue;
        Assert.IsTrue(resultPanel.GetComponentsInChildren<Text>(true).Any(_label => _label.text == "[E / Esc]  내 집으로 돌아가기"));
        var order = new SerializedObject(cycle).FindProperty("fieldIds");
        Assert.AreEqual(_path == Main ? CleaningLetters + GardenLetters : CleaningLetters, order.arraySize);
        var board = roots.SelectMany(_root => _root.GetComponentsInChildren<VillageInteractionView>(true)).Single();
        var posted = new SerializedObject(board).FindProperty("letterIds");
        var locations = new SerializedObject(cycle.GetComponentInChildren<QuestLoadingView>(true)).FindProperty("locations");
        string[] boardIds = Enumerable.Range(0, posted.arraySize).Select(_i => posted.GetArrayElementAtIndex(_i).stringValue).ToArray();
        string[] loadIds = Enumerable.Range(0, locations.arraySize).Select(_i => locations.GetArrayElementAtIndex(_i).FindPropertyRelative("letterId").stringValue).ToArray();
        QuestField[] connected = fields;
        Assert.IsTrue(connected.All(_field => _field && _field.Entry), _path);
        string[] fieldIds = connected.Select(_field => _field.LetterId).ToArray();
        CollectionAssert.AllItemsAreUnique(fieldIds);
        CollectionAssert.AreEquivalent(fieldIds, boardIds);
        // 조경 의뢰는 같은 맵의 로딩 배경과 도면을 함께 쓴다
        string[] maps = fieldIds.Select(QuestField.MapOf).Distinct().ToArray();
        Assert.AreEqual(CleaningLetters, maps.Length);
        CollectionAssert.AreEquivalent(maps, loadIds);
        var hud = roots.SelectMany(_root => _root.GetComponentsInChildren<FieldHudView>(true)).Single();
        var plans = new SerializedObject(hud).FindProperty("plans");
        string[] mapIds = Enumerable.Range(0, plans.arraySize).Select(_i => plans.GetArrayElementAtIndex(_i).FindPropertyRelative("letterId").stringValue).ToArray();
        CollectionAssert.AreEquivalent(maps, mapIds);
        var csv = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/QuestLetters.csv");
        CollectionAssert.IsSubsetOf(fieldIds, QuestLetterReader.Read(csv.text).Select(_letter => _letter.Id).ToArray());
        CheckField(connected[0], "13", 6, 10);
        CheckField(connected[1], "03", 6, 10);
        CheckField(connected[2], "66", 18, 10);
        CheckField(connected[3], "16", 10, 10);
        CheckField(connected[4], "19", 11, 10);
        CheckField(connected[5], "21", 14, 10);
        CheckField(connected[6], "18", 29, 10);
        CheckField(connected[7], "22", 57, 10);
        CheckField(connected[8], "64", 76, 10);
        CheckField(connected[9], "32", 80, 20);
        CheckField(connected[10], "04", 80, 20);
        CheckField(connected[11], "65", 86, 10);
        CheckField(connected[12], "07", 80, 20);
        CheckField(connected[13], "40", 80, 20);
        CheckField(connected[14], "09", 80, 20);
        CheckField(connected[15], "12", 69, 20);
        CheckField(connected[16], "11", 80, 20);
        CheckField(connected[17], "59", 26, 34);
        CheckField(connected[18], "53", 26, 23);
        CheckField(connected[19], "05", 26, 10);
        CheckField(connected[20], "06", 20, 10);
        CheckField(connected[21], "23", 24, 10);
        CheckField(connected[22], "24", 25, 10);
        CheckField(connected[23], "25", 19, 10);
        CheckField(connected[24], "26", 29, 10);
        CheckField(connected[25], "27", 25, 20);
        CheckField(connected[26], "28", 34, 10);
        CheckField(connected[27], "29", 26, 10);
        CheckField(connected[28], "30", 18, 20);
        CheckField(connected[29], "31", 24, 10);
        CheckField(connected[30], "44", 16, 10);
        CheckField(connected[31], "46", 28, 20);
        CheckField(connected[32], "47", 10, 10);
        CheckField(connected[33], "48", 19, 10);
        CheckField(connected[34], "52", 28, 10);
        CheckField(connected[35], "08", 64, 30);
        CheckField(connected[36], "33", 74, 20);
        CheckField(connected[37], "34", 75, 20);
        CheckField(connected[38], "35", 73, 20);
        CheckField(connected[39], "70", 20, 10);
        CheckField(connected[40], "71", 32, 10);
        CheckField(connected[41], "36", 59, 20);
        CheckField(connected[42], "37", 61, 20);
        CheckField(connected[43], "38", 56, 20);
        CheckField(connected[44], "56", 34, 11);
        CheckField(connected[45], "57", 30, 14);
        CheckField(connected[46], "39", 65, 20);
        CheckField(connected[47], "58", 39, 16);
        CheckField(connected[48], "60", 27, 16);
        CheckField(connected[49], "41", 70, 20);
        CheckField(connected[50], "42", 71, 20);
        CheckField(connected[51], "67", 76, 20);
        CheckField(connected[52], "68", 71, 20);
        // 빗자루가 없으면 도구 휠에서 골라도 먼지를 쓸 수 없다
        var hands = roots.SelectMany(_root => _root.GetComponentsInChildren<PlayerHands>(true)).Single();
        Assert.IsNotNull(new SerializedObject(hands).FindProperty("broomItem").objectReferenceValue);
        Assert.IsFalse(EditorBuildSettings.scenes.Any(_scene => _scene.path == TestScene));
    }

    // 배치만 하고 연결을 빠뜨린 오염이 없는지 함께 확인한다. 수레와 옮겨 놓는 물건은 쓰레기로 세지 않는다
    private static void CheckField(QuestField _field, string _letterId, int _surfaces, int _litter)
    {
        var data = new SerializedObject(_field);
        Assert.AreEqual(_letterId, _field.LetterId);
        Assert.AreEqual(_surfaces, data.FindProperty("surfaces").arraySize);
        Assert.AreEqual(_litter, data.FindProperty("litter").arraySize);
        Assert.AreEqual(_surfaces, _field.GetComponentsInChildren<DirtSurface>(true).Length);
        Assert.AreEqual(_litter, _field.GetComponentsInChildren<HandItem>(true).Count(_item => _item.Kind != HandItem.EKind.Cart && _item.Kind != HandItem.EKind.Crate));
        var pulls = data.FindProperty("pulls");
        CollectionAssert.AreEquivalent(_field.GetComponentsInChildren<PullAway>(true), Enumerable.Range(0, pulls.arraySize).Select(_i => pulls.GetArrayElementAtIndex(_i).objectReferenceValue));
    }

    [UnityTest]
    public IEnumerator AbandonKeepsLetterAndRestartsFieldWithoutRewards()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        var quest = QuestManager.Instance;
        var user = UserManager.Instance;
        var cycle = Object.FindAnyObjectByType<WorkCycle>();
        var menu = cycle.GetComponentInChildren<GamePauseMenu>(true);
        Button ButtonNamed(string _name) => menu.GetComponentsInChildren<Button>(true).Single(_button => _button.name == _name);
        Button abandon = ButtonNamed("abandon");
        Text label = abandon.GetComponentInChildren<Text>(true);
        Color activeLabel = label.color;
        Color activeFill = abandon.targetGraphic.color;
        Call(cycle, "OpenMenu");
        Assert.IsFalse(abandon.interactable);
        foreach (Graphic graphic in abandon.GetComponentsInChildren<Graphic>())
        {
            Assert.AreEqual(graphic.color.r, graphic.color.g);
            Assert.AreEqual(graphic.color.g, graphic.color.b);
        }
        abandon.onClick.Invoke();
        Assert.IsFalse(ButtonNamed("confirm").gameObject.activeInHierarchy);
        ButtonNamed("resume").onClick.Invoke();
        int rows = StoreManager.Instance.Ledger.Count(_row => _row.Seq == 1);
        int silver = BaseSilver(user);
        double xp = user.GetEXP();
        Assert.IsTrue(quest.Accept("13").Ok);
        yield return WaitFor(EQuestPhase.Working);
        var music = cycle.GetComponent<AudioSource>();
        Assert.IsTrue(music.loop);
        Assert.AreEqual("Field13", music.clip.name);
        Assert.AreEqual(PlayerPrefs.GetInt("Lobby.Music", 55) / 100f, music.volume, 0.001f);
        var field = Object.FindAnyObjectByType<QuestField>();
        yield return Collect(field.GetComponentsInChildren<HandItem>().First());
        Mop(field.GetComponentsInChildren<FloorDirt>().First(), 1f);
        Assert.AreEqual(14, Call(field, "get_Remaining"));
        Call(cycle, "OpenMenu");
        Assert.AreEqual(0f, Time.timeScale);
        Assert.IsTrue(abandon.interactable);
        Assert.AreEqual(activeLabel, label.color);
        Assert.AreEqual(activeFill, abandon.targetGraphic.color);
        abandon.onClick.Invoke();
        Assert.IsTrue(ButtonNamed("confirm").gameObject.activeInHierarchy);
        Assert.IsTrue(user.HasQuestLetter("13"));
        yield return null;
        Call(cycle, "HandleInput", false, true);
        Assert.IsTrue(ButtonNamed("resume").gameObject.activeInHierarchy);
        Call(cycle, "HandleInput", false, true);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.AreEqual(14, Call(field, "get_Remaining"));
        Assert.IsTrue(user.HasQuestLetter("13"));
        Call(cycle, "OpenMenu");
        ButtonNamed("abandon").onClick.Invoke();
        ButtonNamed("confirm").onClick.Invoke();
        yield return WaitFor(EQuestPhase.Board);
        Assert.IsNull(music.clip);
        Assert.IsTrue(field == null);
        Assert.IsNull(quest.Current);
        Assert.IsFalse(user.HasQuestLetter("13"));
        Assert.IsFalse(quest.IsCompleted("13"));
        Assert.AreEqual("13", Posted());
        Assert.AreEqual(0, BagCount());
        Assert.IsFalse(quest.Settle().Ok);
        Assert.AreEqual(rows, StoreManager.Instance.Ledger.Count(_row => _row.Seq == 1));
        Assert.AreEqual(silver, BaseSilver(user));
        Assert.AreEqual(xp, user.GetEXP());
        Assert.IsTrue(quest.Accept("13").Ok);
        yield return WaitFor(EQuestPhase.Working);
        Assert.AreEqual(16, Call(Object.FindAnyObjectByType<QuestField>(), "get_Remaining"));
        yield return new ExitPlayMode();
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
        int silver = BaseSilver(user);
        var experience = hud.Find("Reputation and experience/experience").GetComponent<Text>();
        var reputation = hud.Find("Reputation and experience/reputation").GetComponent<Text>();
        Assert.AreEqual("평판  " + user.GetReputation(), reputation.text);
        Assert.AreEqual("경험치  0", experience.text);
        // 복귀 직후의 기본 선택을 검사한다. 다음 Update에서는 시선이 닿은 종이가 선택된다.
        var returnSelection = ObserveReturnSelection(quest, cycle);
        Assert.AreEqual("13", ShownLetter());
        Assert.AreEqual("13", Posted(), "처음에는 마구간만 붙는다");
        Assert.IsFalse(quest.Accept("66").Ok);
        Assert.AreEqual("의뢰 대기 중", remaining.text);
        var pollution = hud.Find("Cleaning progress").GetComponent<CanvasGroup>();
        var count = hud.Find("Remaining").GetComponent<CanvasGroup>();
        Assert.AreEqual(0f, pollution.alpha);
        Assert.AreEqual(0f, count.alpha);
        Assert.IsEmpty(MapDebris(), "마을 지도에는 현장 오염을 그리지 않는다");

        Assert.IsFalse(quest.Accept("99").Ok, "현장이 없는 의뢰는 수락할 수 없다");
        Assert.IsFalse(quest.Settle().Ok);
        Assert.IsTrue(quest.Accept("13").Ok);
        var stable = CheckLoading(quest.Current);
        Assert.IsFalse(quest.Accept("13").Ok, "이동 중 반복 수락");
        Assert.IsFalse(player.enabled);
        yield return WaitFor(EQuestPhase.Working);
        Assert.IsTrue(player.enabled);
        Assert.AreEqual(1f, pollution.alpha);
        Assert.AreEqual(1f, count.alpha);
        Assert.IsTrue(map.activeInHierarchy);
        Assert.IsTrue(map.transform.Find("Plan 13").gameObject.activeInHierarchy);
        Assert.IsFalse(map.transform.Find("Village_Test-Plan").gameObject.activeSelf);
        Assert.Less(((RectTransform)map.transform.Find("Pin-Player")).anchoredPosition.magnitude, 140f);
        var field = Object.FindAnyObjectByType<QuestField>();
        Assert.Less(Vector3.Distance(player.transform.position, field.Entry.position), 0.5f);
        StringAssert.Contains("16 / 16", remaining.text);
        foreach (var item in field.GetComponentsInChildren<HandItem>())
        {
            yield return Collect(item);
        }
        Assert.IsTrue(hud.GetComponentsInChildren<Text>().Any(_text => _text.text == "남문 마구간"));
        Assert.IsFalse(hud.GetComponentsInChildren<Text>().Any(_text => _text.text == "의뢰 현장"));
        var title = map.transform.Find("Field name").GetComponent<Text>();
        Assert.AreEqual("남문 마구간", title.text);
        Assert.GreaterOrEqual(title.rectTransform.anchoredPosition.y, title.rectTransform.rect.height / 2f);

        var dirt = field.GetComponentsInChildren<FloorDirt>();
        Assert.AreEqual(6, dirt.Length);
        int drawn = MapDebris().Length;
        Assert.Greater(drawn, 0);
        for (int i = 0; i < 5; i++)
        {
            Mop(dirt[i], 1f);
        }
        Mop(dirt[5], 0.5f);
        Assert.Greater(MapDebris().Length, 0);
        Assert.Less(MapDebris().Length, drawn);
        Assert.AreEqual(EQuestPhase.Working, quest.Phase);
        Assert.IsFalse(quest.Settle().Ok, "남은 오염이 있으면 정산할 수 없다");
        Assert.AreEqual(silver, BaseSilver(user));
        Mop(dirt[5], 0.5f);
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Assert.IsEmpty(MapDebris());
        Assert.IsTrue(cycle.transform.Find("Finish prompt").gameObject.activeSelf);

        Assert.AreEqual("경험치  0", experience.text);
        int rows = StoreManager.Instance.Ledger.Count(_row => _row.Seq == 1);
        Call(cycle, "Finish");
        Call(cycle, "Finish");
        Assert.IsFalse(quest.Settle().Ok);
        Assert.AreEqual(silver + 15, BaseSilver(user));
        Assert.AreEqual(rows + 1, StoreManager.Instance.Ledger.Count(_row => _row.Seq == 1));
        Assert.AreEqual("경험치  0", experience.text);
        yield return WaitForRewardDisplay();
        Assert.AreEqual(10, user.GetEXP());
        Assert.AreEqual("경험치  10", experience.text);
        Assert.AreEqual(EQuestPhase.Result, quest.Phase);
        Assert.IsFalse(cycle.transform.Find("Finish prompt").gameObject.activeSelf);
        Assert.IsTrue(cycle.transform.Find("Result").gameObject.activeSelf);
        Assert.IsFalse(player.enabled);

        Equip("Mop");
        Call(cycle, "HandleInput", false, true);
        yield return WaitFor(EQuestPhase.Board);
        Assert.IsTrue(IsBareHanded(), "대걸레를 넣고 맨손으로 돌아온다");
        Assert.IsTrue(player.enabled);
        Assert.IsTrue(map.activeSelf);
        Assert.IsTrue(map.transform.Find("Village_Test-Plan").gameObject.activeSelf);
        Assert.IsFalse(map.transform.Find("Plan 13").gameObject.activeSelf);
        Assert.IsTrue(field == null);
        Assert.Less(Vector3.Distance(player.transform.position, new Vector3(35f, 0f, 21.65f)), 0.5f);
        Assert.AreEqual("의뢰 대기 중", remaining.text);
        Assert.IsTrue(hud.GetComponentsInChildren<Text>().Any(_text => _text.text == "버들나루"));
        Assert.IsNull(quest.Current);
        Assert.AreEqual("03,66,16,19,21,18,22,64,32,04,65,07,40,09,12,11,59,53,05,06,23,24,25,26,27,28,29,30,31,44,46,47,48,52,08,33,34,35,70,71,36,37,38,56,57,39,58,60,41,42,67,68", Posted());
        Assert.IsFalse(quest.Accept("13").Ok, "모두 열리기 전 재수락");

        Assert.AreEqual("03", returnSelection());
        Assert.IsTrue(quest.Accept("03").Ok);
        var towerImage = CheckLoading(quest.Current);
        Assert.AreNotEqual(stable, towerImage);
        yield return WaitFor(EQuestPhase.Working);
        var tower = Object.FindAnyObjectByType<QuestField>();
        Assert.IsTrue(map.transform.Find("Plan 03").gameObject.activeInHierarchy);
        Assert.AreEqual("03", tower.LetterId);
        Assert.Less(Vector3.Distance(player.transform.position, tower.Entry.position), 0.5f);
        StringAssert.Contains("16 / 16", remaining.text);
        var feathers = tower.GetComponentsInChildren<HandItem>();
        var droppings = tower.GetComponentsInChildren<FloorDirt>();
        Clean(droppings[0], "Mop", 1f);
        StringAssert.Contains("16 / 16", remaining.text);
        foreach (var dropping in droppings)
        {
            Clean(dropping, "Brush", 1f);
        }
        StringAssert.Contains("10 / 16", remaining.text);
        Assert.AreEqual(feathers.Length * 8, MapDebris().Length, "남은 깃털만 테두리와 함께 그린다");
        Assert.AreEqual(EQuestPhase.Working, quest.Phase);
        foreach (var feather in feathers)
        {
            Assert.AreEqual(EQuestPhase.Working, quest.Phase);
            yield return Collect(feather);
        }
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Assert.IsEmpty(MapDebris());
        Assert.AreEqual("오염 제거 완료", remaining.text);
        Call(cycle, "Finish");
        Assert.AreEqual(0f, pollution.alpha);
        Assert.AreEqual(0f, count.alpha);
        Assert.AreEqual(silver + 15 + 22, BaseSilver(user));
        Equip("Broom");
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);
        Assert.IsTrue(IsBareHanded(), "빗자루를 넣고 맨손으로 돌아온다");
        Assert.AreEqual("의뢰 대기 중", remaining.text);
        Assert.AreEqual(0, BagCount(), "종탑의 깃털을 다음 현장에 가져가지 않는다");

        Assert.AreEqual("13,03,66,16,19,21,18,22,64,32,04,65,07,40,09,12,11,59,53,05,06,23,24,25,26,27,28,29,30,31,44,46,47,48,52,08,33,34,35,70,71,36,37,38,56,57,39,58,60,41,42,67,68", Posted());
        Assert.AreEqual("66", returnSelection());
        Assert.IsTrue(quest.Accept("66").Ok);
        var bakeryImage = CheckLoading(quest.Current);
        Assert.AreNotEqual(towerImage, bakeryImage);
        Assert.AreNotEqual(stable, bakeryImage);
        yield return WaitFor(EQuestPhase.Working);
        Assert.AreEqual("Field66", cycle.GetComponent<AudioSource>().clip.name);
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
        Assert.IsNotEmpty(MapDebris(), "창문 얼룩이 남아 있다");
        foreach (var pane in bakery.GetComponentsInChildren<WindowDirt>())
        {
            Assert.AreEqual(EQuestPhase.Working, quest.Phase);
            Call(pane, "Wipe", Vector2.zero, Vector2.zero, 10f);
        }
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Assert.IsEmpty(MapDebris());
        Call(cycle, "Finish");
        Assert.AreEqual(silver + 15 + 22 + 32, BaseSilver(user));
        Assert.IsTrue(cycle.GetComponentsInChildren<Text>().Any(_text => _text.text == "바닥의 밀가루 먼지 쓸기 외 4건"));
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);
        Assert.IsNull(cycle.GetComponent<AudioSource>().clip);
        yield return null;
        Assert.AreEqual(0, BundleCount(), "들고 있던 보따리는 마을로 가져오지 않는다");
        Assert.IsTrue(IsBareHanded());
        Assert.AreEqual(0, BagCount());
        Assert.AreEqual("13,03,66,16,19,21,18,22,64,32,04,65,07,40,09,12,11,59,53,05,06,23,24,25,26,27,28,29,30,31,44,46,47,48,52,08,33,34,35,70,71,36,37,38,56,57,39,58,60,41,42,67,68", Posted());
        Assert.IsFalse(quest.Accept("99").Ok);

        // 필경소의 잉크는 작은 천으로만 닦인다
        silver = BaseSilver(user);
        Assert.IsTrue(quest.Accept("16").Ok);
        var scriptoriumImage = CheckLoading(quest.Current);
        Assert.AreNotEqual(bakeryImage, scriptoriumImage);
        yield return WaitFor(EQuestPhase.Working);
        var scriptorium = Object.FindAnyObjectByType<QuestField>();
        Assert.IsTrue(map.transform.Find("Plan 16").gameObject.activeInHierarchy);
        Assert.Less(Vector3.Distance(player.transform.position, scriptorium.Entry.position), 0.5f);
        StringAssert.Contains("20 / 20", remaining.text);
        foreach (var item in scriptorium.GetComponentsInChildren<HandItem>())
        {
            yield return Collect(item);
        }
        foreach (var spill in scriptorium.GetComponentsInChildren<FloorDirt>())
        {
            Clean(spill, "Mop", 1f);
            Assert.AreEqual(EQuestPhase.Working, quest.Phase);
            Clean(spill, "Cloth", 1f);
        }
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Call(cycle, "Finish");
        Assert.AreEqual(silver + 18, BaseSilver(user));
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);

        // 방앗간의 밀가루는 마른 빗자루로만 쓸린다
        silver = BaseSilver(user);
        Assert.IsTrue(quest.Accept("19").Ok);
        var millImage = CheckLoading(quest.Current);
        Assert.AreNotEqual(scriptoriumImage, millImage);
        yield return WaitFor(EQuestPhase.Working);
        var mill = Object.FindAnyObjectByType<QuestField>();
        Assert.IsTrue(map.transform.Find("Plan 19").gameObject.activeInHierarchy);
        Assert.Less(Vector3.Distance(player.transform.position, mill.Entry.position), 0.5f);
        StringAssert.Contains("21 / 21", remaining.text);
        foreach (var item in mill.GetComponentsInChildren<HandItem>())
        {
            yield return Collect(item);
        }
        foreach (var flour in mill.GetComponentsInChildren<FloorDirt>())
        {
            Clean(flour, "Mop", 1f);
            Assert.AreEqual(EQuestPhase.Working, quest.Phase);
            Clean(flour, "Broom", 1f);
        }
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Call(cycle, "Finish");
        Assert.AreEqual(silver + 16, BaseSilver(user));
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);

        // 요람의 톱밥은 작은 솔로만 털린다
        silver = BaseSilver(user);
        Assert.IsTrue(quest.Accept("21").Ok);
        var carpentryImage = CheckLoading(quest.Current);
        Assert.AreNotEqual(millImage, carpentryImage);
        yield return WaitFor(EQuestPhase.Working);
        var shop = Object.FindAnyObjectByType<QuestField>();
        Assert.IsTrue(map.transform.Find("Plan 21").gameObject.activeInHierarchy);
        Assert.Less(Vector3.Distance(player.transform.position, shop.Entry.position), 0.5f);
        StringAssert.Contains("24 / 24", remaining.text);
        foreach (var item in shop.GetComponentsInChildren<HandItem>())
        {
            yield return Collect(item);
        }
        Assert.IsNotEmpty(MapDebris(), "톱밥이 지도에 보인다");
        foreach (var sawdust in shop.GetComponentsInChildren<FloorDirt>())
        {
            Clean(sawdust, "Broom", 1f);
            Assert.AreEqual(EQuestPhase.Working, quest.Phase);
            Clean(sawdust, "Brush", 1f);
        }
        Assert.AreEqual(EQuestPhase.Working, quest.Phase, "창문이 남아 있다");
        foreach (var pane in shop.GetComponentsInChildren<WindowDirt>())
        {
            Call(pane, "Wipe", Vector2.zero, Vector2.zero, 10f);
        }
        Assert.IsEmpty(MapDebris());
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Call(cycle, "Finish");
        Assert.AreEqual(silver + 18, BaseSilver(user));
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);

        // 네 가판대와 다리의 오염은 저마다 맞는 도구로만 닦인다. 노을 하늘은 현장에 있는 동안만 켜진다
        silver = BaseSilver(user);
        Material villageSky = RenderSettings.skybox;
        Light villageSun = Object.FindObjectsByType<Light>().Single(_light => _light.type == LightType.Directional);
        Assert.IsFalse(RenderSettings.fog);
        Assert.IsTrue(quest.Accept("18").Ok);
        var quayImage = CheckLoading(quest.Current);
        Assert.AreNotEqual(carpentryImage, quayImage);
        yield return WaitFor(EQuestPhase.Working);
        var quay = Object.FindAnyObjectByType<QuestField>();
        Assert.IsTrue(map.transform.Find("Plan 18").gameObject.activeInHierarchy);
        Assert.Less(Vector3.Distance(player.transform.position, quay.Entry.position), 0.5f);
        StringAssert.Contains("39 / 39", remaining.text);
        foreach (var item in quay.GetComponentsInChildren<HandItem>())
        {
            yield return Collect(item);
        }
        Assert.AreNotEqual(villageSky, RenderSettings.skybox);
        Assert.IsTrue(RenderSettings.fog);
        Assert.IsFalse(villageSun.enabled);
        Assert.IsNotEmpty(MapDebris(), "오염이 지도에 보인다");
        foreach (var stain in quay.GetComponentsInChildren<FloorDirt>())
        {
            string quayTool = typeof(FloorDirt).GetProperty("RequiredTool", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(stain).ToString();
            Clean(stain, quayTool == "Mop" ? "Brush" : "Mop", 1f);
            Assert.AreEqual(EQuestPhase.Working, quest.Phase);
            Clean(stain, quayTool, 1f);
        }
        Assert.IsEmpty(MapDebris());
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Call(cycle, "Finish");
        Assert.AreEqual(silver + 25, BaseSilver(user));
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);
        yield return null;
        Assert.AreEqual(villageSky, RenderSettings.skybox);
        Assert.IsFalse(RenderSettings.fog);
        Assert.IsTrue(villageSun.enabled);

        // 망루는 플레이어가 있는 층의 도면과 오염만 지도에 나온다. 층마다 치우고 마지막에 등잔을 닦는다
        silver = BaseSilver(user);
        Assert.IsTrue(quest.Accept("22").Ok);
        var watchtowerImage = CheckLoading(quest.Current);
        Assert.AreNotEqual(quayImage, watchtowerImage);
        yield return WaitFor(EQuestPhase.Working);
        var watchtower = Object.FindAnyObjectByType<QuestField>();
        Transform watchPlan = map.transform.Find("Plan 22");
        Assert.IsTrue(watchPlan.gameObject.activeInHierarchy);
        Assert.Less(Vector3.Distance(player.transform.position, watchtower.Entry.position), 0.5f);
        StringAssert.Contains("67 / 67", remaining.text);
        foreach (var item in watchtower.GetComponentsInChildren<HandItem>())
        {
            yield return Collect(item);
        }
        Assert.AreNotEqual(villageSky, RenderSettings.skybox);
        Assert.IsFalse(villageSun.enabled);
        Assert.IsTrue(watchPlan.Find("Floor 1").gameObject.activeSelf);
        Assert.IsFalse(watchPlan.Find("Floor 2").gameObject.activeSelf);
        foreach (var stain in watchtower.GetComponentsInChildren<FloorDirt>())
        {
            foreach (string tool in new[] { "Broom", "Mop", "Brush", "Cloth" })
            {
                Clean(stain, tool, 1f);
            }
        }
        Assert.AreEqual(EQuestPhase.Working, quest.Phase, "등잔이 남아 있다");
        foreach (var lamp in watchtower.GetComponentsInChildren<WindowDirt>())
        {
            Call(lamp, "Wipe", Vector2.zero, Vector2.zero, 10f);
        }
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Call(cycle, "Finish");
        Assert.AreEqual(silver + 20, BaseSilver(user));
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);
        yield return null;
        Assert.AreEqual(villageSky, RenderSettings.skybox);
        Assert.IsTrue(villageSun.enabled);

        // 완료한 의뢰를 다시 맡으면 현장이 처음 상태로 돌아오고 보상도 다시 나온다
        silver = BaseSilver(user);
        yield return Repeat("13", "16 / 16");
        Assert.AreEqual(silver + 15, BaseSilver(user));
        yield return Repeat("03", "16 / 16");
        Assert.AreEqual(silver + 15 + 22, BaseSilver(user));
        yield return Repeat("66", "28 / 28");
        var loadingImage = cycle.GetComponentInChildren<QuestLoadingView>(true).transform.Find("Location").GetComponent<RawImage>();
        Assert.AreNotEqual(bakeryImage, loadingImage.texture);
        yield return Repeat("66", "28 / 28");
        Assert.AreEqual(bakeryImage, loadingImage.texture);
        yield return Repeat("16", "20 / 20");
        Assert.AreNotEqual(scriptoriumImage, loadingImage.texture);
        yield return Repeat("19", "21 / 21");
        Assert.AreNotEqual(millImage, loadingImage.texture);
        yield return Repeat("21", "24 / 24");
        Assert.AreNotEqual(carpentryImage, loadingImage.texture);
        yield return Repeat("18", "39 / 39");
        Assert.AreNotEqual(quayImage, loadingImage.texture);
        yield return Repeat("22", "67 / 67");
        Assert.AreNotEqual(watchtowerImage, loadingImage.texture);
        yield return Repeat("64", "86 / 86");
        Assert.AreEqual("경험치  10", experience.text);
        yield return Repeat("32", "100 / 100");
        Assert.AreEqual(silver + 15 + 22 + 32 * 2 + 18 + 16 + 18 + 25 + 20 + 18 + 28, BaseSilver(user));
        Assert.AreEqual(2, user.GetReputation());
        Assert.AreEqual(30, user.GetEXP());
        Assert.AreEqual("평판  2", reputation.text);
        Assert.AreEqual("경험치  30", experience.text);
        Assert.AreEqual("13,03,66,16,19,21,18,22,64,32,04,65,07,40,09,12,11,59,53,05,06,23,24,25,26,27,28,29,30,31,44,46,47,48,52,08,33,34,35,70,71,36,37,38,56,57,39,58,60,41,42,67,68", Posted());
        yield return Repeat("13", "16 / 16");
        Assert.AreEqual("경험치  40", experience.text);
        StoreManager.Instance.StartNewGame();
        yield return WaitForRewardDisplay();
        Assert.AreEqual("평판  0", reputation.text);
        Assert.AreEqual("경험치  0", experience.text);
        Assert.AreEqual("13", Posted());
        yield return new ExitPlayMode();
    }

    // 대장간과 나무통 공방을 게시판에서 맡아 두 층을 모두 치우고 보상을 받아 돌아온다
    [UnityTest]
    public IEnumerator TwoFloorWorkshopsRunFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        var quest = QuestManager.Instance;
        var user = UserManager.Instance;
        var cycle = Object.FindAnyObjectByType<WorkCycle>();
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        var remaining = Object.FindAnyObjectByType<SurfaceProgressView>().transform.parent.Find("Remaining/Count").GetComponent<Text>();
        var map = Object.FindAnyObjectByType<MapDebrisView>().transform.parent;
        Material sky = RenderSettings.skybox;
        Assert.IsFalse(quest.Accept("04").Ok, "마구간 전에는 잠겨 있다");
        yield return Repeat("13", "16 / 16");
        foreach (var (id, count, reward) in new[] { ("04", 100, 28), ("65", 96, 26) })
        {
            int silver = BaseSilver(user);
            Assert.IsTrue(quest.Accept(id).Ok);
            Texture first = CheckLoading(quest.Current);
            yield return WaitFor(EQuestPhase.Working);
            var field = Object.FindAnyObjectByType<QuestField>();
            Assert.AreEqual(id, field.LetterId);
            Assert.Less(Vector3.Distance(player.transform.position, field.Entry.position), 0.5f);
            StringAssert.Contains($"{count} / {count}", remaining.text);
            Assert.AreEqual(new SerializedObject(field.GetComponent<FieldAtmosphere>()).FindProperty("sky").objectReferenceValue, RenderSettings.skybox, "현장에 지정한 하늘로 바뀐다");
            Transform plan = map.Find("Plan " + id);
            yield return null;
            Assert.IsTrue(plan.gameObject.activeInHierarchy);
            Assert.IsTrue(plan.Find("Floor 1").gameObject.activeSelf);
            Assert.IsFalse(plan.Find("Floor 2").gameObject.activeSelf);
            Assert.IsNotEmpty(MapDebris());
            // 위층으로 올라가면 도면과 표식이 2층으로 바뀐다
            player.enabled = false;
            MoveTo(player, field.Entry.position + Vector3.up * 4.4f, player.transform.rotation);
            yield return null;
            Assert.IsFalse(plan.Find("Floor 1").gameObject.activeSelf);
            Assert.IsTrue(plan.Find("Floor 2").gameObject.activeSelf);
            Assert.IsNotEmpty(MapDebris());
            MoveTo(player, field.Entry.position, player.transform.rotation);
            player.enabled = true;
            foreach (var item in field.GetComponentsInChildren<HandItem>())
            {
                Assert.AreEqual(EQuestPhase.Working, quest.Phase);
                yield return Collect(item);
            }
            foreach (var dirt in field.GetComponentsInChildren<FloorDirt>())
            {
                foreach (string tool in new[] { "Broom", "Mop", "Brush", "Cloth" })
                {
                    Clean(dirt, tool, 1f);
                }
            }
            Assert.AreEqual(EQuestPhase.Working, quest.Phase, "창문이 남아 있다");
            foreach (var pane in field.GetComponentsInChildren<WindowDirt>())
            {
                Call(pane, "Wipe", Vector2.zero, Vector2.zero, 10f);
            }
            Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
            Assert.IsEmpty(MapDebris());
            Call(cycle, "Finish");
            Assert.AreEqual(silver + reward, BaseSilver(user));
            Call(cycle, "CloseResult");
            yield return WaitFor(EQuestPhase.Board);
            yield return null;
            Assert.AreEqual(sky, RenderSettings.skybox);
            Assert.IsTrue(quest.Accept(id).Ok, "다시 맡을 수 있다");
            Assert.AreNotEqual(first, CheckLoading(quest.Current));
            yield return WaitFor(EQuestPhase.Working);
            StringAssert.Contains($"{count} / {count}", remaining.text);
            quest.ReportFieldClean();
            Call(cycle, "Finish");
            Call(cycle, "CloseResult");
            yield return WaitFor(EQuestPhase.Board);
            yield return null;
        }
        yield return new ExitPlayMode();
    }

    // 넓은 야외 현장인 기사 훈련장과 양봉장을 게시판에서 맡아 모두 치우고 보상을 받아 돌아온다
    [UnityTest]
    public IEnumerator WideYardsRunFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("07", "40");
        yield return RunFromBoardToReward("07", 100, 35);
        yield return RunFromBoardToReward("40", 100, 36);
        yield return new ExitPlayMode();
    }

    // 네 층인 항구 여관과, 천막과 꽃줄까지 걷어야 끝나는 왕궁 대광장
    [UnityTest]
    public IEnumerator InnAndPlazaRunFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("09", "12");
        yield return RunFromBoardToReward("09", 100, 32);
        yield return RunFromBoardToReward("12", 100, 60);
        yield return new ExitPlayMode();
    }

    // 구역이 가장 많은 성당 지하 납골당. 바닥 오염과 돌조각만으로 끝난다
    [UnityTest]
    public IEnumerator CryptRunsFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("11");
        yield return RunFromBoardToReward("11", 100, 45);
        yield return new ExitPlayMode();
    }

    // 시신 네 구를 수레 두 대에 두 구씩 실어야 끝나는 국경 요새
    [UnityTest]
    public IEnumerator BorderFortRunsFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("59");
        yield return RunFromBoardToReward("59", 60, 60);
        yield return new ExitPlayMode();
    }

    // 시신 세 구를 수레 세 대에 한 구씩 싣고 찢어진 깃발까지 걷어야 끝나는 왕궁 동쪽 성루
    [UnityTest]
    public IEnumerator EastRampartRunsFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("53");
        yield return RunFromBoardToReward("53", 52, 58);
        yield return new ExitPlayMode();
    }

    // 층을 오르면 도면과 표식이 그 층으로 바뀐다
    [UnityTest]
    public IEnumerator InnMapFollowsAllFourFloors()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return CheckFloors("09", 4, 4.4f);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator WindmillMapFollowsBothFloors()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return CheckFloors("41", 2, 4.2f);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator ShipyardMapFollowsGroundAndDeck()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return CheckFloors("42", 2, 3.6f);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator HostelMapFollowsBothFloors()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return CheckFloors("67", 2, 3.8f);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator WeighhouseMapFollowsBothFloors()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return CheckFloors("68", 2, 3.6f);
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckFloors(string _id, int _floors, float _height)
    {
        yield return FinishStable(_id);
        Assert.IsTrue(QuestManager.Instance.Accept(_id).Ok);
        yield return WaitFor(EQuestPhase.Working);
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        var entry = Object.FindAnyObjectByType<QuestField>().Entry;
        Transform plan = Object.FindAnyObjectByType<MapDebrisView>().transform.parent.Find("Plan " + _id);
        player.enabled = false;
        for (int floor = 0; floor < _floors; floor++)
        {
            MoveTo(player, entry.position + Vector3.up * (_height * floor), entry.rotation);
            yield return null;
            yield return null;
            for (int i = 0; i < _floors; i++)
            {
                Assert.AreEqual(i == floor, plan.Find("Floor " + (i + 1)).gameObject.activeSelf, $"{floor + 1}층에서 {i + 1}층 도면");
            }
            Assert.IsNotEmpty(MapDebris(), (floor + 1) + "층 오염");
        }
    }

    private static IEnumerator FinishStable(params string[] _locked)
    {
        foreach (string id in _locked)
        {
            Assert.IsFalse(QuestManager.Instance.Accept(id).Ok, "마구간 전에는 잠겨 있다");
        }
        yield return Repeat("13", "16 / 16");
    }

    // 빨래터부터 인형극 무대까지 2성 야외와 창고
    [UnityTest]
    public IEnumerator LaundryToPuppetStageRunFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("05", "06", "23", "24");
        yield return RunFromBoardToReward("05", 36, 26);
        yield return RunFromBoardToReward("06", 36, 30);
        yield return RunFromBoardToReward("23", 34, 24);
        yield return RunFromBoardToReward("24", 38, 25);
        yield return new ExitPlayMode();
    }

    // 목욕탕, 모자 가게, 꽃 좌판, 식료품실
    [UnityTest]
    public IEnumerator BathhouseToPantryRunFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("25", "26", "27", "28");
        yield return RunFromBoardToReward("25", 37, 26);
        yield return RunFromBoardToReward("26", 39, 23);
        yield return RunFromBoardToReward("27", 45, 24);
        yield return RunFromBoardToReward("28", 44, 28);
        yield return new ExitPlayMode();
    }

    // 과일 저장실, 궁수 연습장, 제지소
    [UnityTest]
    public IEnumerator FruitStoreToPaperMillRunFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("29", "30", "31");
        yield return RunFromBoardToReward("29", 36, 27);
        yield return RunFromBoardToReward("30", 41, 29);
        yield return RunFromBoardToReward("31", 36, 30);
        yield return new ExitPlayMode();
    }

    // 별 네 개 의뢰 다섯 곳. 선택 조경은 하지 않아도 끝난다
    [UnityTest]
    public IEnumerator FourStarFieldsRunFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("44", "46", "47", "48", "52");
        yield return RunFromBoardToReward("44", 32, 48);
        yield return RunFromBoardToReward("46", 62, 49);
        yield return RunFromBoardToReward("47", 26, 47);
        yield return RunFromBoardToReward("48", 34, 50);
        yield return RunFromBoardToReward("52", 38, 50);
        yield return new ExitPlayMode();
    }

    // 침실과 문장 공방, 압착장
    [UnityTest]
    public IEnumerator BedchamberToWinepressRunFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("08", "33", "34");
        yield return RunFromBoardToReward("08", 94, 38);
        yield return RunFromBoardToReward("33", 94, 34);
        yield return RunFromBoardToReward("34", 95, 36);
        yield return new ExitPlayMode();
    }

    // 소금 창고. 바닷물과 해초, 모래는 맨손으로 걷는다
    [UnityTest]
    public IEnumerator SalthouseRunsFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("36");
        yield return RunFromBoardToReward("36", 96, 38);
        yield return new ExitPlayMode();
    }

    // 봉화탑과 도공 작업장, 포목 시장. 선택 조경은 하지 않아도 끝난다
    [UnityTest]
    public IEnumerator BeaconToClothMarketRunFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("35", "70", "71");
        yield return RunFromBoardToReward("35", 93, 35);
        yield return RunFromBoardToReward("70", 36, 47);
        yield return RunFromBoardToReward("71", 45, 45);
        yield return new ExitPlayMode();
    }

    // 시합장 탈의막과 구휼소 부엌. 짚과 진흙, 보리는 맨손으로 뗀다
    [UnityTest]
    public IEnumerator PavilionAndKitchenRunFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("37", "38");
        // 심판석이 낮아, 손질대 위의 짚과 진흙이 1층 지도에서 빠지기 쉽다
        yield return RunFromBoardToReward("37", 89, 37);
        yield return RunFromBoardToReward("38", 79, 33);
        yield return new ExitPlayMode();
    }

    // 시계탑과 왕궁 조리실. 선택 조경은 하지 않아도 끝난다
    [UnityTest]
    public IEnumerator ClockTowerAndRoyalKitchenRunFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("56", "57");
        yield return RunFromBoardToReward("56", 46, 57);
        yield return RunFromBoardToReward("57", 47, 53);
        yield return new ExitPlayMode();
    }

    // 천장화 작업장. 망토의 가루와 굳은 석고는 맨손으로 뗀다
    [UnityTest]
    public IEnumerator CeilingWorkshopRunsFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("39");
        yield return RunFromBoardToReward("39", 99, 39);
        yield return new ExitPlayMode();
    }

    // 약초 헛간과 등대. 선택 조경은 하지 않아도 끝난다
    [UnityTest]
    public IEnumerator HerbBarnAndLighthouseRunFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("58", "60");
        yield return RunFromBoardToReward("58", 57, 59);
        yield return RunFromBoardToReward("60", 48, 58);
        yield return new ExitPlayMode();
    }

    // 풍차 기계실. 톱니에 감긴 노끈은 맨손으로 푼다
    [UnityTest]
    public IEnumerator WindmillRunsFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("41");
        yield return RunFromBoardToReward("41", 99, 40);
        yield return new ExitPlayMode();
    }

    // 강어귀 조선소. 밧줄에 붙은 송진은 맨손으로 뗀다
    [UnityTest]
    public IEnumerator ShipyardRunsFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("42");
        yield return RunFromBoardToReward("42", 99, 38);
        yield return new ExitPlayMode();
    }

    // 남쪽 순례자 숙소. 받침통의 흙물은 맨손으로 비운다
    [UnityTest]
    public IEnumerator HostelRunsFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("67");
        yield return RunFromBoardToReward("67", 99, 36);
        yield return new ExitPlayMode();
    }

    // 부두 계량소. 저울판 아래의 양털은 맨손으로 뗀다
    [UnityTest]
    public IEnumerator WeighhouseRunsFromBoardToReward()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("68");
        yield return RunFromBoardToReward("68", 99, 39);
        yield return new ExitPlayMode();
    }

    // 접시처럼 옮기는 물건을 든 채 현장을 떠나도 집까지 따라오지 않는다
    [UnityTest]
    public IEnumerator CarriedCrateStaysInTheField()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        yield return FinishStable("08", "35");
        foreach (string id in new[] { "08", "35" })
        {
            var quest = QuestManager.Instance;
            var hands = Object.FindAnyObjectByType<PlayerHands>();
            var cycle = Object.FindAnyObjectByType<WorkCycle>();
            Assert.IsTrue(quest.Accept(id).Ok);
            yield return WaitFor(EQuestPhase.Working);
            HandItem crate = Object.FindAnyObjectByType<QuestField>().GetComponentsInChildren<HandItem>().Single(_item => _item.Kind == HandItem.EKind.Crate);
            Call(hands, "PickUp", crate);
            Assert.IsNull(crate.transform.parent, "드는 동안에는 현장 밖에 있다");
            quest.ReportFieldClean();
            Call(cycle, "Finish");
            Call(cycle, "CloseResult");
            yield return WaitFor(EQuestPhase.Board);
            yield return null;
            Assert.IsTrue(crate == null, id + ": 들고 있던 물건이 현장과 함께 치워진다");
            Assert.IsTrue(IsBareHanded());
        }
        yield return new ExitPlayMode();
    }

    private static IEnumerator RunFromBoardToReward(string _id, int _count, int _reward)
    {
        var quest = QuestManager.Instance;
        var user = UserManager.Instance;
        var cycle = Object.FindAnyObjectByType<WorkCycle>();
        var music = cycle.GetComponent<AudioSource>();
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        var remaining = Object.FindAnyObjectByType<SurfaceProgressView>().transform.parent.Find("Remaining/Count").GetComponent<Text>();
        var map = Object.FindAnyObjectByType<MapDebrisView>().transform.parent;
        Material sky = RenderSettings.skybox;
        Light sun = Object.FindObjectsByType<Light>().Single(_light => _light.type == LightType.Directional);
        int silver = BaseSilver(user);
        Assert.IsTrue(quest.Accept(_id).Ok);
        Texture first = CheckLoading(quest.Current);
        yield return WaitFor(EQuestPhase.Working);
        Assert.IsTrue(music.isActiveAndEnabled && music.loop, _id);
        Assert.IsNotNull(music.clip, _id);
        Assert.AreEqual("Field" + _id, music.clip.name, _id);
        string firstClipName = music.clip.name;
        var field = Object.FindAnyObjectByType<QuestField>();
        Assert.AreEqual(_id, field.LetterId);
        Assert.Less(Vector3.Distance(player.transform.position, field.Entry.position), 0.5f);
        StringAssert.Contains($"{_count} / {_count}", remaining.text);
        Assert.AreEqual(new SerializedObject(field.GetComponent<FieldAtmosphere>()).FindProperty("sky").objectReferenceValue, RenderSettings.skybox, "현장에 지정한 하늘로 바뀐다");
        Assert.IsFalse(sun.enabled, "마을 햇빛과 현장 햇빛이 겹치지 않는다");
        yield return null;
        Assert.IsTrue(map.Find("Plan " + _id).gameObject.activeInHierarchy);
        Assert.Less(((RectTransform)map.Find("Pin-Player")).anchoredPosition.magnitude, 140f);
        Assert.IsNotEmpty(MapDebris());
        foreach (var item in field.GetComponentsInChildren<HandItem>().Where(_item => _item.Kind == HandItem.EKind.Litter))
        {
            Assert.AreEqual(EQuestPhase.Working, quest.Phase);
            yield return Collect(item);
            HandItem cart = field.GetComponentsInChildren<HandItem>().FirstOrDefault(_item => _item.Kind == HandItem.EKind.Cart);
            if (cart != null && (bool)Call(Object.FindAnyObjectByType<PlayerHands>(), "get_CarryingBundle"))
            {
                DeliverSack(Object.FindAnyObjectByType<PlayerHands>(), cart);
            }
        }
        DeliverBodies(field, _count, remaining);
        foreach (var dirt in field.GetComponentsInChildren<FloorDirt>())
        {
            foreach (string tool in new[] { "Broom", "Mop", "Brush", "Cloth" })
            {
                Clean(dirt, tool, 1f);
            }
        }
        bool moreWork = field.GetComponentInChildren<WindowDirt>() || field.GetComponentInChildren<PullAway>();
        Assert.AreEqual(moreWork ? EQuestPhase.Working : EQuestPhase.Ready, quest.Phase, "창문이나 천막이 남은 현장은 아직 끝나지 않는다");
        foreach (var pane in field.GetComponentsInChildren<WindowDirt>())
        {
            Call(pane, "Wipe", Vector2.zero, Vector2.zero, 10f);
        }
        foreach (var pull in field.GetComponentsInChildren<PullAway>())
        {
            Assert.AreEqual(EQuestPhase.Working, quest.Phase, "걷을 천막이나 꽃줄이 남아 있다");
            // 지도는 서 있는 층만 그리므로 위층 물건은 그 높이에 올라가서 확인한다
            if (pull.transform.position.y - player.transform.position.y > UpperFloor)
            {
                player.enabled = false;
                MoveTo(player, new Vector3(player.transform.position.x, pull.transform.position.y, player.transform.position.z), player.transform.rotation);
                yield return null;
                yield return null;
            }
            else if (player.transform.position.y - pull.transform.position.y > 1f)
            {
                // 돛대 줄에서 갑판으로 내려올 때처럼 위층에 남은 물건이면 땅까지 내려가지 않는다
                bool isUpstairs = pull.transform.position.y - field.Entry.position.y > UpperFloor;
                Vector3 spot = isUpstairs ? new Vector3(player.transform.position.x, pull.transform.position.y, player.transform.position.z) : field.Entry.position;
                MoveTo(player, spot, isUpstairs ? player.transform.rotation : field.Entry.rotation);
                yield return null;
                yield return null;
            }
            Assert.IsNotEmpty(MapDebris(), "남은 천막과 꽃줄을 지도에 그린다");
            Call(pull, "Pull", 100f);
        }
        player.enabled = true;
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase);
        Assert.IsEmpty(MapDebris());
        Call(cycle, "Finish");
        Assert.AreEqual(silver + _reward, BaseSilver(user));
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);
        Assert.IsFalse(music.isPlaying, _id);
        Assert.IsNull(music.clip, _id);
        yield return null;
        Assert.AreEqual(sky, RenderSettings.skybox);
        Assert.IsTrue(sun.enabled);
        Assert.IsFalse(map.Find("Plan " + _id).gameObject.activeSelf);
        Assert.AreEqual(0, BundleCount());
        Assert.AreEqual(0, BagCount());
        Assert.IsTrue(quest.Accept(_id).Ok, "다시 맡을 수 있다");
        Assert.AreNotEqual(first, CheckLoading(quest.Current));
        yield return WaitFor(EQuestPhase.Working);
        Assert.AreEqual(firstClipName, music.clip?.name, _id);
        StringAssert.Contains($"{_count} / {_count}", remaining.text);
        quest.ReportFieldClean();
        Call(cycle, "Finish");
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);
        Assert.IsFalse(music.isPlaying, _id);
        Assert.IsNull(music.clip, _id);
        yield return null;
    }

    // 집에서 일어나 집 게시판으로 의뢰를 맡고, 끝낼 때마다 집으로 돌아온다
    // 이동과 정산은 실제 흐름을 거치고 긴 청소 입력만 대상별 완료 호출로 단축한다.
    private static IEnumerator PressMenuKey(Keyboard _keyboard, Key _key)
    {
        InputSystem.QueueStateEvent(_keyboard, new KeyboardState(_key));
        for (int i = 0; i < 5; i++)
        {
            yield return null;
        }
        InputSystem.QueueStateEvent(_keyboard, new KeyboardState());
        yield return null;
        yield return null;
    }

    [UnityTest]
    public IEnumerator MovePauseSettingsAndResume()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        var menu = Object.FindAnyObjectByType<WorkCycle>().GetComponentInChildren<GamePauseMenu>(true);
        var panel = (GameObject)new SerializedObject(menu).FindProperty("settings").objectReferenceValue;
        var input = InputSystem.settings;
        var behavior = input.editorInputBehaviorInPlayMode;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        float timeScale = Time.timeScale;
        try
        {
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Assert.IsTrue(Application.isFocused);
            Cursor.lockState = CursorLockMode.Locked;
            yield return null;
            Vector3 start = player.transform.position;
            yield return PressMenuKey(keyboard, Key.S);
            Vector3 offset = player.transform.position - start;
            offset.y = 0f;
            Assert.Greater(offset.magnitude, 0.01f, "후진");
            yield return PressMenuKey(keyboard, Key.Escape);
            Assert.IsTrue(menu.gameObject.activeInHierarchy, "일시정지");
            Assert.AreEqual(0f, Time.timeScale);
            yield return PressMenuKey(keyboard, Key.DownArrow);
            yield return PressMenuKey(keyboard, Key.Enter);
            Assert.IsTrue(panel.activeInHierarchy, "키보드 설정 진입");
            yield return PressMenuKey(keyboard, Key.Escape);
            Assert.IsFalse(panel.activeInHierarchy);
            Assert.IsTrue(menu.gameObject.activeInHierarchy);
            yield return PressMenuKey(keyboard, Key.Escape);
            Assert.IsFalse(menu.gameObject.activeInHierarchy);
            Assert.AreEqual(timeScale, Time.timeScale);
            Assert.IsTrue(player.enabled);
        }
        finally
        {
            input.editorInputBehaviorInPlayMode = behavior;
            InputSystem.RemoveDevice(keyboard);
            Time.timeScale = timeScale;
        }
        yield return new ExitPlayMode();
    }

    // 현장에서 귀중품을 하나씩 바라보고 줍는 동안 집으로 돌아가지 않는다
    [UnityTest]
    public IEnumerator PickingEveryFindStaysInTheField()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        QuestManager quest = QuestManager.Instance;
        WorkCycle cycle = Object.FindAnyObjectByType<WorkCycle>();
        FirstPersonPlayer player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        PlayerHands hands = player.GetComponentInChildren<PlayerHands>();
        Assert.IsTrue(quest.Accept(quest.BoardLetters()[0].Id).Ok);
        var type = typeof(QuestManager).Assembly.GetType("QuestValuables");
        object finds = null;
        for (int seed = 0; finds == null || (int)Call(finds, "get_Count") != 2; seed++)
        {
            finds = System.Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic, null, new object[] { 5, seed }, null);
        }
        typeof(QuestManager).GetProperty("Finds", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(quest, finds);
        yield return WaitFor(EQuestPhase.Working);
        QuestField field = Object.FindObjectsByType<QuestField>().Single();
        Transform eyes = hands.transform;
        ValuableSpot[] spots = Field<ValuableSpot[]>(field, "valuables");
        int[] slots = Field<int[]>(finds, "slots");
        int dirt = (int)Call(field, "get_Remaining");
        Assert.AreEqual(2, Call(finds, "get_Waiting"), "청소하지 않아도 처음부터 놓여 있다");
        // 안내 칸보다 긴 문구는 뒤가 잘려 보이지 않는다
        Text prompt = Field<Text>(cycle, "finishLabel");
        foreach (string message in new[] { "get_Choice" })
        {
            string content = (string)Call(finds, message);
            var generator = new TextGenerator();
            generator.Populate(content, prompt.GetGenerationSettings(prompt.rectTransform.rect.size));
            Assert.GreaterOrEqual(generator.characterCountVisible, content.Length, content);
        }
        player.enabled = false;
        player.GetComponent<CharacterController>().enabled = false;
        for (int i = 0; i < slots.Length; i++)
        {
            Renderer model = spots[slots[i]].GetComponentsInChildren<Renderer>().Single();
            Vector3 way = Enumerable.Range(0, 200).Select(_try => Quaternion.Euler(-20f - _try % 7 * 10f, _try * 37f, 0f) * Vector3.forward).First(_way => !Physics.Linecast(model.bounds.center + _way, model.bounds.center, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));
            eyes.SetPositionAndRotation(model.bounds.center + way, Quaternion.LookRotation(-way));
            yield return null;
            StringAssert.Contains("줍기", (string)Call(hands, "get_FindHint"));
            eyes.rotation = Quaternion.LookRotation(way);
            yield return null;
            Assert.IsNull(Call(hands, "get_FindHint"), "바라보지 않으면 줍지 않는다");
            Assert.IsNull(Call(cycle, "PickAimedFind"));
            eyes.rotation = Quaternion.LookRotation(-way);
            yield return null;
            // 손으로 집어 품에 넣는 동안 도구는 내려가고, 끝나면 물건이 사라지고 도구가 돌아온다
            var grab = Field<object>(hands, "grab");
            Transform tool = Field<Transform>(hands, "handRoot");
            Call(grab, "Begin", Call(cycle, "PickAimedFind"), eyes);
            Assert.AreEqual(i + 1, InventoryManager.Instance.Used, "동작이 끝나기 전에 저장된다");
            float lowest = 0f;
            float until = Time.realtimeSinceStartup + 5f;
            while ((bool)Call(grab, "get_Busy") && Time.realtimeSinceStartup < until)
            {
                lowest = Mathf.Min(lowest, tool.localPosition.y);
                yield return null;
            }
            Assert.IsFalse((bool)Call(grab, "get_Busy"));
            Assert.Less(lowest, -0.3f);
            Assert.AreEqual(Vector3.zero, tool.localPosition);
            Assert.IsTrue(model == null, "주운 물건은 사라진다");
            Assert.AreEqual(EQuestPhase.Working, quest.Phase);
            Assert.AreEqual(dirt, Call(field, "get_Remaining"));
            Assert.IsTrue(field != null && field.isActiveAndEnabled, "현장에 남아 있다");
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator EveryFieldReturnsToBoardAndPaysOnce()
    {
        EditorSceneManager.OpenScene(TestScene);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        QuestManager quest = QuestManager.Instance;
        UserManager user = UserManager.Instance;
        WorkCycle cycle = Object.FindAnyObjectByType<WorkCycle>();
        FirstPersonPlayer player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        var order = quest.BoardLetters().Concat(quest.Letters).Distinct().Where(_letter => _letter.Licenses.Count == 0).ToArray();
        Assert.AreEqual(CleaningLetters, order.Length);
        foreach (QuestLetter letter in order)
        {
            int silver = user.Silver;
            Assert.IsTrue(quest.Accept(letter.Id).Ok, letter.Id);
            yield return WaitFor(EQuestPhase.Working);
            QuestField field = Object.FindObjectsByType<QuestField>().Single();
            Assert.AreEqual(letter.Id, field.LetterId);
            object finds = Call(quest, "get_Finds");
            int count = (int)Call(finds, "get_Count");
            Assert.AreEqual(count, Call(finds, "get_Waiting"), "처음부터 숨겨져 있다 " + letter.Id);
            foreach (FloorDirt spot in field.GetComponentsInChildren<FloorDirt>())
            {
                Call(spot, "Clean", Call(spot, "get_RequiredTool"), 1f);
            }
            foreach (WindowDirt pane in field.GetComponentsInChildren<WindowDirt>())
            {
                Call(pane, "Wipe", Vector2.zero, Vector2.zero, 10f);
            }
            HandItem[] items = field.GetComponentsInChildren<HandItem>();
            foreach (HandItem item in items)
            {
                if (item.Kind == HandItem.EKind.Litter)
                {
                    Call(item, "Collect");
                }
                else if (item.Kind == HandItem.EKind.Body)
                {
                    HandItem cart = items.First(_item => _item.Kind == HandItem.EKind.Cart && (bool)Call(_item, "CanReceive", item));
                    item.Hold(player.transform);
                    Assert.IsTrue((bool)Call(item, "TryDeliverTo", cart), letter.Id);
                }
            }
            foreach (PullAway pull in field.GetComponentsInChildren<PullAway>())
            {
                Call(pull, "Pull", 100f);
            }
            Assert.AreEqual(0, Call(field, "get_Remaining"), letter.Id);
            Assert.AreEqual(EQuestPhase.Ready, quest.Phase, letter.Id);
            Assert.AreEqual(count, Call(finds, "get_Waiting"), letter.Id);
            int used = InventoryManager.Instance.Used;
            for (int i = 0; i < count; i++)
            {
                Assert.IsTrue((bool)Call(StoreManager.Instance, "PickFind", i), letter.Id);
                Assert.AreEqual(EQuestPhase.Ready, quest.Phase, "주워도 의뢰가 끝나지 않는다");
            }
            string[] kept = ((System.Collections.Generic.IEnumerable<string>)Call(finds, "get_PickedIds")).ToArray();
            Assert.AreEqual(count, kept.Length, letter.Id);
            Call(cycle, "Finish");
            Assert.AreEqual(EQuestPhase.Result, quest.Phase, letter.Id);
            Assert.IsFalse(quest.Settle().Ok, letter.Id);
            Assert.AreEqual(silver + letter.RewardSilver, user.Silver, letter.Id);
            Assert.AreEqual(used + kept.Length, InventoryManager.Instance.Used, letter.Id);
            Call(cycle, "CloseResult");
            yield return WaitFor(EQuestPhase.Board);
            Assert.IsTrue(field == null && player.enabled && quest.IsCompleted(letter.Id), letter.Id);
            // 53곳을 도는 동안 가방이 차지 않도록 찾은 물건은 판다
            foreach (string item in kept)
            {
                Assert.IsTrue(StoreManager.Instance.Sell(item), letter.Id);
            }
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator HomeBoardRunsEachLetterAndReturnsHome()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        var music = Object.FindAnyObjectByType<WorkCycle>().GetComponent<AudioSource>();
        Assert.AreEqual("WillowFerryHome", music.clip.name);
        Assert.AreEqual(AudioClipLoadType.Streaming, music.clip.loadType);
        Assert.IsTrue(music.loop);
        var morning = Object.FindAnyObjectByType<FirstMorning>();
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        yield return WaitForMovement(player);
        Assert.IsTrue(player.enabled, "일어난 뒤 움직일 수 있다");
        MoveTo(player, player.transform.position + Vector3.right, player.transform.rotation);
        yield return null;
        yield return null;
        var mud = (FloorDirt)typeof(FirstMorning).GetField("mud", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(morning);
        Assert.IsEmpty(GameObject.Find("Home quest papers").GetComponentsInChildren<RectTransform>().Where(_rect => _rect.name.StartsWith("Letter ")), "바닥을 닦기 전에는 집 게시판이 비어 있다");
        Mop(mud, 1f);
        yield return null;
        yield return null;
        yield return null;

        var quest = QuestManager.Instance;
        var user = UserManager.Instance;
        var entrance = Object.FindAnyObjectByType<HomeEntrance>();
        Assert.IsNotNull(entrance, "청소를 마치면 집에서 HUD와 게시판이 켜진다");
        var data = new SerializedObject(entrance);
        var place = (Text)data.FindProperty("placeName").objectReferenceValue;
        var map = (GameObject)data.FindProperty("villageMap").objectReferenceValue;
        var home = (Transform)new SerializedObject(Object.FindAnyObjectByType<WorkCycle>()).FindProperty("boardReturn").objectReferenceValue;
        int silver = BaseSilver(user);
        Assert.AreEqual("WillowFerryHome", music.clip.name);
        Assert.AreEqual("내 집", place.text);
        Assert.IsFalse(map.activeSelf);

        MoveTo(player, home.position, home.rotation);
        Assert.AreEqual("13", VisiblePapers(), "처음에는 마구간만 보인다");
        TurnSheet();
        Assert.AreEqual("13", VisiblePapers(), "넘길 장이 없으면 그대로다");
        Assert.IsFalse(quest.Accept("16").Ok, "마구간 전에는 필경소가 잠겨 있다");
        Assert.IsTrue(AcceptByAiming("13"));
        yield return FinishField(6);
        Assert.IsFalse(morning.enabled, "정식 의뢰를 맡으면 첫 아침 안내가 끝난다");
        Assert.AreEqual(silver + 15, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Assert.AreEqual("WillowFerryHome", music.clip.name);
        Assert.AreEqual("내 집", place.text);

        Assert.AreEqual("03,04,16,18,19,21,22,32,64,65,66", VisiblePapers(), "마구간을 끝내면 현장이 연결된 의뢰서만 보인다");
        TurnSheet();
        Assert.AreEqual("05,06,07,09,11,12,23,24,25,40,53,59", VisiblePapers(), "R을 누르면 다음 장이 보인다");
        TurnSheet();
        Assert.AreEqual("08,26,27,28,29,30,31,44,46,47,48,52", VisiblePapers(), "셋째 장이 이어진다");
        TurnSheet();
        Assert.AreEqual("33,34,35,36,37,38,39,56,57,58,70,71", VisiblePapers(), "넷째 장까지 넘어간다");
        TurnSheet();
        Assert.AreEqual("41,42,44G,47G,48G,56G,57G,60,67,68,70G,71G", VisiblePapers(), "다섯째 장까지 넘어간다");
        TurnSheet();
        Assert.AreEqual("58G,60G", VisiblePapers(), "여섯째 장까지 넘어간다");
        TurnSheet();
        Assert.AreEqual("03,04,16,18,19,21,22,32,64,65,66", VisiblePapers(), "마지막 장 다음은 첫 장이다");
        Call(Object.FindAnyObjectByType<VillageInteractionView>(), "MoveSheet", -1);
        Assert.AreEqual("58G,60G", VisiblePapers(), "첫 장에서 이전 장은 마지막 장이다");
        TurnSheet();
        Assert.IsTrue(AcceptByAiming("16"), "마구간을 한 번만 끝내도 필경소를 수락한다");
        yield return FinishField(10);
        Assert.AreEqual(silver + 15 + 18, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");

        Assert.IsTrue(AcceptByAiming("19"), "집 게시판에서 물레방앗간을 수락한다");
        yield return FinishField(11);
        Assert.AreEqual(silver + 15 + 18 + 16, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");

        Assert.IsTrue(AcceptByAiming("21"), "집 게시판에서 목공소를 수락한다");
        yield return FinishField(12);
        Assert.AreEqual(silver + 15 + 18 + 16 + 18, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Material sky = RenderSettings.skybox;
        Assert.IsTrue(AcceptByAiming("18"), "집 게시판에서 생선 가판대를 수락한다");
        yield return FinishField(29);
        Assert.AreEqual(silver + 15 + 18 + 16 + 18 + 25, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Assert.AreEqual(sky, RenderSettings.skybox, "부두의 노을이 집까지 따라오지 않는다");
        Assert.IsTrue(AcceptByAiming("22"), "집 게시판에서 성벽 망루를 수락한다");
        yield return FinishField(54);
        Assert.AreEqual(silver + 15 + 18 + 16 + 18 + 25 + 20, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Assert.AreEqual(sky, RenderSettings.skybox, "망루의 달밤이 집까지 따라오지 않는다");
        Assert.IsTrue(AcceptByAiming("64"), "집 게시판에서 자수방을 수락한다");
        yield return FinishField(71);
        Assert.AreEqual(silver + 15 + 18 + 16 + 18 + 25 + 20 + 18, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Assert.AreEqual(sky, RenderSettings.skybox, "골목의 햇빛이 집까지 따라오지 않는다");
        Assert.IsTrue(AcceptByAiming("32"), "집 게시판에서 뱃사공 오두막을 수락한다");
        yield return FinishField(65);
        Assert.AreEqual(silver + 15 + 18 + 16 + 18 + 25 + 20 + 18 + 28, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Assert.AreEqual(sky, RenderSettings.skybox, "강가의 달밤이 집까지 따라오지 않는다");
        Assert.IsTrue(AcceptByAiming("04"), "집 게시판에서 대장간을 수락한다");
        yield return FinishField(64);
        Assert.AreEqual(silver + 15 + 18 + 16 + 18 + 25 + 20 + 18 + 28 + 28, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Assert.AreEqual(sky, RenderSettings.skybox, "대장간의 하늘이 집까지 따라오지 않는다");
        Assert.IsTrue(AcceptByAiming("65"), "집 게시판에서 나무통 공방을 수락한다");
        yield return FinishField(78);
        Assert.AreEqual(silver + 15 + 18 + 16 + 18 + 25 + 20 + 18 + 28 + 28 + 26, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Assert.AreEqual(sky, RenderSettings.skybox, "공방의 하늘이 집까지 따라오지 않는다");
        TurnSheet();
        Assert.IsTrue(AcceptByAiming("07"), "집 게시판에서 기사 훈련장을 수락한다");
        yield return FinishField(72);
        Assert.AreEqual(silver + 15 + 18 + 16 + 18 + 25 + 20 + 18 + 28 + 28 + 26 + 35, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Assert.AreEqual(sky, RenderSettings.skybox, "훈련장의 하늘이 집까지 따라오지 않는다");
        TurnSheet();
        Assert.IsTrue(AcceptByAiming("40"), "집 게시판에서 양봉장을 수락한다");
        yield return FinishField(68);
        Assert.AreEqual(silver + 15 + 18 + 16 + 18 + 25 + 20 + 18 + 28 + 28 + 26 + 35 + 36, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Assert.AreEqual(sky, RenderSettings.skybox, "양봉장의 하늘이 집까지 따라오지 않는다");
        silver = BaseSilver(user);
        TurnSheet();
        Assert.IsTrue(AcceptByAiming("09"), "집 게시판에서 항구 여관을 수락한다");
        yield return FinishField(65);
        Assert.AreEqual(silver + 32, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Assert.AreEqual(sky, RenderSettings.skybox, "항구의 하늘이 집까지 따라오지 않는다");
        TurnSheet();
        Assert.IsTrue(AcceptByAiming("12"), "집 게시판에서 왕궁 대광장을 수락한다");
        yield return FinishField(69);
        Assert.AreEqual(silver + 32 + 60, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Assert.AreEqual(sky, RenderSettings.skybox, "광장의 하늘이 집까지 따라오지 않는다");
        TurnSheet();
        Assert.IsTrue(AcceptByAiming("11"), "집 게시판에서 성당 지하 납골당을 수락한다");
        yield return FinishField(80);
        Assert.AreEqual(silver + 32 + 60 + 45, BaseSilver(user));
        Assert.Less(Vector3.Distance(player.transform.position, home.position), 0.5f, "집으로 돌아온다");
        Assert.AreEqual(sky, RenderSettings.skybox, "납골당의 어둠이 집까지 따라오지 않는다");
        Assert.AreEqual("03,04,13,16,18,19,21,22,32,64,65,66", VisiblePapers(), "현장이 없는 의뢰서는 끝까지 보이지 않는다");

        // 의뢰를 마치고 돌아와도 현관문은 이동 대상이 아니다.
        Transform door = GameObject.Find("Inside door").transform;
        Vector3 spot = door.position - door.forward * 1.5f;
        MoveTo(player, new Vector3(spot.x, player.transform.position.y, spot.z), door.rotation);
        player.GetComponentInChildren<Camera>().transform.LookAt(door.position);
        Assert.IsTrue((bool)Call(entrance, "IsAimingAt", door));
        Assert.IsNull(Call(entrance, "AimedExit"));
        Assert.AreEqual("내 집", place.text);
        Assert.IsFalse(map.activeSelf);

        // 상점 간판으로 상점 내부에 갔다가 문으로 돌아온다
        var shop = (GameObject)data.FindProperty("shop").objectReferenceValue;
        Assert.IsFalse(shop.activeSelf, "집에서는 상점 내부를 꺼 둔다");
        for (int visit = 0; visit < 2; visit++)
        {
            yield return UseDoor(entrance, player, "shopSign", "shopArrival");
            Assert.IsNull(music.clip);
            Assert.AreEqual("도구 상점", place.text);
            Assert.IsTrue(shop.activeInHierarchy);
            Assert.IsFalse(map.activeSelf);
            CheckShopGoods(player);
            yield return UseDoor(entrance, player, "shopDoor", "shopReturn");
            Assert.AreEqual("WillowFerryHome", music.clip.name);
            Assert.AreEqual("내 집", place.text);
            Assert.IsFalse(shop.activeSelf);
            Assert.IsFalse(map.activeSelf);
        }
        MoveTo(player, home.position, home.rotation);
        Assert.IsTrue(AcceptByAiming("13"), "상점에 다녀와도 집 게시판에서 의뢰를 맡는다");
        yield return new ExitPlayMode();
    }

    private static void TurnSheet()
    {
        Call(Object.FindAnyObjectByType<VillageInteractionView>(), "TurnSheet");
    }

    // 씬마다 켜진 의뢰 게시판은 하나뿐이다. Main은 집, 테스트 씬은 마을에 있다
    private static string VisiblePapers()
    {
        var boards = Object.FindObjectsByType<RectTransform>().Where(_rect => _rect.name.StartsWith("Letter "))
            .GroupBy(_rect => _rect.parent).Select(_board => string.Join(",", _board.Select(_rect => _rect.name.Substring(7)).OrderBy(_id => _id))).ToArray();
        Assert.AreEqual(1, boards.Length);
        return boards[0];
    }

    private static void MoveTo(FirstPersonPlayer _player, Vector3 _position, Quaternion _rotation)
    {
        var body = _player.GetComponent<CharacterController>();
        body.enabled = false;
        _player.transform.SetPositionAndRotation(_position, _rotation);
        body.enabled = true;
        Physics.SyncTransforms();
    }

    // 종이를 실제로 조준해 상세보기를 열고 수락 버튼을 누른다
    private static bool AcceptByAiming(string _letterId)
    {
        var view = Object.FindAnyObjectByType<VillageInteractionView>();
        var eyes = Object.FindAnyObjectByType<FirstPersonPlayer>().GetComponentInChildren<Camera>().transform;
        var paper = Object.FindObjectsByType<RectTransform>().Where(_rect => _rect.name == "Letter " + _letterId).OrderBy(_rect => Vector3.Distance(_rect.position, eyes.position)).First();
        eyes.LookAt(paper.position);
        Assert.AreEqual(-1, Call(view, "FocusedTarget"), "종이를 조준하면 게시판으로 인식한다");
        Assert.AreEqual(_letterId, ShownLetter());
        Call(view, "OpenLetter");
        Object.FindAnyObjectByType<QuestDetails>().GetComponentsInChildren<Button>().Single(_button => _button.name.Contains("ccept")).onClick.Invoke();
        bool accepted = QuestManager.Instance.Phase == EQuestPhase.Traveling;
        if (!accepted)
        {
            Call(view, "CloseLetter");
        }
        return accepted;
    }

    private static IEnumerator FinishField(int _count)
    {
        yield return WaitFor(EQuestPhase.Working);
        Assert.AreEqual("Field" + QuestManager.Instance.Current.Id, Object.FindAnyObjectByType<WorkCycle>().GetComponent<AudioSource>().clip.name);
        var dirt = Object.FindAnyObjectByType<QuestField>().GetComponentsInChildren<FloorDirt>();
        Assert.AreEqual(_count, dirt.Length);
        foreach (var spot in dirt)
        {
            Mop(spot, 1f);
            Clean(spot, "Cloth", 1f);
            Clean(spot, "Broom", 1f);
            Clean(spot, "Brush", 1f);
        }
        foreach (var pane in Object.FindAnyObjectByType<QuestField>().GetComponentsInChildren<WindowDirt>())
        {
            Call(pane, "Wipe", Vector2.zero, Vector2.zero, 10f);
        }
        foreach (var item in Object.FindAnyObjectByType<QuestField>().GetComponentsInChildren<HandItem>())
        {
            yield return Collect(item);
        }
        foreach (var pull in Object.FindAnyObjectByType<QuestField>().GetComponentsInChildren<PullAway>())
        {
            Call(pull, "Pull", 100f);
        }
        Assert.AreEqual(EQuestPhase.Ready, QuestManager.Instance.Phase);
        var cycle = Object.FindAnyObjectByType<WorkCycle>();
        Call(cycle, "Finish");
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);
        yield return null;
    }

    // 실내 진열 상품을 조준하면 같은 상품이 구매 대상으로 잡힌다
    private static void CheckShopGoods(FirstPersonPlayer _player)
    {
        var view = Object.FindAnyObjectByType<VillageInteractionView>();
        var data = new SerializedObject(view);
        var products = data.FindProperty("products");
        var ids = data.FindProperty("itemIds");
        var eyes = _player.GetComponentInChildren<Camera>().transform;
        Vector3 position = eyes.localPosition;
        Quaternion rotation = eyes.localRotation;
        int found = 0;
        for (int i = 0; i < products.arraySize; i++)
        {
            var product = (Transform)products.GetArrayElementAtIndex(i).objectReferenceValue;
            if (product.parent.name != "Goods")
            {
                continue;
            }
            Assert.IsTrue(product.gameObject.activeInHierarchy);
            Vector3 toward = Mathf.Abs(product.forward.y) > 0.9f ? Vector3.forward : product.forward;
            eyes.position = new Vector3(product.position.x, _player.transform.position.y + 1.6f, product.position.z) - toward * 1.2f;
            eyes.LookAt(product.position);
            Assert.AreEqual("Display " + ids.GetArrayElementAtIndex(i).stringValue, product.name);
            Assert.AreEqual(i, Call(view, "FocusedTarget"), product.name);
            found++;
        }
        Assert.AreEqual(2, found);
        var mop = (Transform)data.FindProperty("mopDisplay").objectReferenceValue;
        Assert.IsTrue(mop.gameObject.activeInHierarchy);
        eyes.position = mop.position - mop.forward * 1.2f + Vector3.up * 0.45f;
        eyes.LookAt(mop.position);
        Assert.AreEqual(-3, Call(view, "FocusedTarget"), "기본 지급 대걸레는 안내만 표시");

        // 계산대 앞에서 상인을 조준하면 대화 대상이 되고 진열품은 구매 대상에서 빠진다
        var spot = GameObject.Find("Keeper spot").transform;
        eyes.position = new Vector3(spot.position.x, _player.transform.position.y + 1.6f, spot.position.z - 1.8f);
        eyes.LookAt(spot.position + Vector3.up * 1.4f);
        var npc = (NpcTalk)Call(Object.FindAnyObjectByType<NpcTalkView>(), "AimedNpc");
        Assert.IsNotNull(npc, "계산대 너머로 상인에게 말을 걸 수 있다");
        Assert.Less(Vector3.Distance(npc.transform.position, spot.position), 0.05f);
        Assert.AreEqual(-2, Call(view, "FocusedTarget"));
        eyes.localPosition = position;
        eyes.localRotation = rotation;
    }

    private static IEnumerator UseDoor(HomeEntrance _entrance, FirstPersonPlayer _player, string _door, string _arrival)
    {
        var data = new SerializedObject(_entrance);
        var door = (Transform)data.FindProperty(_door).objectReferenceValue;
        var arrival = (Transform)data.FindProperty(_arrival).objectReferenceValue;
        Vector3 spot = door.position - door.forward * 1.5f;
        MoveTo(_player, new Vector3(spot.x, _player.transform.position.y, spot.z), door.rotation);
        var eyes = _player.GetComponentInChildren<Camera>().transform;
        eyes.LookAt(door.position);
        Assert.IsTrue((bool)Call(_entrance, "IsAimingAt", door), _door);
        eyes.Rotate(0f, 60f, 0f);
        Assert.IsFalse((bool)Call(_entrance, "IsAimingAt", door), "문 밖을 보면 반응하지 않는다");
        eyes.LookAt(door.position);
        Assert.AreSame(door, Call(_entrance, "AimedExit"), _door);
        Call(_entrance, "BeginCrossing", door);
        yield return null;
        yield return WaitForMovement(_player);
        Assert.IsTrue(_player.enabled);
        Assert.Less(Vector3.Distance(_player.transform.position, arrival.position), 0.5f, _arrival);
    }

    private static Texture CheckLoading(QuestLetter _letter)
    {
        var view = Object.FindAnyObjectByType<QuestLoadingView>();
        Assert.IsNotNull(view);
        var labels = view.GetComponentsInChildren<Text>().Select(_text => _text.text).ToArray();
        CollectionAssert.Contains(labels, $"의뢰서  ·  {_letter.Id}");
        CollectionAssert.Contains(labels, _letter.Place);
        CollectionAssert.Contains(labels, $"— {_letter.Client}");
        CollectionAssert.Contains(labels, $"“{_letter.Story.Split('\n')[0]}”");
        var background = view.transform.Find("Location").GetComponent<RawImage>().texture;
        Assert.IsNotNull(background);
        return background;
    }

    private static IEnumerator Repeat(string _letterId, string _count)
    {
        var quest = QuestManager.Instance;
        var cycle = Object.FindAnyObjectByType<WorkCycle>();
        var remaining = Object.FindAnyObjectByType<SurfaceProgressView>().transform.parent.Find("Remaining/Count").GetComponent<Text>();
        Assert.IsTrue(quest.Accept(_letterId).Ok);
        yield return WaitFor(EQuestPhase.Working);
        StringAssert.Contains(_count, remaining.text);
        var gauge = Object.FindAnyObjectByType<SurfaceProgressView>();
        var percent = gauge.transform.Find("Percentage").GetComponent<Text>();
        var fill = (RectTransform)new SerializedObject(gauge).FindProperty("fill").objectReferenceValue;
        Assert.AreEqual("0%", percent.text);
        Assert.AreEqual(0f, fill.anchorMax.x);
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
        Assert.AreEqual("100%", percent.text);
        Assert.AreEqual(1f, fill.anchorMax.x);
        Call(cycle, "Finish");
        Call(cycle, "CloseResult");
        yield return WaitFor(EQuestPhase.Board);
        yield return null;
        // 복귀하면 현장과 주운 쓰레기가 씬에 남지 않는다
        Assert.AreEqual(0, Object.FindObjectsByType<QuestField>(FindObjectsInactive.Include).Count(_field => _field.gameObject.scene.IsValid()));
        Assert.AreEqual(0, Object.FindObjectsByType<HandItem>(FindObjectsInactive.Include).Count(_item => _item.gameObject.scene.IsValid() && _item.Kind == HandItem.EKind.Litter));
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
