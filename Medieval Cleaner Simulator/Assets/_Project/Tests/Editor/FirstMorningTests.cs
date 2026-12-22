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

            var property = data.GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference)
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
    public void OnlyMainIsIncludedInBuildOfTheTwoTutorialScenes()
    {
        var paths = EditorBuildSettings.scenes.Where(_scene => _scene.enabled).Select(_scene => _scene.path);
        Assert.That(paths, Does.Contain(Main));
        Assert.That(paths, Does.Not.Contain(Tutorial));
    }
}
