using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class BakeryCeilingTests
{
    private const string House = "Assets/_Project/Art/House/";
    private const float SamePlane = 0.002f;

    // 의뢰용 벽과 마을용 벽은 서로 다른 메시라서 둘 다 확인한다.
    [TestCase("Bakehouse/Shell-0.asset")]
    [TestCase("OpenBakery/EntryWall0.asset")]
    public void PlasterDoesNotShareAFaceWithTheBeams(string _wall)
    {
        List<Bounds> plaster = Faces(_wall);
        List<Bounds> beams = Faces("Bakehouse/Ceiling-1.asset");
        Assert.That(plaster, Is.Not.Empty);
        Assert.That(beams, Is.Not.Empty);
        foreach (Bounds wall in plaster)
        {
            foreach (Bounds beam in beams)
            {
                bool level = Mathf.Abs(wall.center.z - beam.center.z) < SamePlane;
                float width = Mathf.Min(wall.max.x, beam.max.x) - Mathf.Max(wall.min.x, beam.min.x);
                float height = Mathf.Min(wall.max.y, beam.max.y) - Mathf.Max(wall.min.y, beam.min.y);
                Assert.That(level && width > 0.01f && height > 0.01f, Is.False, $"{_wall}의 회벽과 들보가 Z {wall.center.z:F3}에서 겹친다.");
            }
        }
    }

    [Test]
    public void SideBeamsReachThePlanks()
    {
        Vector3[] beams = Load("Bakehouse/Ceiling-2.asset").vertices;
        float planks = Load("Bakehouse/Ceiling-0.asset").bounds.min.y;
        float left = float.MinValue;
        float right = float.MinValue;
        foreach (Vector3 point in beams)
        {
            left = point.x < -4.6f ? Mathf.Max(left, point.y) : left;
            right = point.x > 4.6f ? Mathf.Max(right, point.y) : right;
        }

        Assert.That(left, Is.GreaterThan(planks));
        Assert.That(right, Is.GreaterThan(planks));
    }

    // 앞뒤를 향한 넓은 면만 모은다.
    private static List<Bounds> Faces(string _path)
    {
        Mesh mesh = Load(_path);
        Vector3[] points = mesh.vertices;
        int[] corners = mesh.triangles;
        List<Bounds> faces = new List<Bounds>();
        for (int i = 0; i < corners.Length; i += 3)
        {
            Bounds face = new Bounds(points[corners[i]], Vector3.zero);
            face.Encapsulate(points[corners[i + 1]]);
            face.Encapsulate(points[corners[i + 2]]);
            if (face.size.z < 0.0005f && face.size.x > 0.1f && face.size.y > 0.1f)
            {
                faces.Add(face);
            }
        }

        return faces;
    }

    private static Mesh Load(string _path)
    {
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(House + _path);
        Assert.That(mesh, Is.Not.Null, _path);
        return mesh;
    }
}
