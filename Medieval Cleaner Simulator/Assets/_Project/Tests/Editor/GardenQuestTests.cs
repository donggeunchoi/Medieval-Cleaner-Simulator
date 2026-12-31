using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 청소 맵 아홉 곳을 함께 쓰는 조경 의뢰의 배치와, 출발부터 보상까지의 진행을 검사한다
public sealed class GardenQuestTests
{
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const string Fields = "Assets/_Project/Prefabs/Quest/Resources/QuestFields/Field";
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const float Reach = 2.4f;
    private const float EyeHeight = 1.6f;
    private const double WallTimeLimit = 45d;
    private static readonly string[] maps = { "44", "47", "48", "56", "57", "58", "60", "70", "71" };
    private static readonly string[] oldGoals = { "BallroomRosePlacement", "GlassworksViolets", "MewsPruning", "ClockIvy", "RoyalBasil", "HerbTransplant", "SeaThrift", "PotteryLavender", "MarketFlowerTubs" };

    private static T Read<T>(object _target, string _name)
    {
        PropertyInfo property = _target.GetType().GetProperty(_name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return (T)(property != null ? property.GetValue(_target) : _target.GetType().GetField(_name, Hidden).GetValue(_target));
    }

    private static object Call(object _target, string _method, params object[] _arguments)
    {
        return _target.GetType().GetMethod(_method, Hidden).Invoke(_target, _arguments);
    }

    private static QuestField Load(string _id)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(Fields + _id + ".prefab").GetComponent<QuestField>();
    }

    private static PracticeTarget[] TargetsOf(QuestField _field)
    {
        return Read<IEnumerable<PracticeTarget>>(_field, "GardenTargets").ToArray();
    }

    [TestCaseSource(nameof(maps))]
    public void GardenSharesTheMapButNotTheCleaning(string _map)
    {
        QuestField cleaning = Load(_map);
        QuestField garden = Load(_map + "G");
        Assert.AreEqual(_map + "G", garden.LetterId);
        Assert.AreEqual(_map, QuestField.MapOf(garden.LetterId));
        Assert.IsFalse(garden.gameObject.activeSelf);
        Assert.IsTrue(Read<bool>(garden, "IsPlayable"));
        Assert.AreSame(cleaning, PrefabUtility.GetCorrespondingObjectFromSource(garden));
        Assert.IsNull(Read<TrainingCourse>(cleaning, "Garden"));
        Assert.IsNotNull(Read<TrainingCourse>(garden, "Garden"));
        Assert.IsEmpty(Read<IReadOnlyList<DirtSurface>>(garden, "Surfaces"));
        Assert.IsEmpty(Read<IReadOnlyList<HandItem>>(garden, "Litter"));
        Assert.IsEmpty(Read<IReadOnlyList<PullAway>>(garden, "Pulls"));
        foreach (QuestField field in new[] { cleaning, garden })
        {
            Assert.IsFalse(field.GetComponentsInChildren<MonoBehaviour>(true).Any(_part => _part && oldGoals.Contains(_part.GetType().Name)), field.name);
        }
        GameObject copy = Object.Instantiate(garden.gameObject);
        copy.SetActive(true);
        try
        {
            Assert.IsEmpty(copy.GetComponentsInChildren<DirtSurface>().Select(_dirt => _dirt.name), "오염이 보이지 않는다");
            Assert.IsEmpty(copy.GetComponentsInChildren<HandItem>().Select(_item => _item.name), "쓰레기가 보이지 않는다");
            Assert.IsEmpty(copy.GetComponentsInChildren<ValuableSpot>().Select(_find => _find.name), "귀중품이 보이지 않는다");
        }
        finally
        {
            Object.DestroyImmediate(copy);
        }
    }

    [TestCaseSource(nameof(maps))]
    public void LetterMatchesTheGarden(string _map)
    {
        List<QuestLetter> letters = QuestLetterReader.Read(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/QuestLetters.csv").text);
        QuestLetter cleaning = letters.Single(_letter => _letter.Id == _map);
        QuestLetter garden = letters.Single(_letter => _letter.Id == _map + "G");
        CollectionAssert.AreEqual(new[] { "LC-02" }, garden.Licenses);
        Assert.AreEqual(cleaning.Place, garden.Place);
        Assert.AreEqual(cleaning.Level, garden.Level);
        Assert.AreEqual(cleaning.RewardSilver, garden.RewardSilver);
        Assert.AreEqual(cleaning.RewardXp, garden.RewardXp);
        Assert.AreNotEqual(cleaning.Title, garden.Title);
        Assert.IsNotEmpty(garden.Ending);
        Assert.IsTrue(garden.Objectives.All(_goal => _goal.Description.Length > 0 && _goal.Tools.All(_tool => _tool.Length > 0)));
        // 의뢰서에 적은 개수가 현장의 작업 수와 같다
        var works = TargetsOf(Load(_map + "G")).SelectMany(WorksOf).GroupBy(_work => _work).ToDictionary(_group => _group.Key, _group => _group.Count());
        foreach (QuestObjective goal in garden.Objectives)
        {
            Match count = Regex.Match(goal.Description, @"(\d+)(개|곳|포기)");
            if (count.Success)
            {
                CollectionAssert.Contains(works.Values.Append(PlacesToWater(_map)), int.Parse(count.Groups[1].Value), goal.Description);
            }
        }
    }

    // 57번은 화단마다 한 번만 물을 주면 되어 작업 수와 화단 수가 다르다
    private static int PlacesToWater(string _map)
    {
        const int beds = 3;
        return _map == "57" ? beds : 0;
    }

    // 아홉 의뢰의 작업 구성이 서로 겹치지 않는지 확인한다
    [Test]
    public void EveryGardenAsksForDifferentWork()
    {
        string[] plans = maps.Select(_map => string.Join("/", TargetsOf(Load(_map + "G")).Select(_target => string.Join("+", WorksOf(_target))).Distinct().OrderBy(_plan => _plan))).ToArray();
        CollectionAssert.AllItemsAreUnique(plans);
    }

    private static IEnumerable<string> WorksOf(PracticeTarget _target)
    {
        SerializedProperty works = new SerializedObject(_target).FindProperty("works");
        return Enumerable.Range(0, works.arraySize).Select(_index => ((EPracticeWork)works.GetArrayElementAtIndex(_index).FindPropertyRelative("kind").intValue).ToString());
    }

    // 걸어서 갈 수 있는 자리에 서서 눈높이로 보면 다른 물건에 가리지 않고 조준할 수 있어야 한다
    [TestCaseSource(nameof(maps))]
    public void EveryTargetCanBeAimedFromWhereThePlayerCanStand(string _map)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        GameObject field = Object.Instantiate(Load(_map + "G").gameObject);
        field.SetActive(true);
        Call(Read<TrainingCourse>(field.GetComponent<QuestField>(), "Garden"), "Begin", (System.Func<int, bool>)(_ => false));
        var missed = new List<string>();
        var lifted = new Queue<Transform>();
        PracticeTarget[] left = TargetsOf(field.GetComponent<QuestField>());
        // 화분을 옮긴 뒤에 할 일은 화분이 그 자리에 있을 때 조준할 수 있어야 한다
        while (left.Length > 0)
        {
            Physics.SyncTransforms();
            HashSet<Vector2Int> floor = Walk(field.GetComponent<QuestField>().Entry.position, out Dictionary<Vector2Int, float> heights);
            PracticeTarget[] open = left.Where(_target => Read<bool>(_target, "MustKeep") || Read<bool>(_target, "IsReady")).ToArray();
            Assert.IsNotEmpty(open, "할 수 있는 일이 없다");
            foreach (PracticeTarget target in open)
            {
                Collider area = target.GetComponent<Collider>();
                if (!floor.Any(_cell => Sees(new Vector3(_cell.x * Step, heights[_cell] + EyeHeight, _cell.y * Step), area)))
                {
                    missed.Add(target.name);
                }
            }
            foreach (PracticeTarget target in open.Where(_target => !Read<bool>(_target, "MustKeep")).OrderBy(_target => Read<EPracticeWork>(_target, "NextWork") == EPracticeWork.PlacePot))
            {
                EPracticeWork work = Read<EPracticeWork>(target, "NextWork");
                GameObject before = Read<GameObject>(target, "Before");
                Call(target, "Finish");
                if (work == EPracticeWork.LiftPot)
                {
                    before.SetActive(true);
                    lifted.Enqueue(before.transform);
                }
                else if (work == EPracticeWork.PlacePot && lifted.Count > 0)
                {
                    lifted.Dequeue().SetPositionAndRotation(target.transform.position, target.transform.rotation);
                }
            }
            left = left.Except(open).ToArray();
        }
        Assert.IsEmpty(missed, string.Join(", ", missed));
    }

    private const float Step = 0.25f;

    private static bool Sees(Vector3 _eye, Collider _area)
    {
        Vector3 way = _area.bounds.center - _eye;
        return Physics.Raycast(_eye, way, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide) && hit.collider == _area;
    }

    // 입구에서 이어지는 바닥을 격자로 넓혀 간다
    private static HashSet<Vector2Int> Walk(Vector3 _entry, out Dictionary<Vector2Int, float> _heights)
    {
        const int limit = 12000;
        var start = new Vector2Int(Mathf.RoundToInt(_entry.x / Step), Mathf.RoundToInt(_entry.z / Step));
        _heights = new Dictionary<Vector2Int, float> { [start] = _entry.y };
        var open = new Queue<Vector2Int>();
        open.Enqueue(start);
        while (open.Count > 0 && _heights.Count < limit)
        {
            Vector2Int cell = open.Dequeue();
            foreach (Vector2Int side in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                Vector2Int next = cell + side;
                var above = new Vector3(next.x * Step, _heights[cell] + 0.6f, next.y * Step);
                if (_heights.ContainsKey(next) || !Physics.SphereCast(above, 0.05f, Vector3.down, out RaycastHit ground, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || Mathf.Abs(ground.point.y - _heights[cell]) > 0.32f)
                {
                    continue;
                }
                if (Physics.CheckCapsule(ground.point + Vector3.up * 0.62f, ground.point + Vector3.up * EyeHeight, 0.25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    continue;
                }
                _heights[next] = ground.point.y;
                open.Enqueue(next);
            }
        }
        return new HashSet<Vector2Int>(_heights.Keys);
    }

    private static IEnumerator Until(System.Func<bool> _done, string _what)
    {
        double limit = Time.realtimeSinceStartupAsDouble + WallTimeLimit;
        while (!_done() && Time.realtimeSinceStartupAsDouble < limit)
        {
            yield return null;
        }
        Assert.IsTrue(_done(), _what);
    }

    // 아홉 의뢰를 차례로 맡아 모든 작업을 도구로 마치고 보상까지 받는다
    [UnityTest]
    public IEnumerator EveryGardenRunsFromDepartureToReward()
    {
        EditorSceneManager.OpenScene(Main);
        yield return new EnterPlayMode();
        yield return null;
        yield return null;
        QuestManager quest = QuestManager.Instance;
        var completed = Read<HashSet<string>>(quest, "completed");
        completed.Add("13");
        completed.Add("03");
        Call(quest, "NotifyProgress");
        foreach (string map in maps)
        {
            Assert.IsTrue(quest.BoardLetters().Any(_letter => _letter.Id == map + "G"), map + " 게시판에 붙는다");
            Assert.AreEqual("조경 자격 필요", quest.CheckAccept(map + "G").Errors.Single());
        }
        foreach (string map in maps)
        {
            yield return Run(map + "G");
        }
        yield return new ExitPlayMode();
    }

    private static IEnumerator Run(string _id)
    {
        QuestManager quest = QuestManager.Instance;
        var cycle = Object.FindAnyObjectByType<WorkCycle>();
        var tools = Object.FindAnyObjectByType<PracticeTools>(FindObjectsInactive.Include);
        GardenQuestStart.Enter(_id);
        yield return Until(() => quest.Phase == EQuestPhase.Working, _id + " 도착");
        yield return null;
        QuestField field = Read<QuestField>(cycle, "Field");
        Assert.AreEqual(_id, field.LetterId);
        Assert.IsTrue(tools.enabled, _id + " 도구를 빌려준다");
        Assert.AreEqual(0f, Read<float>(field, "Progress"));
        var sound = Object.FindObjectsByType<Core.Managers.SoundManager>().Single();
        Assert.AreSame(Resources.Load<AudioClip>("FieldMusic/Field" + QuestField.MapOf(_id)), Read<AudioSource>(sound, "music").clip, _id + " 맵의 배경음을 함께 쓴다");
        Assert.IsNotNull(Read<AudioSource>(sound, "music").clip, _id);
        // 직접 조준을 정하므로 화면 가운데를 읽는 갱신은 멈춘다
        tools.enabled = false;
        var aimed = typeof(PracticeTools).GetField("aimed", Hidden);
        PracticeTarget[] targets = TargetsOf(field);
        GameObject lifted = null;
        while (Read<int>(field, "Remaining") > 0)
        {
            PracticeTarget next = targets.FirstOrDefault(_target => Read<bool>(_target, "IsReady") && Read<EPracticeWork>(_target, "NextWork") == (lifted ? EPracticeWork.PlacePot : EPracticeWork.LiftPot)) ?? targets.FirstOrDefault(_target => Read<bool>(_target, "IsReady") && Read<EPracticeWork>(_target, "NextWork") is not (EPracticeWork.LiftPot or EPracticeWork.PlacePot));
            Assert.IsNotNull(next, $"{_id} 남은 {Read<int>(field, "Remaining")}개를 할 수 없다");
            EPracticeWork work = Read<EPracticeWork>(next, "NextWork");
            if (work == EPracticeWork.LiftPot)
            {
                lifted = Read<GameObject>(next, "Before");
            }
            int finished = Read<int>(next, "FinishedWorks");
            for (int i = 0; i < 400 && Read<int>(next, "FinishedWorks") == finished; i++)
            {
                aimed.SetValue(tools, next);
                // 앞 동작을 마무리하는 동안 단추를 놓았다가 다시 누른다
                Call(tools, "Work", i % 40 > 3, 0.1f);
            }
            Assert.Greater(Read<int>(next, "FinishedWorks"), finished, $"{_id} {next.name} {work}: {Read<string>(tools, "Message")}");
            if (work == EPracticeWork.PlacePot)
            {
                Assert.AreEqual(0f, Vector3.Distance(next.transform.position, lifted.transform.position), 0.01f, next.name);
                Assert.IsTrue(lifted.activeInHierarchy, next.name);
                lifted = null;
            }
            yield return null;
        }
        Assert.AreEqual(EQuestPhase.Ready, quest.Phase, _id + " 완료를 알린다");
        Assert.AreEqual(1f, Read<float>(field, "Progress"), 0.001f);
        int silver = UserManager.Instance.Silver;
        Call(cycle, "Finish");
        Assert.AreEqual(EQuestPhase.Result, quest.Phase, _id + " 보상을 받는다");
        Assert.Greater(UserManager.Instance.Silver, silver);
        Call(cycle, "CloseResult");
        yield return Until(() => quest.Phase == EQuestPhase.Board, _id + " 복귀");
        yield return null;
        Assert.IsFalse(tools.enabled, _id + " 도구를 돌려준다");
        Assert.AreEqual(0, Object.FindObjectsByType<QuestField>(FindObjectsInactive.Include).Length);
    }
}
