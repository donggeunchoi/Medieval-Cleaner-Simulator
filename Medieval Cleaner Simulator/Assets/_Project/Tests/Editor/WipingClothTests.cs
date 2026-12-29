using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// 손에 든 손수건이 손을 따라오면서 가장자리만 늦게 끌려오고, 멈추면 제 모양으로 돌아오는지 확인한다.
public sealed class WipingClothTests
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private const string Scene = "Assets/_Project/Scenes/TestScenes/Player_Test.unity";
    private const int Side = 21;

    [UnityTest]
    public IEnumerator EdgesTrailTheHandAndSettle()
    {
        EditorSceneManager.OpenScene(Scene);
        yield return new EnterPlayMode();
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
        yield return CheckCloth();
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckCloth()
    {
        Object.FindAnyObjectByType<FirstPersonPlayer>().enabled = false;
        PlayerHands hands = QuestCleanupDriver.Hands();
        QuestCleanupDriver.Call(hands, "Equip", Enum.Parse(typeof(ToolWheel).GetNestedType("ETool", Hidden), "Cloth"));
        hands.enabled = false;
        WipingCloth cloth = hands.GetComponentInChildren<WipingCloth>();
        Mesh mesh = cloth.GetComponent<MeshFilter>().sharedMesh;
        Assert.AreEqual(Side * Side * 2, mesh.vertexCount, "앞뒤 두 면을 가진 천이다");
        for (int i = 0; i < 90; i++)
        {
            yield return null;
        }

        Vector3[] still = mesh.vertices;
        float width = (still[Side - 1] - still[0]).magnitude;
        Transform grip = cloth.transform.parent;
        Vector3 home = grip.localPosition;
        int held = Held(still);
        float trail = 0f;
        for (int i = 0; i < 90; i++)
        {
            float angle = i / 60f * Mathf.PI * 2f;
            grip.localPosition = home + new Vector3(Mathf.Sin(angle) * 0.12f, 0f, 0f);
            yield return null;
            Vector3[] now = mesh.vertices;
            trail = Mathf.Max(trail, Vector3.Distance(now[0], still[0]));
            Assert.Less(Vector3.Distance(now[held], still[held]), 0.005f, "쥔 자리는 손에서 떨어지지 않는다");
            foreach (Vector3 point in now)
            {
                Assert.Less(point.magnitude, width, "천이 늘어나거나 날아가지 않는다");
            }
        }
        Assert.Greater(trail, 0.015f, "손을 움직이면 가장자리가 늦게 따라온다");

        grip.localPosition = home;
        for (int i = 0; i < 150; i++)
        {
            yield return null;
        }
        // 멈춘 뒤에는 떨리지 않는다
        Vector3 corner = mesh.vertices[0];
        yield return null;
        Assert.Less(Vector3.Distance(mesh.vertices[0], corner), 0.0005f, "멈추면 떨리지 않는다");
        Assert.Less(Vector3.Distance(corner, still[0]), 0.05f, "멈추면 다시 펼쳐진다");
    }

    [UnityTest]
    public IEnumerator PressedClothStaysOnTheGlass()
    {
        EditorSceneManager.OpenScene(Scene);
        yield return new EnterPlayMode();
        Time.captureDeltaTime = 1f / 60f;
        yield return null;
        yield return CheckPress();
        Time.captureDeltaTime = 0f;
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckPress()
    {
        Object.FindAnyObjectByType<FirstPersonPlayer>().enabled = false;
        PlayerHands hands = QuestCleanupDriver.Hands();
        QuestCleanupDriver.Call(hands, "Equip", Enum.Parse(typeof(ToolWheel).GetNestedType("ETool", Hidden), "Cloth"));
        hands.enabled = false;
        WipingCloth cloth = hands.GetComponentInChildren<WipingCloth>();
        Mesh mesh = cloth.GetComponent<MeshFilter>().sharedMesh;
        QuestCleanupDriver.Call(cloth, "Press", true);
        for (int i = 0; i < 60; i++)
        {
            yield return null;
        }

        Vector3[] still = mesh.vertices;
        int left = Side / 2 * Side;
        Transform grip = cloth.transform.parent;
        float bunched = 0f;
        // 왼쪽으로 문지르면 왼쪽 천이 손 쪽으로 뭉치지만 유리에서 떨어지지 않는다
        for (int i = 0; i < 20; i++)
        {
            grip.localPosition += Vector3.left * 0.01f;
            yield return null;
            Vector3[] now = mesh.vertices;
            bunched = Mathf.Max(bunched, now[left].x - still[left].x);
            foreach (Vector3 point in now)
            {
                Assert.That(point.z, Is.InRange(-0.005f, 0.0125f), "눌린 천은 유리에서 뜨지 않는다");
            }
        }
        Assert.Greater(bunched, 0.005f, "미는 쪽 천이 손 쪽으로 뭉친다");

        QuestCleanupDriver.Call(cloth, "Press", false);
        for (int i = 0; i < 60; i++)
        {
            yield return null;
        }
        Assert.Zero((float)typeof(WipingCloth).GetProperty("Pressure", Hidden).GetValue(cloth), "손을 떼면 다시 들고 있는 천이 된다");
    }

    // 쥔 자리에 가장 가까운 정점
    private static int Held(Vector3[] _points)
    {
        Vector2 center = new Vector2(0.022f, -0.02f);
        int best = 0;
        for (int i = 0; i < Side * Side; i++)
        {
            if (Vector2.Distance(_points[i], center) < Vector2.Distance(_points[best], center))
            {
                best = i;
            }
        }
        return best;
    }
}
