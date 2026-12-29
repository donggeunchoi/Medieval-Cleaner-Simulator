using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// 대걸레로 바닥을 문지를 때만 거품이 나고, 정해진 수를 넘지 않으며, 멈추면 사라지는지 확인한다.
public sealed class MopFoamTests
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private const string Scene = "Assets/_Project/Scenes/TestScenes/Player_Test.unity";
    private static readonly Vector3 origin = new Vector3(200f, 0f, 200f);

    [UnityTest]
    public IEnumerator MoppingTheFloorLeavesFoamThatFades()
    {
        EditorSceneManager.OpenScene(Scene);
        yield return new EnterPlayMode();
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
        yield return CheckFoam();
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckFoam()
    {
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        player.enabled = false;
        player.GetComponent<CharacterController>().enabled = false;
        PlayerHands hands = QuestCleanupDriver.Hands();
        hands.enabled = false;
        Block(new Vector3(0f, -0.5f, 0f), new Vector3(10f, 1f, 10f));
        Block(new Vector3(0f, 1.5f, -1.5f), new Vector3(4f, 3f, 0.2f));
        player.transform.SetPositionAndRotation(origin, Quaternion.identity);
        Physics.SyncTransforms();
        ParticleSystem suds = player.transform.Find("MopFoam/Suds").GetComponent<ParticleSystem>();
        ParticleSystem bubbles = player.transform.Find("MopFoam/Bubbles").GetComponent<ParticleSystem>();
        Vector3 floor = origin + Vector3.forward * 1.2f;

        yield return Rub("Brush", floor, true, 60);
        Assert.AreEqual(0, suds.particleCount + bubbles.particleCount, "작은 솔에는 거품이 나지 않는다");
        yield return Rub("Mop", floor, false, 30);
        Assert.AreEqual(0, suds.particleCount + bubbles.particleCount, "문지르지 않으면 거품이 나지 않는다");
        yield return Rub("Mop", origin + new Vector3(0f, 1.5f, -1.4f), true, 60);
        Assert.AreEqual(0, suds.particleCount + bubbles.particleCount, "벽에는 거품이 나지 않는다");

        yield return Rub("Mop", floor, true, 120);
        Assert.Greater(suds.particleCount, 0, "바닥을 문지르면 거품이 난다");
        var alive = new ParticleSystem.Particle[suds.particleCount];
        suds.GetParticles(alive);
        foreach (ParticleSystem.Particle foam in alive)
        {
            Assert.AreEqual(0f, foam.position.y, 0.03f, "거품은 바닥에 붙는다");
            Assert.Less(Vector3.Distance(foam.position, floor), 0.6f, "거품은 문지른 자리에 남는다");
        }

        // 가장 넓은 등급으로 오래 문질러도 상한을 넘지 않는다
        for (int i = 0; i < 600; i++)
        {
            QuestCleanupDriver.Call(player.GetComponentInChildren<MopFoam>(), "Rub", floor, Vector3.forward, 0.5f, 0.6f, true);
            Assert.LessOrEqual(suds.particleCount, suds.main.maxParticles);
            Assert.LessOrEqual(bubbles.particleCount, bubbles.main.maxParticles);
            yield return null;
        }
        yield return Rub("Mop", floor, false, 180);
        Assert.AreEqual(0, suds.particleCount + bubbles.particleCount, "멈추면 거품이 모두 사라진다");
    }

    private static void Block(Vector3 _offset, Vector3 _size)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.transform.position = origin + _offset;
        block.transform.localScale = _size;
    }

    private static IEnumerator Rub(string _tool, Vector3 _target, bool _use, int _frames)
    {
        PlayerHands hands = QuestCleanupDriver.Hands();
        ToolWheel wheel = hands.GetComponent<ToolWheel>();
        QuestCleanupDriver.Call(wheel, "Equip", Enum.Parse(typeof(ToolWheel).GetNestedType("ETool", Hidden), _tool));
        hands.transform.LookAt(_target);
        for (int i = 0; i < _frames; i++)
        {
            QuestCleanupDriver.Call(wheel, "Wipe", _use);
            yield return null;
        }
    }
}
