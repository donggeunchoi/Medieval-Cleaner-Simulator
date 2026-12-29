using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

public sealed class OldAbbeyTests
{
    private CharacterController player;
    private Transform abbey;

    [SetUp]
    public void OpenAbbey()
    {
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/TestScenes/OldAbbey_Test.unity");
        player = Object.FindFirstObjectByType<CharacterController>();
        abbey = scene.GetRootGameObjects().Single(_go => _go.name == "OldAbbey").transform;
        Physics.SyncTransforms();
    }

    [Test]
    public void FishTrailLeadsToKitchenAndGalleryFormsALoop()
    {
        Assert.AreEqual(7, abbey.Find("WestGallery").childCount);
        Walk(-18.65f, 27);
        Walk(-18.65f, 18.45f);
        Walk(17.42f, 18.45f);
        Walk(17.42f, -18.45f);
        Walk(-18.65f, -18.45f);
    }

    [Test]
    public void GardenStepsAndAllEightWeedingPositionsAreReachable()
    {
        Walk(-18.65f, -2);
        Walk(-13, -2, -0.54f);
        Transform[] weeds = abbey.Find("Quest46Anchors").Cast<Transform>()
            .Where(_t => _t.name.StartsWith("Thistle")).ToArray();
        Assert.AreEqual(8, weeds.Length);
        foreach (float side in new[] { -1f, 1f })
        {
            float z = 2.1f * side;
            Walk(-13, z, -0.54f);
            foreach (Transform weed in weeds.Where(_t => _t.position.z * side > 0).OrderBy(_t => _t.position.x))
            {
                Assert.IsNotNull(weed.GetComponentInChildren<MeshRenderer>());
                Walk(weed.position.x, z, -0.54f);
            }
            Walk(-13, z, -0.54f);
        }
        Walk(-18.65f, 2);
    }

    [Test]
    public void WallsPillarsAndFurnitureBlockMovement()
    {
        Walk(-18.65f, -8);
        Push(Vector3.left);
        Assert.Greater(player.transform.position.x, -21.15f);
        Assert.Less(player.transform.position.x, -20f);
        Push(Vector3.right);
        Assert.Less(player.transform.position.x, -16.4f);
        Walk(-18.65f, -8);
        Walk(-18.65f, 27);
        Push(Vector3.forward);
        Assert.Less(player.transform.position.z, 30);
        Assert.Greater(player.transform.position.z, 27.2f);
    }

    [Test]
    public void MapMeshesHaveMaterials()
    {
        foreach (MeshRenderer renderer in abbey.GetComponentsInChildren<MeshRenderer>())
        {
            Assert.IsNotNull(renderer.GetComponent<MeshFilter>().sharedMesh, renderer.name);
            Assert.IsNotEmpty(renderer.sharedMaterials, renderer.name);
            foreach (Material material in renderer.sharedMaterials)
            {
                Assert.IsTrue(material && material.shader && material.shader.name != "Hidden/InternalErrorShader", renderer.name);
            }
        }
    }

    private void Push(Vector3 _direction)
    {
        for (int i = 0; i < 110; i++)
        {
            player.Move(_direction * 0.07f + Vector3.down * 0.06f);
        }
    }

    private void Walk(float _x, float _z, float _height = 0f)
    {
        Vector3 target = new Vector3(_x, _height, _z);
        Vector3 delta = target - player.transform.position;
        delta.y = 0;
        int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 0.065f));
        for (int i = 0; i < steps; i++)
        {
            player.Move(delta / steps + Vector3.down * 0.07f);
            Assert.Greater(player.transform.position.y, -0.65f, "바닥 아래로 떨어짐");
        }
        Assert.Less(Vector3.Distance(player.transform.position, target), 0.17f,
            $"목표 {target}, 도착 {player.transform.position}");
    }
}
