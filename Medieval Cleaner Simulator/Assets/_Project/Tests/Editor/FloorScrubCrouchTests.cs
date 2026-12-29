using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// 작은 솔로 바닥의 오염을 닦는 동안에만 앉는지 확인한다.
// 자동 시험에는 초점이 있는 Game 창이 없어 입력을 처리하는 메서드를 직접 부른다.
public sealed class FloorScrubCrouchTests
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private const string Scene = "Assets/_Project/Scenes/TestScenes/Player_Test.unity";
    private const float StandingHeight = 1.8f;
    private const float CrouchHeight = 1.1f;
    private static readonly Vector3 origin = new Vector3(200f, 0f, 200f);

    [UnityTest]
    public IEnumerator BrushCrouchesOnlyForFloorDirt()
    {
        EditorSceneManager.OpenScene(Scene);
        yield return new EnterPlayMode();
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
        yield return CheckPostures();
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckPostures()
    {
        FirstPersonPlayer player = Prepare();
        FloorDirt floor = Dirt("Crust", new Vector3(0f, 0.01f, 1.4f), Quaternion.Euler(90f, 0f, 0f));
        yield return Scrub(player, "Brush", floor, CrouchHeight, "바닥의 오염을 솔로 닦으면 앉는다");
        Assert.Greater(QuestCleanupDriver.ProgressOf(floor), 0f);
        Assert.AreEqual(floor, Aimed(), "앉아도 닦던 오염을 계속 조준한다");
        float eye = EyeHeight(player);
        yield return Release(player);
        Assert.AreEqual(StandingHeight, Height(player), 0.01f, "버튼을 놓으면 일어선다");
        Assert.Greater(EyeHeight(player), eye + 0.6f, "눈높이가 끝까지 올라온다");
        Assert.AreEqual(floor, Aimed(), "일어서도 같은 곳을 본다");

        // 끝까지 닦은 뒤에도 버튼을 누르고 있으면 앉아 있다
        yield return Scrub(player, "Brush", floor, CrouchHeight, "다시 닦으면 앉는다", 4f);
        Assert.IsFalse(floor.gameObject.activeSelf, "앉은 채로 끝까지 닦는다");
        yield return Release(player);

        // 입체 모델은 평면 그림과 축이 달라도 바닥에 있으면 앉는다
        FloorDirt model = Dirt("DriedDroppings", new Vector3(0f, 0.01f, 1.4f), Quaternion.identity);
        yield return Scrub(player, "Brush", model, CrouchHeight, "바닥의 입체 오염을 닦으면 앉는다");
        Assert.Greater(QuestCleanupDriver.ProgressOf(model), 0f);
        yield return Release(player);
        model.gameObject.SetActive(false);

        FloorDirt wall = Dirt("Crust", new Vector3(0f, 0.6f, 1.4f), Quaternion.identity);
        yield return Scrub(player, "Brush", wall, StandingHeight, "벽의 오염은 서서 닦는다");
        Assert.Greater(QuestCleanupDriver.ProgressOf(wall), 0f);
        yield return Release(player);
        wall.gameObject.SetActive(false);

        FloorDirt table = Dirt("Crust", new Vector3(0f, 0.8f, 1.4f), Quaternion.Euler(90f, 0f, 0f));
        yield return Scrub(player, "Brush", table, StandingHeight, "가구 위의 오염은 서서 닦는다");
        Assert.Greater(QuestCleanupDriver.ProgressOf(table), 0f);
        yield return Release(player);
        table.gameObject.SetActive(false);

        FloorDirt puddle = Dirt("Mud", new Vector3(0f, 0.01f, 1.4f), Quaternion.Euler(90f, 0f, 0f));
        yield return Scrub(player, "Brush", puddle, StandingHeight, "솔로 지워지지 않는 오염에는 앉지 않는다");
        yield return Release(player);
        yield return Scrub(player, "Mop", puddle, StandingHeight, "대걸레로는 앉지 않는다");
        Assert.Greater(QuestCleanupDriver.ProgressOf(puddle), 0f);
    }

    private static FirstPersonPlayer Prepare()
    {
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        player.enabled = false;
        QuestCleanupDriver.Hands().enabled = false;
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.transform.position = origin + Vector3.down * 0.5f;
        ground.transform.localScale = new Vector3(10f, 1f, 10f);
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.transform.SetPositionAndRotation(origin + Vector3.up * 0.05f, Quaternion.identity);
        body.enabled = true;
        Physics.SyncTransforms();
        return player;
    }

    private static FloorDirt Dirt(string _residue, Vector3 _offset, Quaternion _rotation)
    {
        FloorDirt source = Array.Find(Object.FindObjectsByType<FloorDirt>(), _dirt => QuestCleanupDriver.Read(_dirt, "residue").ToString() == _residue);
        FloorDirt dirt = Object.Instantiate(source, origin + _offset, _rotation);
        Physics.SyncTransforms();
        return dirt;
    }

    private static IEnumerator Scrub(FirstPersonPlayer _player, string _tool, FloorDirt _target, float _height, string _message, float _seconds = 1f)
    {
        PlayerHands hands = QuestCleanupDriver.Hands();
        ToolWheel wheel = hands.GetComponent<ToolWheel>();
        QuestCleanupDriver.Call(wheel, "Equip", Enum.Parse(typeof(ToolWheel).GetNestedType("ETool", Hidden), _tool));
        hands.transform.LookAt(_target.GetComponent<Collider>().bounds.center);
        for (float time = 0f; time < _seconds; time += Time.deltaTime)
        {
            QuestCleanupDriver.Call(wheel, "Wipe", true);
            yield return Step(_player);
        }
        Assert.AreEqual(_height, Height(_player), 0.01f, _message);
    }

    private static IEnumerator Release(FirstPersonPlayer _player)
    {
        QuestCleanupDriver.Call(QuestCleanupDriver.Hands().GetComponent<ToolWheel>(), "Wipe", false);
        for (float time = 0f; time < 0.6f; time += Time.deltaTime)
        {
            yield return Step(_player);
        }
    }

    // 눈높이가 한 프레임에 건너뛰지 않고 이어서 움직여야 한다
    private static IEnumerator Step(FirstPersonPlayer _player)
    {
        const float fastest = 4.5f;
        float before = EyeHeight(_player);
        QuestCleanupDriver.Call(_player, "Move", Vector2.zero, false, false);
        Assert.LessOrEqual(Mathf.Abs(EyeHeight(_player) - before), fastest * Time.deltaTime + 0.001f, "눈높이가 갑자기 바뀌었다");
        yield return null;
    }

    private static float EyeHeight(FirstPersonPlayer _player)
    {
        return _player.GetComponentInChildren<Camera>().transform.localPosition.y;
    }

    private static FloorDirt Aimed()
    {
        var arguments = new object[] { null };
        QuestCleanupDriver.Call(QuestCleanupDriver.Hands().GetComponent<ToolWheel>(), "TryGetFloorTarget", arguments);
        return (FloorDirt)arguments[0];
    }

    private static float Height(FirstPersonPlayer _player)
    {
        return _player.GetComponent<CharacterController>().height;
    }
}
