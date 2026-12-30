using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

// Play 전환을 가로지르는 지역 변수를 람다가 잡지 않도록 검사 내용은 별도 메서드에 둔다.
// 도구 등급이 오를수록 빨라지고 넓게 닦이는지, 손에 든 모습이 등급에 맞는지 확인한다.
public sealed class ToolTierTests
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private const string Scene = "Assets/_Project/Scenes/TestScenes/Player_Test.unity";
    private static readonly string[] tiers = { "Basic", "Super", "Ultra", "SuperUltra" };
    private static readonly Vector3 origin = new Vector3(200f, 0f, 200f);

    [UnityTest]
    public IEnumerator PurchaseAndSaleRefreshActualTools()
    {
        EditorSceneManager.OpenScene(Scene);
        yield return new EnterPlayMode();
        yield return null;
        var user = UserManager.Instance;
        typeof(UserManager).GetProperty("Silver").SetValue(user, 100);
        ToolWheel wheel = Object.FindAnyObjectByType<ToolWheel>();
        Type tool = typeof(ToolWheel).GetNestedType("ETool", Hidden);
        foreach (string id in new[] { "BR-02", "SB-01" })
        {
            object kind = Enum.Parse(tool, id == "BR-02" ? "Broom" : "Brush");
            Assert.IsTrue(StoreManager.Instance.Purchase(id).Ok);
            Assert.AreEqual("Super", typeof(ToolWheel).GetMethod("TierOf", Hidden).Invoke(wheel, new[] { kind }).ToString());
            Assert.IsTrue(StoreManager.Instance.Sell(id));
            Assert.AreEqual("Basic", typeof(ToolWheel).GetMethod("TierOf", Hidden).Invoke(wheel, new[] { kind }).ToString());
        }
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator HigherTierCleansFaster()
    {
        EditorSceneManager.OpenScene(Scene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CheckSpeed();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckSpeed()
    {
        ToolWheel wheel = Prepare();
        float[] expected = { 3f, 2f, 1.5f, 1f };
        for (int tier = 0; tier < expected.Length; tier++)
        {
            SetTier(wheel, "Broom", tier);
            FloorDirt dirt = Dirt(origin);
            Physics.SyncTransforms();
            float seconds = 0f;
            while (dirt.gameObject.activeSelf && seconds < 10f)
            {
                QuestCleanupDriver.CleanWith("Broom");
                seconds += Time.deltaTime;
                yield return null;
            }
            Assert.AreEqual(expected[tier], seconds, 0.15f, $"{tiers[tier]} 진행 {QuestCleanupDriver.ProgressOf(dirt)}");
        }
    }

    [UnityTest]
    public IEnumerator HigherTierReachesNearbyDirt()
    {
        EditorSceneManager.OpenScene(Scene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CheckRange();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckRange()
    {
        ToolWheel wheel = Prepare();
        FloorDirt aimed = Dirt(origin);
        float half = aimed.GetComponent<BoxCollider>().bounds.extents.x;
        FloorDirt near = Dirt(origin + Vector3.right * (half + 0.2f));
        FloorDirt middle = Dirt(origin + Vector3.right * (half + 0.35f));
        FloorDirt far = Dirt(origin + Vector3.right * (half + 0.55f));
        FloorDirt outside = Dirt(origin + Vector3.right * (half + 0.8f));
        // 서로 겹쳐도 조준은 가운데 얼룩에만 맞도록 조금씩 낮춘다.
        FloorDirt[] all = { aimed, near, middle, far, outside };
        for (int i = 0; i < all.Length; i++)
        {
            all[i].transform.position += Vector3.down * 0.002f * i;
        }
        Physics.SyncTransforms();

        int[] expected = { 1, 2, 3, 4 };
        for (int tier = 0; tier < expected.Length; tier++)
        {
            SetTier(wheel, "Broom", tier);
            float[] before = all.Select(_dirt => QuestCleanupDriver.ProgressOf(_dirt)).ToArray();
            yield return null;
            QuestCleanupDriver.CleanWith("Broom");
            int changed = all.Where((_dirt, _i) => QuestCleanupDriver.ProgressOf(_dirt) > before[_i]).Count();
            Assert.AreEqual(expected[tier], changed, tiers[tier]);
        }

        // 다른 도구에는 반응하지 않고, 벽 너머 얼룩은 그대로 남는다.
        float[] mopBefore = all.Select(_dirt => QuestCleanupDriver.ProgressOf(_dirt)).ToArray();
        SetTier(wheel, "Mop", 3);
        QuestCleanupDriver.CleanWith("Mop");
        CollectionAssert.AreEqual(mopBefore, all.Select(_dirt => QuestCleanupDriver.ProgressOf(_dirt)).ToArray());

        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = origin + new Vector3(0.45f, 0.5f, 0f);
        wall.transform.localScale = new Vector3(0.05f, 3f, 6f);
        Physics.SyncTransforms();
        float hiddenBefore = QuestCleanupDriver.ProgressOf(far);
        yield return null;
        QuestCleanupDriver.CleanWith("Broom");
        Assert.AreEqual(hiddenBefore, QuestCleanupDriver.ProgressOf(far), "벽 너머까지 닦였다");
    }

    [UnityTest]
    public IEnumerator HeldModelMatchesTier()
    {
        EditorSceneManager.OpenScene(Scene);
        yield return new EnterPlayMode();
        yield return null;
        yield return CheckLooks();
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckLooks()
    {
        ToolWheel wheel = Object.FindAnyObjectByType<ToolWheel>();
        PlayerHands hands = wheel.GetComponent<PlayerHands>();
        MethodInfo equip = typeof(PlayerHands).GetMethod("Equip", Hidden);
        string shots = Environment.GetEnvironmentVariable("TIER_SHOTS");
        foreach (string tool in new[] { "Broom", "Mop", "Brush" })
        {
            for (int tier = 0; tier < 4; tier++)
            {
                SetTier(wheel, tool, tier);
                equip.Invoke(hands, new[] { Enum.Parse(equip.GetParameters()[0].ParameterType, tool) });
                yield return null;
                yield return null;
                string[] visible = wheel.GetComponentsInChildren<MeshRenderer>().Where(_part => _part.enabled).Select(_part => _part.transform.parent.name).Distinct().ToArray();
                string expected = tiers[tier] + tool;
                if (tier == 0)
                {
                    Assert.IsFalse(visible.Any(_name => _name.EndsWith("Super" + tool) || _name.EndsWith("Ultra" + tool)), expected);
                    Assert.IsNotEmpty(visible, expected);
                }
                else
                {
                    CollectionAssert.AreEqual(new[] { expected }, visible, expected);
                }
                if (!string.IsNullOrEmpty(shots))
                {
                    Capture(wheel.GetComponent<Camera>(), Path.Combine(shots, expected + ".png"));
                }
            }
        }
    }

    private static void SetTier(ToolWheel _wheel, string _tool, int _tier)
    {
        Type tool = typeof(ToolWheel).GetNestedType("ETool", Hidden);
        Type tier = typeof(ToolWheel).GetNestedType("ETier", Hidden);
        QuestCleanupDriver.Call(_wheel, "SetTier", Enum.Parse(tool, _tool), Enum.ToObject(tier, _tier));
    }

    // 씬의 다른 물건과 떨어진 바닥 위에서 아래를 내려다본다.
    private static ToolWheel Prepare()
    {
        var player = Object.FindAnyObjectByType<FirstPersonPlayer>();
        player.enabled = false;
        ToolWheel wheel = Object.FindAnyObjectByType<ToolWheel>();
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.transform.position = origin + Vector3.down * 0.55f;
        floor.transform.localScale = new Vector3(8f, 1f, 8f);
        wheel.transform.position = origin + Vector3.up * 1.6f;
        wheel.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        Physics.SyncTransforms();
        return wheel;
    }

    private static FloorDirt Dirt(Vector3 _position)
    {
        FloorDirt source = Object.FindObjectsByType<FloorDirt>(FindObjectsInactive.Include).Where(_dirt => QuestCleanupDriver.Read(_dirt, "residue").ToString() == "Dust" && _dirt.transform.position.x < origin.x * 0.5f).OrderBy(_dirt => _dirt.name).First();
        FloorDirt copy = Object.Instantiate(source, _position, source.transform.rotation);
        copy.gameObject.SetActive(true);
        return copy;
    }

    private static void Capture(Camera _camera, string _path)
    {
        var target = new RenderTexture(960, 540, 24);
        _camera.targetTexture = target;
        _camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(960, 540, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0f, 0f, 960f, 540f), 0, 0);
        File.WriteAllBytes(_path, image.EncodeToPNG());
        RenderTexture.active = null;
        _camera.targetTexture = null;
        target.Release();
    }

    // 휠 그림에는 위쪽에 투명한 여백이 있으므로 그림이 아니라 보이는 원의 중심으로 검사한다
    [TestCase(1920f, 1080f)]
    [TestCase(1280f, 1024f)]
    public void WheelIsCentredOnTheMousePin(float _width, float _height)
    {
        Rect area = (Rect)typeof(ToolWheel).GetMethod("WheelArea", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { _width, _height });
        for (int i = 0; i < 5; i++)
        {
            var face = new Texture2D(2, 2);
            face.LoadImage(System.IO.File.ReadAllBytes($"Assets/_Project/Features/Tools/UI/Wheel{i}.png"));
            Color32[] pixels = face.GetPixels32();
            int[] shown = Enumerable.Range(0, pixels.Length).Where(_pixel => pixels[_pixel].a > 128).ToArray();
            float x = (shown.Min(_pixel => _pixel % face.width) + shown.Max(_pixel => _pixel % face.width)) * 0.5f / face.width;
            float y = 1f - (shown[0] / face.width + shown[shown.Length - 1] / face.width) * 0.5f / face.height;
            Assert.AreEqual(_width * 0.5f, area.x + area.width * x, 3f, "Wheel" + i);
            Assert.AreEqual(_height * 0.5f, area.y + area.height * y, 3f, "Wheel" + i);
            Object.DestroyImmediate(face);
        }
    }
}
