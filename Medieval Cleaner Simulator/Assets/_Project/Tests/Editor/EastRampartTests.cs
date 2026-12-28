using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 53번 왕궁 동쪽 성루의 계단과 인계 동선, 의뢰 대상에 손이 닿는지를 검사한다.
public sealed class EastRampartTests
{
    [Test]
    public void PlayerCanReachTheStandardAndReturnToEachCartBay()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/TestScenes/EastRampart_Test.unity");
        CharacterController player = Object.FindFirstObjectByType<CharacterController>();
        Transform anchors = GameObject.Find("EastRampart/Quest53Anchors").transform;
        Physics.SyncTransforms();
        Vector3 foot = new Vector3(-19f, 0f, 0f);
        Vector3 landing = new Vector3(-6f, 3.6f, 0f);
        Vector3 top = new Vector3(8f, 7.2f, 0f);
        Walk(player, foot);
        string[] bodies = { "FlagBodySouth", "LandingBody", "FlagBodyNorth" };
        for (int i = 0; i < bodies.Length; i++)
        {
            Walk(player, landing);
            bool onDeck = i != 1;
            if (onDeck)
            {
                Walk(player, top);
            }
            Walk(player, anchors.Find(bodies[i]).position);
            if (onDeck)
            {
                Walk(player, top);
            }
            Walk(player, landing);
            Walk(player, foot);
            Walk(player, anchors.Find("CartBay" + (i + 1)).position);
            Walk(player, foot);
        }
    }

    [Test]
    public void QuestTargetsAndCartsCanBeReachedOnFoot()
    {
        const float eyeHeight = 1.62f;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var field = ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Quest/EastRampartField.prefab"))).GetComponent<QuestField>();
        Physics.SyncTransforms();
        FloorDirt[] dirt = field.GetComponentsInChildren<FloorDirt>();
        HandItem[] items = field.GetComponentsInChildren<HandItem>();
        PullAway[] flags = field.GetComponentsInChildren<PullAway>();
        Assert.AreEqual(18, dirt.Count(_dirt => QuestCleanupDriver.Call(_dirt, "get_RequiredTool").ToString() == "Mop"), "계단과 시신 곁의 핏자국");
        Assert.AreEqual(8, dirt.Count(_dirt => QuestCleanupDriver.Call(_dirt, "get_RequiredTool").ToString() == "Cloth"), "난간의 검댕");
        Assert.AreEqual(3, flags.Length);
        Assert.AreEqual(3, items.Count(_item => _item.Kind == HandItem.EKind.Body));
        HandItem[] carts = items.Where(_item => _item.Kind == HandItem.EKind.Cart).ToArray();
        Assert.AreEqual(3, carts.Length);
        Assert.IsTrue(carts.All(_cart => new SerializedObject(_cart).FindProperty("wrappedBodies").arraySize == 1), "의뢰서대로 수레 한 대에 한 구만 싣는다");
        var spots = FieldMixTests.WalkableSpots(field.Entry.position);
        string[] missed = dirt.Cast<Component>().Concat(items).Concat(flags).Where(_target => !spots.Any(_spot => FieldMixTests.CanAim(_spot + Vector3.up * eyeHeight, _target.GetComponent<Collider>()))).Select(_target => _target.name).ToArray();
        Assert.IsEmpty(missed, "손이 닿지 않는다: " + string.Join(", ", missed));
    }

    // 도면 메시는 화면 아래쪽이 +y라서 북쪽 분수가 -y에 있어야 플레이어 핀과 방향이 맞는다
    [Test]
    public void MapDrawsTheFountainToTheNorthWest()
    {
        var plan = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/_Project/Features/UI/ForgeTests/Meshes/EastRampart-Plan.asset");
        ColorUtility.TryParseHtmlString("#5C708C", out Color water);
        Vector3[] corners = plan.vertices;
        Color[] colors = plan.colors;
        Vector3[] fountain = Enumerable.Range(0, corners.Length).Where(_i => (Color32)colors[_i] == (Color)(Color32)water && corners[_i].x < 0f).Select(_i => corners[_i]).ToArray();
        Assert.IsNotEmpty(fountain);
        Assert.IsTrue(fountain.All(_corner => _corner.y < 0f), "분수가 남쪽에 그려졌다");
    }

    private static void Walk(CharacterController _player, Vector3 _target)
    {
        Vector3 delta = _target - _player.transform.position;
        delta.y = 0f;
        int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 0.075f));
        for (int i = 0; i < steps; i++)
        {
            _player.Move(delta / steps + Vector3.down * 0.06f);
        }
        Assert.Less(Vector3.Distance(_target, _player.transform.position), 0.18f,
            $"목표 {_target}에 닿지 못하고 {_player.transform.position}에 멈춤");
    }
}
