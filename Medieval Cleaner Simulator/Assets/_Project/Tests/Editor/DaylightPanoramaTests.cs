using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class DaylightPanoramaTests
{
    private const string QuestFolder = "Assets/_Project/Prefabs/Quest";
    private const string BackgroundPath = "Assets/_Project/Prefabs/Art/MapBackground.prefab";

    [TestCase("BlacksmithForgeField", "Town wall and street", "Daylight panorama")]
    [TestCase("EmbroideryWorkshopField", "Alley and neighbour roof", "Daylight panorama")]
    [TestCase("HarborInnField", "Sea and harbour town", "Daylight panorama")]
    [TestCase("RiverCooperageField", "River and far bank", "Daylight panorama")]
    [TestCase("FerrymanCottageField", "Night river and far bank", "River window parallax")]
    public void IndoorWindowsUsePanoramaWithExteriorModelDisabled(string _fieldName, string _exteriorName, string _panoramaName)
    {
        GameObject field = AssetDatabase.LoadAssetAtPath<GameObject>($"{QuestFolder}/{_fieldName}.prefab");
        Transform exterior = field.transform.Find(_exteriorName);
        Assert.IsNotNull(exterior);
        Assert.IsFalse(exterior.gameObject.activeSelf);
        Transform panorama = field.transform.Find(_panoramaName);
        Assert.IsNotNull(panorama);
        Assert.IsTrue(panorama.gameObject.activeSelf);
        Assert.AreEqual(BackgroundPath, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(panorama.gameObject));
        Assert.IsTrue(panorama.GetComponent<MeshRenderer>().enabled);
    }

    [Test]
    public void EnclosedCryptHasAnInactivePanoramaReadyForEditing()
    {
        GameObject field = AssetDatabase.LoadAssetAtPath<GameObject>($"{QuestFolder}/CathedralCryptField.prefab");
        Transform panorama = field.transform.Find("MapBackground");
        Assert.IsNotNull(panorama);
        Assert.IsFalse(panorama.gameObject.activeSelf);
        Assert.AreEqual(BackgroundPath, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(panorama.gameObject));
        Assert.AreEqual("M_Abbey", panorama.GetComponent<MeshRenderer>().sharedMaterial.name);
    }

    [TestCase("FerrymanCottageField", "River window parallax")]
    [TestCase("RiverCooperageField", "Daylight panorama")]
    public void InstantiatedFieldCarriesItsBackground(string _fieldName, string _backgroundName)
    {
        GameObject field = AssetDatabase.LoadAssetAtPath<GameObject>($"{QuestFolder}/{_fieldName}.prefab");
        Transform source = field.transform.Find(_backgroundName);
        Assert.IsNotNull(source);
        Assert.AreEqual(BackgroundPath, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(source.gameObject));
        GameObject instance = Object.Instantiate(field, new Vector3(4500f, 12f, -900f), Quaternion.Euler(0f, 90f, 0f));
        try
        {
            Transform view = instance.transform.Find(_backgroundName);
            Assert.IsNotNull(view);
            Assert.That(Vector3.Distance(instance.transform.InverseTransformPoint(view.position), source.localPosition), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(view.rotation, instance.transform.rotation * source.localRotation), Is.LessThan(0.01f));
            Assert.AreSame(source.GetComponent<MeshRenderer>().sharedMaterial, view.GetComponent<MeshRenderer>().sharedMaterial);
            Assert.AreSame(source.GetComponent<MeshFilter>().sharedMesh, view.GetComponent<MeshFilter>().sharedMesh);
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    [Test]
    public void DaylightFieldsShareFiveProjectedLandscapes()
    {
        string[] expected = { "03", "04", "07", "09", "12", "13", "16", "19", "21", "40", "53", "59", "64", "65", "66" };
        var found = new List<string>();
        var sources = new HashSet<QuestField>();
        var landscapes = new HashSet<Texture>();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { QuestFolder }))
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            QuestField field = prefab.GetComponent<QuestField>();
            if (!field)
            {
                continue;
            }
            QuestField source = PrefabUtility.GetCorrespondingObjectFromSource(field);
            if (!source)
            {
                source = field;
            }
            Assert.AreEqual(QuestField.MapOf(source.LetterId), QuestField.MapOf(field.LetterId), field.name);
            Transform vista = field.transform.Find("Daylight panorama");
            // 선택 조경의 직조 길드와 게시판의 시장 빵집은 서로 다른 66번 현장이다.
            bool needsPanorama = field.LetterId == "66"
                ? AssetDatabase.GetAssetPath(source.gameObject) == $"{QuestFolder}/BakeryField.prefab"
                : expected.Contains(field.LetterId);
            if (!needsPanorama)
            {
                Assert.IsNull(vista, field.name);
                continue;
            }
            Assert.IsNotNull(vista, field.name);
            Assert.AreEqual(BackgroundPath, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(vista.gameObject), field.name);
            Material material = vista.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.IsTrue(material.shader.isSupported, field.name);
            Assert.IsFalse(ShaderUtil.ShaderHasError(material.shader), field.name);
            Assert.AreEqual(1f, material.GetVector("_Daylight").x, field.name);
            Assert.AreEqual("Medieval/Landscape Parallax", material.shader.name, field.name);
            var texture = material.mainTexture as Texture2D;
            Assert.IsNotNull(texture, field.name);
            Assert.AreEqual(TextureWrapMode.Repeat, texture.wrapModeU, texture.name);
            Assert.AreEqual(TextureWrapMode.Clamp, texture.wrapModeV, texture.name);
            Assert.Greater(material.GetVector("_Projection").x, 0f);
            Assert.IsNull(vista.GetComponent<Collider>(), field.name);
            Assert.Greater(vista.GetComponent<MeshFilter>().sharedMesh.vertexCount, 0, field.name);
            landscapes.Add(texture);
            // 로딩 배리언트도 위에서 전부 검사하되 원본 현장 하나당 한 번만 집계한다.
            if (sources.Add(source))
            {
                found.Add(field.LetterId);
            }
        }
        CollectionAssert.AreEquivalent(expected, found);
        Assert.AreEqual(5, landscapes.Count);
    }
}
