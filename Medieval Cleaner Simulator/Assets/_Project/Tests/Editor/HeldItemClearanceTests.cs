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
