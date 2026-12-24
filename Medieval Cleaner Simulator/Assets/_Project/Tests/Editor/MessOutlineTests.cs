using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// 테두리를 켠 화면과 끈 화면을 비교해 선이 그려진 픽셀을 센다.
public sealed class MessOutlineTests
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private const int Width = 960;
    private const int Height = 540;
    private const int Drawn = 40;

    [UnityTest]
    public IEnumerator OutlineShowsOnlyAimedMess()
    {
        EditorSceneManager.OpenScene("Assets/_Project/Scenes/TestScenes/Player_Test.unity");
        yield return new EnterPlayMode();
        yield return null;
        CheckAll();
        yield return new ExitPlayMode();
    }

    private static void CheckAll()
    {
        FirstPersonPlayer player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        player.enabled = false;
        player.GetComponent<CharacterController>().enabled = false;

        FloorDirt dust = QuestCleanupDriver.Dirt("DryDust").First();
        Vector3 point = dust.transform.position;
        LookDown(point, 1.5f);
        Assert.AreSame(dust, Aimed(), "조준한 먼지를 찾지 못했다");
        Assert.Greater(LinePixels(), Drawn, "조준한 먼지에 테두리가 없다");

        QuestCleanupDriver.Hands().transform.Rotate(-80f, 0f, 0f, Space.Self);
        Assert.IsNull(Aimed(), "조준하지 않은 것을 골랐다");
        Assert.AreEqual(0, LinePixels(), "조준을 벗어나도 테두리가 남았다");

        LookDown(point, 3f);
        Assert.IsNull(Aimed(), "청소 도구가 닿지 않는 거리에서 표시했다");

        LookDown(point, 1.5f);
        object tool = typeof(FloorDirt).GetProperty("RequiredTool", Hidden).GetValue(dust);
        QuestCleanupDriver.Call(dust, "Clean", tool, 0.5f);
        Aimed();
        Assert.Greater(LinePixels(), Drawn, "덜 닦은 먼지의 테두리가 사라졌다");
        QuestCleanupDriver.Call(dust, "Clean", tool, 1f);
        Physics.SyncTransforms();
        Assert.IsNull(Aimed(), "다 닦은 먼지를 표시했다");

        HandItem litter = QuestCleanupDriver.Litter().First();
        LookDown(litter.GetComponent<BoxCollider>().bounds.center, 1.2f);
        QuestCleanupDriver.Use(false, false);
        Assert.AreSame(litter, Aimed(), "조준한 쓰레기를 찾지 못했다");
        Assert.Greater(LinePixels(), Drawn, "조준한 쓰레기에 테두리가 없다");

        FloorDirt web = QuestCleanupDriver.Dirt("Cobweb").First(_dirt => _dirt.name == "Cobweb");
        Vector3 middle = web.GetComponent<BoxCollider>().bounds.center;
        Transform view = QuestCleanupDriver.Hands().transform;
        view.position = middle + Vector3.ProjectOnPlane(player.transform.position - middle, Vector3.up).normalized + Vector3.down * 0.5f;
        view.LookAt(middle);
        Physics.SyncTransforms();
        QuestCleanupDriver.Use(false, false);
        Assert.AreSame(web, Aimed(), "조준한 거미줄을 찾지 못했다");
        Assert.Greater(LinePixels(), Drawn, "거미줄 바깥에 테두리가 없다");
        Assert.AreEqual(0, LinePixels(30), "거미줄 안쪽 실에도 선이 그려졌다");

        WindowDirt glass = GameObject.Find("Glass").GetComponent<WindowDirt>();
        view.position = glass.transform.position + Vector3.ProjectOnPlane(player.transform.position - glass.transform.position, Vector3.up).normalized * 1.5f;
        view.LookAt(glass.transform);
        Physics.SyncTransforms();
        QuestCleanupDriver.Use(false, false);
        QuestCleanupDriver.Call(glass, "Wipe", new Vector2(-0.3f, 0f), new Vector2(0.3f, 0f), 0.1f);
        Assert.AreSame(glass, Aimed(), "조준한 창문을 찾지 못했다");
        Assert.Greater(LinePixels(), Drawn, "창문 바깥에 테두리가 없다");
        Assert.AreEqual(0, LinePixels(100), "창문의 닦은 자리에 선이 생겼다");

        HandItem crate = Object.FindObjectsByType<HandItem>().First(_item => _item.Kind == HandItem.EKind.Crate);
        LookDown(crate.GetComponent<BoxCollider>().bounds.center, 1.2f);
        QuestCleanupDriver.Use(false, false);
        Assert.IsNull(Aimed(), "쓰레기가 아닌 상자를 표시했다");
    }

    // 자동 시험에는 초점이 있는 창이 없어 매 프레임 하는 조준 판정을 직접 부른다.
    private static object Aimed()
    {
        PlayerHands hands = QuestCleanupDriver.Hands();
        object found = QuestCleanupDriver.Call(hands, "FindMess");
        typeof(PlayerHands).GetField("mess", Hidden).SetValue(hands, found);
        return found;
    }

    private static void LookDown(Vector3 _point, float _height)
    {
        Transform view = QuestCleanupDriver.Hands().transform;
        view.position = _point + new Vector3(0f, _height, -0.6f);
        view.LookAt(_point);
        Physics.SyncTransforms();
    }

    // _middle이 0보다 크면 화면 중앙의 그 폭만큼만 센다.
    private static int LinePixels(int _middle = 0)
    {
        FieldInfo width = typeof(PlayerHands).GetField("messLineWidth", Hidden);
        PlayerHands hands = QuestCleanupDriver.Hands();
        object original = width.GetValue(hands);
        Color32[] with = Render();
        width.SetValue(hands, 0f);
        Color32[] without = Render();
        width.SetValue(hands, original);
        return with.Where((_pixel, _index) => (_middle == 0 || Mathf.Abs(_index % Width - Width / 2) < _middle && Mathf.Abs(_index / Width - Height / 2) < _middle) && Mathf.Abs(_pixel.r - without[_index].r) + Mathf.Abs(_pixel.g - without[_index].g) + Mathf.Abs(_pixel.b - without[_index].b) > 60).Count();
    }

    private static Color32[] Render()
    {
        Camera camera = QuestCleanupDriver.Hands().GetComponent<Camera>();
        RenderTexture target = new RenderTexture(Width, Height, 24);
        camera.targetTexture = target;
        camera.Render();
        camera.targetTexture = null;
        RenderTexture.active = target;
        Texture2D image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        RenderTexture.active = null;
        Color32[] pixels = image.GetPixels32();
        Object.Destroy(image);
        target.Release();
        return pixels;
    }
}
