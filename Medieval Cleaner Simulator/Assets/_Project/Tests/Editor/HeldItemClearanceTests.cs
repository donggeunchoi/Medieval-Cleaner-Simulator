using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class HeldItemClearanceTests
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    [UnityTest]
    public IEnumerator BroomStaysClearOfWallUntilPlayerCameraRenders()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/TestScenes/Player_Test.unity");
        yield return new EnterPlayMode();
        yield return null;
        CheckRenderOrder();
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator StableBroomClearsThinObjectsAndFoal()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/TestScenes/SouthStable_Test.unity");
        yield return new EnterPlayMode();
        yield return null;

        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        player.enabled = false;
        var hands = player.GetComponentInChildren<PlayerHands>();
        var clearance = hands.GetComponent<HeldItemClearance>();
        var broom = (Transform)typeof(PlayerHands).GetField("broomGrip", Hidden).GetValue(hands);
        MethodInfo equip = typeof(PlayerHands).GetMethod("Equip", Hidden);
        equip.Invoke(hands, new[] { System.Enum.Parse(equip.GetParameters()[0].ParameterType, "Broom") });
        MethodInfo update = typeof(HeldItemClearance).GetMethod("LateUpdate", Hidden);
        Transform eye = hands.transform;
        player.transform.SetPositionAndRotation(Vector3.up * 0.04f, Quaternion.identity);
        eye.rotation = Quaternion.LookRotation(Vector3.right);
        Physics.SyncTransforms();
        update.Invoke(clearance, null);
        Assert.AreEqual(1f, broom.lossyScale.x, 0.0001f, "빈 공간에서 도구가 당겨졌다");

        var obstacle = new GameObject("Thin obstacle").AddComponent<BoxCollider>();
        obstacle.size = Vector3.one * 0.01f;
        int checkedParts = 0;
        foreach (var part in eye.GetComponentsInChildren<MeshRenderer>())
        {
            if (!part.enabled || Vector3.Distance(part.bounds.center, eye.position) < 0.55f)
            {
                continue;
            }
            obstacle.transform.position = Vector3.Lerp(eye.position, part.bounds.center, 0.8f);
            Physics.SyncTransforms();
            update.Invoke(clearance, null);
            Assert.Less(broom.lossyScale.x, 0.8f, part.name);
            typeof(HeldItemClearance).GetMethod("Restore", Hidden).Invoke(clearance, null);
            checkedParts++;
        }
        Assert.Positive(checkedParts);
        obstacle.enabled = false;
        Object.Destroy(obstacle.gameObject);

        var foal = GameObject.Find("Foal").GetComponent<MeshCollider>();
        Assert.IsNotNull(foal);
        player.GetComponent<CharacterController>().enabled = false;
        player.transform.position = new Vector3(-2.705f, 0.045f, 0.7795f);
        eye.LookAt(new Vector3(-2.75f, 1.175f, 0.34f));
        Physics.SyncTransforms();
        update.Invoke(clearance, null);
        Assert.Less(broom.lossyScale.x, 1f);
        foreach (var part in eye.GetComponentsInChildren<MeshRenderer>())
        {
            if (part.enabled)
            {
                Vector3 offset = part.bounds.center - eye.position;
                Assert.IsFalse(foal.Raycast(new Ray(eye.position, offset), out _, offset.magnitude), part.name);
            }
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator CanBackAwayAfterLandingOnTroughCorner()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/TestScenes/SouthStable_Test.unity");
        yield return new EnterPlayMode();
        float previous = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60f;
            yield return null;
            var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
            player.enabled = false;
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.SetPositionAndRotation(new Vector3(1.3f, 0.065f, -1.41f), Quaternion.Euler(0f, 90f, 0f));
            controller.enabled = true;
            Physics.SyncTransforms();
            MethodInfo move = typeof(FirstPersonPlayer).GetMethod("Move", Hidden);
            void Step(Vector2 _direction)
            {
                move.Invoke(player, new object[] { _direction, false, false });
            }

            for (int i = 0; i < 15; i++)
            {
                Step(Vector2.zero);
            }
            Assert.IsTrue(controller.isGrounded);
            // 물통보다 높은 곳에서 떨어지며 모서리에 올라선다
            controller.enabled = false;
            player.transform.position += Vector3.up * 1.2f;
            controller.enabled = true;
            for (int i = 0; i < 32; i++)
            {
                Step(Vector2.up);
            }
            Assert.Greater(player.transform.position.y, 0.7f);
            for (int i = 0; i < 60; i++)
            {
                Step(Vector2.zero);
            }
            Assert.IsTrue(controller.isGrounded);
            float start = player.transform.position.x;
            for (int i = 0; i < 30; i++)
            {
                Step(Vector2.down);
            }
            Assert.Less(player.transform.position.x, start - 0.5f);
        }
        finally
        {
            Time.captureDeltaTime = previous;
        }
        yield return new ExitPlayMode();
    }

    // 에디터의 Scene 창처럼 다른 카메라가 먼저 그려져도 도구가 벽 앞에 남아야 한다.
    private static void CheckRenderOrder()
    {
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        player.enabled = false;
        player.GetComponent<CharacterController>().enabled = false;
        player.transform.SetPositionAndRotation(new Vector3(-7.49f, 0.04f, -4f), Quaternion.Euler(0f, 270f, 0f));
        var hands = Object.FindAnyObjectByType<PlayerHands>();
        MethodInfo equip = typeof(PlayerHands).GetMethod("Equip", Hidden);
        equip.Invoke(hands, new[] { System.Enum.Parse(equip.GetParameters()[0].ParameterType, "Broom") });
        Physics.SyncTransforms();

        var clearance = hands.GetComponent<HeldItemClearance>();
        var broom = (Transform)typeof(PlayerHands).GetField("broomGrip", Hidden).GetValue(hands);
        typeof(HeldItemClearance).GetMethod("LateUpdate", Hidden).Invoke(clearance, null);
        Assert.Less(broom.lossyScale.x, 1f, "벽 앞에서 도구를 당기지 않았다");

        var other = new GameObject("Other camera").AddComponent<Camera>();
        Render(other);
        Assert.Less(broom.lossyScale.x, 1f, "다른 카메라가 그려진 뒤 도구가 벽 속으로 돌아갔다");
        Render(clearance.GetComponent<Camera>());
        Assert.AreEqual(1f, broom.lossyScale.x, 0.0001f, "플레이어 화면을 그린 뒤 원래 크기로 돌아오지 않았다");
        Object.Destroy(other.gameObject);
    }

    private static void Render(Camera _camera)
    {
        var target = new RenderTexture(64, 64, 24);
        _camera.targetTexture = target;
        _camera.Render();
        _camera.targetTexture = null;
        target.Release();
    }
}
