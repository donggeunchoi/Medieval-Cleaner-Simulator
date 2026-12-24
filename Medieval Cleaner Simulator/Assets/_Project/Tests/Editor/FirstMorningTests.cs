using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class FirstMorningTests
{
    private const string Main = "Assets/_Project/Scenes/Main.unity";
    private const string Tutorial = "Assets/_Project/Scenes/TestScenes/Tutorial_Test.unity";

    [TestCase(Main)]
    [TestCase(Tutorial)]
    public void SceneHasOneConnectedTutorial(string _path)
    {
        var scene = EditorSceneManager.OpenPreviewScene(_path);
        try
        {
            var roots = scene.GetRootGameObjects();
            var morning = roots.SelectMany(_root => _root.GetComponentsInChildren<FirstMorning>(true)).Single();
            var player = roots.SelectMany(_root => _root.GetComponentsInChildren<FirstPersonPlayer>(true)).Single();
            var data = new SerializedObject(morning);
            Assert.AreEqual(player, data.FindProperty("movement").objectReferenceValue);
            var camera = (Camera)data.FindProperty("eyes").objectReferenceValue;
            Assert.AreEqual(camera, morning.GetComponentInChildren<Canvas>(true).worldCamera);
            Assert.AreEqual(camera.GetComponent<ToolWheel>(), data.FindProperty("wheel").objectReferenceValue);

            var loading = (QuestLoadingView)data.FindProperty("loading").objectReferenceValue;
            var layout = new SerializedObject(loading);
            var fill = (RectTransform)layout.FindProperty("fill").objectReferenceValue;
            var locations = layout.FindProperty("locations");
            Assert.AreEqual(16, locations.arraySize);
            var locationIds = new System.Collections.Generic.HashSet<string>();
            var images = new System.Collections.Generic.HashSet<Texture2D>();
            for (int i = 0; i < locations.arraySize; i++)
            {
                var pair = locations.GetArrayElementAtIndex(i);
                Assert.IsTrue(locationIds.Add(pair.FindPropertyRelative("letterId").stringValue), "로딩 의뢰 번호가 중복되었다");
                Assert.IsNotNull(pair.FindPropertyRelative("seal").objectReferenceValue);
                foreach (string key in new[] { "first", "second" })
                {
                    var texture = (Texture2D)pair.FindPropertyRelative(key).objectReferenceValue;
                    Assert.IsNotNull(texture);
                    Assert.IsTrue(images.Add(texture));
                }
            }
            CollectionAssert.IsSubsetOf(new[] { "11", "40" }, locationIds, "납골당과 양봉장 로딩을 모두 유지한다");
            var fade = (UnityEngine.UI.Image)data.FindProperty("fade").objectReferenceValue;
            Assert.IsFalse(loading.gameObject.activeSelf);
            Assert.AreEqual(fade.transform.parent, loading.transform.parent);
            Assert.Greater(loading.transform.GetSiblingIndex(), fade.transform.GetSiblingIndex());
            Assert.IsTrue(fill.IsChildOf(loading.transform));
            Assert.AreEqual(0f, fill.anchorMax.x);
            foreach (string label in new[] { "heading", "place", "story", "client", "status", "percent" })
            {
                var text = (UnityEngine.UI.Text)layout.FindProperty(label).objectReferenceValue;
                Assert.IsTrue(text.transform.IsChildOf(loading.transform));
            }

            var home = (GameObject)data.FindProperty("room").objectReferenceValue;
            var board = (Transform)data.FindProperty("board").objectReferenceValue;
            Assert.IsTrue(board.IsChildOf(home.transform));
            Assert.IsNotNull(board.GetComponent<MeshFilter>().sharedMesh);
            var location = (GameObject)data.FindProperty("destination").objectReferenceValue;
            var spawn = (Transform)data.FindProperty("arrival").objectReferenceValue;
            Assert.IsTrue(spawn.IsChildOf(location.transform));
            Assert.IsFalse(location.activeSelf);
            var letters = (TextAsset)data.FindProperty("letters").objectReferenceValue;
            var id = data.FindProperty("letterId").stringValue;
            var offer = QuestLetterReader.Read(letters.text).Single(_letter => _letter.Id == id);
            Assert.AreEqual("남문 마구간", offer.Place);
            var trail = data.FindProperty("hoofprints");
            Assert.AreEqual(6, trail.arraySize);
            var marks = Enumerable.Range(0, trail.arraySize)
                .Select(_index => (FloorDirt)trail.GetArrayElementAtIndex(_index).objectReferenceValue).ToArray();
            Assert.AreEqual(6, marks.Distinct().Count());
            Assert.IsTrue(marks.All(_mark => _mark.transform.IsChildOf(location.transform)));

            var frames = morning.GetComponentsInChildren<ForgeVector>(true);
            Assert.GreaterOrEqual(frames.Length, 8);
            foreach (var frame in frames)
            {
                var mesh = new SerializedObject(frame).FindProperty("geometry").objectReferenceValue as Mesh;
                Assert.IsNotNull(mesh, frame.name);
                Assert.Greater(mesh.vertexCount, 0, frame.name);
                Assert.IsFalse(frame.raycastTarget, frame.name);
            }
            foreach (var label in morning.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                Assert.IsNotNull(label.font, label.name);
            }

            var property = data.GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference && property.propertyPath != "onFinished.m_PersistentCalls.m_Calls.Array.data[0].m_Arguments.m_ObjectArgument")
                {
                    Assert.IsTrue(property.objectReferenceValue != null, property.propertyPath);
                }
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    [Test]
    public void MainConnectsTheExistingPlayerToTheVillageAfterTheTutorial()
    {
        var scene = EditorSceneManager.OpenPreviewScene(Main);
        try
        {
            var roots = scene.GetRootGameObjects();
            var morning = roots.SelectMany(_root => _root.GetComponentsInChildren<FirstMorning>(true)).Single();
            var hud = roots.Single(_root => _root.name == "Forge HUD");
            Assert.IsFalse(hud.activeSelf);
            var callback = new SerializedObject(morning).FindProperty("onFinished.m_PersistentCalls.m_Calls");
            Assert.AreEqual(1, callback.arraySize);
            var call = callback.GetArrayElementAtIndex(0);
            Assert.AreEqual(hud, call.FindPropertyRelative("m_Target").objectReferenceValue);
            Assert.AreEqual("SetActive", call.FindPropertyRelative("m_MethodName").stringValue);
            Assert.AreEqual((int)UnityEngine.Events.PersistentListenerMode.Bool, call.FindPropertyRelative("m_Mode").intValue);
            Assert.IsTrue(call.FindPropertyRelative("m_Arguments.m_BoolArgument").boolValue);
            var player = roots.SelectMany(_root => _root.GetComponentsInChildren<FirstPersonPlayer>(true)).Single();
            var field = new SerializedObject(hud.GetComponent<FieldHudView>());
            Assert.AreEqual(player.transform, field.FindProperty("targets").GetArrayElementAtIndex(0).objectReferenceValue);
            var interaction = new SerializedObject(hud.GetComponent<VillageInteractionView>());
            Assert.AreEqual(player.GetComponentInChildren<Camera>().transform, interaction.FindProperty("eyes").objectReferenceValue);
            Assert.IsNotNull(interaction.FindProperty("board").objectReferenceValue);
            var products = interaction.FindProperty("products");
            var ids = interaction.FindProperty("itemIds");
            // 마을 상점 16종 뒤에는 실내 판매 2종만 연결한다.
            var mop = (Transform)interaction.FindProperty("mopDisplay").objectReferenceValue;
            Assert.AreEqual("Display Mop", mop.name);
            const int VillageGoods = 16;
            Assert.AreEqual(VillageGoods + 2, products.arraySize);
            Assert.AreEqual(products.arraySize, ids.arraySize);
            for (int i = 0; i < products.arraySize; i++)
            {
                var product = (Transform)products.GetArrayElementAtIndex(i).objectReferenceValue;
                Assert.AreEqual("Display " + ids.GetArrayElementAtIndex(i).stringValue, product.name);
                if (i >= VillageGoods)
                {
                    Assert.AreEqual("Goods", product.parent.name);
                    continue;
                }
                Assert.AreEqual("Tool shop", product.parent.name);
                Assert.LessOrEqual(Mathf.Abs(product.localPosition.x), 3f, product.name);
                Assert.LessOrEqual(Mathf.Abs(product.localPosition.z), 3f, product.name);
                Assert.AreEqual(1.55f, product.localPosition.y, 0.01f, product.name);
            }
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    [Test]
    public void OnlyMainIsIncludedInBuildOfTheTwoTutorialScenes()
    {
        var paths = EditorBuildSettings.scenes.Where(_scene => _scene.enabled).Select(_scene => _scene.path);
        Assert.That(paths, Does.Contain(Main));
        Assert.That(paths, Does.Not.Contain(Tutorial));
    }
}
