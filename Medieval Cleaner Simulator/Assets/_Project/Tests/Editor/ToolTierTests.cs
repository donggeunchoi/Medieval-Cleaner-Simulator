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
    public IEnumerator FloorFeedbackFollowsContact()
    {
        EditorSceneManager.OpenScene(Scene);
        yield return new EnterPlayMode();
        float previous = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f / 60f;
            yield return NextContactFrame();
            yield return CheckContact();
        }
        finally
        {
            Time.captureDeltaTime = previous;
        }
        yield return new ExitPlayMode();
    }

    private static IEnumerator CheckContact()
    {
        ToolWheel wheel = Prepare();
        PlayerHands hands = wheel.GetComponent<PlayerHands>();
        hands.enabled = false;
        var grip = (Transform)QuestCleanupDriver.Read(hands, "broomGrip");
        var sounds = QuestCleanupDriver.Read(wheel, "sounds");
        var source = (AudioSource)QuestCleanupDriver.Read(sounds, "source");
        var broom = (AudioClip)QuestCleanupDriver.Read(sounds, "broom");
        Assert.IsNotNull(broom);
        float[] durations = { 3f, 2f, 1.5f, 1f };
        int[] rates = { 5, 15, 30, 60, 90 };
        foreach (int rate in rates)
        {
            Time.captureDeltaTime = 1f / rate;
            yield return NextContactFrame();
            for (int tier = 0; tier < durations.Length; tier++)
            {
                SetTier(wheel, "Broom", tier);
                float distance = tier % 2 == 0 ? 1.2f : 1.9f;
                Vector3 target = origin + Vector3.forward * distance;
                var dirt = Dirt(target);
                wheel.transform.LookAt(target);
                Physics.SyncTransforms();
                float elapsed = 0f;
                while (dirt.gameObject.activeSelf && elapsed < 4f)
                {
                    var ray = new Ray(wheel.transform.position, wheel.transform.forward);
                    Assert.IsTrue(Physics.Raycast(ray, out var hit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide));
                    Assert.AreSame(dirt.gameObject, hit.collider.gameObject);
                    float before = QuestCleanupDriver.ProgressOf(dirt);
                    QuestCleanupDriver.Call(wheel, "Sweep", grip, true);
                    elapsed += Time.deltaTime;
                    float progress = QuestCleanupDriver.ProgressOf(dirt);
                    int contact = (int)QuestCleanupDriver.Read(sounds, "contactFrame");
                    Assert.AreEqual(progress > before, contact == Time.frameCount);
                    Assert.AreEqual(Mathf.Clamp01((elapsed - 0.15f) / durations[tier]), progress, 0.0001f, $"{tiers[tier]} {rate} FPS {elapsed}");
                    if (progress > before)
                    {
                        Assert.AreSame(broom, source.clip);
                        Vector3 tip = grip.TransformPoint(Vector3.down * 0.75f);
                        Assert.AreEqual(origin.y - 0.05f + 0.03f, tip.y, 0.005f);
                        Assert.AreEqual(hit.point.z, tip.z, 0.005f);
                        Assert.LessOrEqual(Mathf.Abs(hit.point.x - tip.x), 0.121f);
                    }
                    yield return NextContactFrame();
                }
                Assert.IsFalse(dirt.gameObject.activeSelf);
                Assert.AreEqual(durations[tier] + 0.15f, elapsed, 1.1f / rate);
                QuestCleanupDriver.Call(wheel, "EndStroke");
            }
        }

        Time.captureDeltaTime = 1f / 60f;
        yield return NextContactFrame();
        SetTier(wheel, "Broom", 1);
        var first = Dirt(origin + Vector3.forward * 1.8f);
        var second = Dirt(origin + Vector3.forward * 0.6f);
        Physics.SyncTransforms();
        wheel.transform.LookAt(first.transform.position);
        for (int i = 0; i < 24; i++)
        {
            QuestCleanupDriver.Call(wheel, "Sweep", grip, true);
            yield return NextContactFrame();
        }
        float saved = QuestCleanupDriver.ProgressOf(first);
        Assert.Greater(saved, 0f);
        wheel.transform.LookAt(second.transform.position);
        for (int i = 0; i < 20; i++)
        {
            float before = QuestCleanupDriver.ProgressOf(second);
            QuestCleanupDriver.Call(wheel, "Sweep", grip, true);
            float change = QuestCleanupDriver.ProgressOf(second) - before;
            Assert.LessOrEqual(change, Time.deltaTime / 2f + 0.00001f);
            if (i == 0)
            {
                Assert.AreEqual(0f, change);
            }
            yield return NextContactFrame();
        }
        Assert.Greater(QuestCleanupDriver.ProgressOf(second), 0f);
        Assert.AreEqual(saved, QuestCleanupDriver.ProgressOf(first));
        QuestCleanupDriver.Call(wheel, "EndStroke");
        first.gameObject.SetActive(false);
        second.gameObject.SetActive(false);
        SetTier(wheel, "Broom", 0);

        Type kind = typeof(ToolWheel).GetNestedType("ETool", Hidden);
        QuestCleanupDriver.Call(hands, "Equip", Enum.Parse(kind, "Mop"));
        var mop = (Transform)QuestCleanupDriver.Read(wheel, "mopGrip");
        var head = (Transform)QuestCleanupDriver.Read(wheel, "mopHead");
        var hand = (Transform)QuestCleanupDriver.Read(wheel, "mopHand");
        Vector3 handRest = hand.localPosition;
        Quaternion rest = head.localRotation;
        var mud = Object.FindObjectsByType<FloorDirt>(FindObjectsInactive.Include).First(_dirt => QuestCleanupDriver.Read(_dirt, "residue").ToString() == "Mud");
        var mark = Object.Instantiate(mud, origin + Vector3.forward * 1.2f, mud.transform.rotation);
        mark.gameObject.SetActive(true);
        wheel.transform.LookAt(mark.transform.position);
        Physics.SyncTransforms();
        for (int i = 0; i < 30; i++)
        {
            QuestCleanupDriver.Call(wheel, "Sweep", mop, true);
            yield return NextContactFrame();
        }
        Assert.Greater(QuestCleanupDriver.ProgressOf(mark), 0f);
        Assert.AreSame(QuestCleanupDriver.Read(sounds, "mop"), source.clip);
        Assert.Less(Vector3.Distance(head.position, mark.transform.position), 0.2f);
        Assert.Greater(hand.localPosition.y, handRest.y);
        var arm = QuestCleanupDriver.Read(Object.FindAnyObjectByType<FirstPersonArms>(), "left");
        var wrist = (Transform)QuestCleanupDriver.Read(arm, "hand");
        Vector3 center = wrist.TransformPoint((Vector3)QuestCleanupDriver.Read(arm, "gripCenter"));
        Assert.Less(Vector3.Distance(center, hand.position), 0.01f, "대걸레를 잡은 손이 자루에서 벗어났다");
        float stopped = QuestCleanupDriver.ProgressOf(mark);
        for (int i = 0; i < 24; i++)
        {
            QuestCleanupDriver.Call(wheel, "Sweep", mop, false);
            yield return NextContactFrame();
        }
        Assert.AreEqual(stopped, QuestCleanupDriver.ProgressOf(mark));
        Assert.Less(Quaternion.Angle(rest, head.localRotation), 0.1f);
        Assert.AreEqual(handRest, hand.localPosition);

        // 기울어진 상판에 걸레가 붙고 같은 위치의 벽은 닦지 않아야 한다.
        var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ramp.transform.position = origin + Vector3.right * 1.3f + Vector3.up * 0.45f;
        ramp.transform.localScale = new Vector3(1f, 0.1f, 1f);
        ramp.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
        wheel.transform.LookAt(ramp.transform.position);
        Physics.SyncTransforms();
        for (int i = 0; i < 16; i++)
        {
            QuestCleanupDriver.Call(wheel, "Sweep", mop, true);
            yield return NextContactFrame();
        }
        Assert.Less(Vector3.Angle(head.up, ramp.transform.up), 0.2f);
        Assert.AreEqual(0.13f, Vector3.Dot(head.position - ramp.transform.position, ramp.transform.up), 0.005f);
        QuestCleanupDriver.Call(wheel, "EndStroke");
        ramp.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
        mark.transform.position = ramp.transform.position + Vector3.right * 0.12f;
        SetTier(wheel, "Mop", 3);
        Physics.SyncTransforms();
        for (int i = 0; i < 16; i++)
        {
            QuestCleanupDriver.Call(wheel, "Sweep", mop, true);
            yield return NextContactFrame();
        }
        Assert.AreEqual(stopped, QuestCleanupDriver.ProgressOf(mark));
        QuestCleanupDriver.Call(wheel, "EndStroke");
        ramp.SetActive(false);

        // 걸레보다 좁은 상판에는 양끝이 걸리지 않으므로 오염이 줄지 않는다.
        ramp.transform.rotation = Quaternion.identity;
        ramp.transform.localScale = new Vector3(0.22f, 0.1f, 1f);
        ramp.SetActive(true);
        mark.transform.position = ramp.transform.position + Vector3.up * 0.05f;
        wheel.transform.LookAt(mark.transform.position);
        Physics.SyncTransforms();
        Assert.IsTrue(Physics.Raycast(wheel.transform.position, wheel.transform.forward, out var edge, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide));
        Assert.AreSame(mark.gameObject, edge.collider.gameObject);
        for (int i = 0; i < 18; i++)
        {
            QuestCleanupDriver.Call(wheel, "Sweep", mop, true);
            yield return NextContactFrame();
        }
        Assert.AreEqual(stopped, QuestCleanupDriver.ProgressOf(mark));
        QuestCleanupDriver.Call(wheel, "EndStroke");
        ramp.SetActive(false);

        QuestCleanupDriver.Call(sounds, "Pickup");
        Assert.AreSame(QuestCleanupDriver.Read(sounds, "pickup"), source.clip);
        Assert.IsFalse(source.loop);
        yield return NextContactFrame();
        source.timeSamples = source.clip.samples / 2;
        QuestCleanupDriver.Call(sounds, "Pickup");
        Assert.GreaterOrEqual(source.timeSamples, source.clip.samples / 2, "앞 수거음의 잔향이 잘렸다");
        Assert.AreEqual(Time.frameCount, QuestCleanupDriver.Read(sounds, "contactFrame"));
    }

    // 편집기 코루틴은 게임 한 프레임에 여러 번 진행될 수 있다.
    private static IEnumerator NextContactFrame()
    {
        int frame = Time.frameCount;
        double deadline = Time.realtimeSinceStartupAsDouble + 5d;
        while (Time.frameCount == frame && Time.realtimeSinceStartupAsDouble < deadline)
        {
            yield return null;
        }
        Assert.Greater(Time.frameCount, frame, "청소 접촉 검사 중 게임 프레임 정지");
    }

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
