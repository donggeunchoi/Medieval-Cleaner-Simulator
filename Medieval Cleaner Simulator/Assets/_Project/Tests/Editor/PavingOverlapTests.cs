using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 돌바닥 판이 같은 높이로 겹치면 화면에서 두 판이 번갈아 보이며 자글거린다. 야외 현장의 바닥 모델에 겹친 판이 없는지 확인한다.
public sealed class PavingOverlapTests
{
    private const string Folder = "Assets/_Project/Art/House/";
    private const float SameHeight = 0.006f;
    private const float UpFacing = 0.9f;
    private const float GroundWidth = 8f;
    private const float CornerInset = 0.15f;
    private const float Weld = 10000f;

    [TestCase("KnightYard/SM_YardPaving.fbx")]
    [TestCase("MonasteryApiary/SM_ApiaryPaving.fbx")]
    [TestCase("RoyalPlaza/SM_PlazaGround.fbx")]
    public void SlabsDoNotOverlap(string _model)
    {
        Mesh mesh = AssetDatabase.LoadAllAssetsAtPath(Folder + _model).OfType<Mesh>().Single();
        using Mesh.MeshDataArray read = MeshUtility.AcquireReadOnlyMeshData(mesh);
        using var points = new Unity.Collections.NativeArray<Vector3>(read[0].vertexCount, Unity.Collections.Allocator.Temp);
        read[0].GetVertices(points);
        var corners = new List<int>();
        for (int part = 0; part < read[0].subMeshCount; part++)
        {
            using var indices = new Unity.Collections.NativeArray<int>(read[0].GetSubMesh(part).indexCount, Unity.Collections.Allocator.Temp);
            read[0].GetIndices(indices, part);
            corners.AddRange(indices);
        }
        int[] slabs = Slabs(points.ToArray(), corners);
        var cells = new Dictionary<Vector2Int, List<int>>();
        var tops = new List<int>();
        for (int i = 0; i < corners.Count; i += 3)
        {
            Vector3 a = points[corners[i]];
            Vector3 b = points[corners[i + 1]];
            Vector3 c = points[corners[i + 2]];
            Vector3 low = Vector3.Min(a, Vector3.Min(b, c));
            Vector3 high = Vector3.Max(a, Vector3.Max(b, c));
            // 판 아래에 깔린 넓은 땅은 겹침으로 보지 않는다
            if (Vector3.Cross(b - a, c - a).normalized.y < UpFacing || high.x - low.x > GroundWidth || high.z - low.z > GroundWidth)
            {
                continue;
            }
            tops.Add(i);
            for (int x = Mathf.FloorToInt(low.x); x <= Mathf.FloorToInt(high.x); x++)
            {
                for (int z = Mathf.FloorToInt(low.z); z <= Mathf.FloorToInt(high.z); z++)
                {
                    var cell = new Vector2Int(x, z);
                    if (!cells.TryGetValue(cell, out List<int> held))
                    {
                        cells[cell] = held = new List<int>();
                    }
                    held.Add(i);
                }
            }
        }
        Assert.IsNotEmpty(tops);
        var bad = new List<Vector3>();
        foreach (int i in tops)
        {
            Vector3 a = points[corners[i]];
            Vector3 b = points[corners[i + 1]];
            Vector3 c = points[corners[i + 2]];
            Vector3 middle = (a + b + c) / 3f;
            foreach (Vector3 spot in new[] { middle, Vector3.Lerp(a, middle, CornerInset), Vector3.Lerp(b, middle, CornerInset), Vector3.Lerp(c, middle, CornerInset) })
            {
                if (cells.TryGetValue(new Vector2Int(Mathf.FloorToInt(spot.x), Mathf.FloorToInt(spot.z)), out List<int> held) && held.Any(_other => slabs[_other / 3] != slabs[i / 3] && Covers(points[corners[_other]], points[corners[_other + 1]], points[corners[_other + 2]], spot)))
                {
                    bad.Add(spot);
                }
            }
        }
        Assert.IsEmpty(bad, "겹친 판: " + string.Join(", ", bad.Take(5)));
    }

    // 꼭짓점 위치가 이어진 삼각형끼리 같은 판으로 묶는다
    private static int[] Slabs(Vector3[] _points, List<int> _corners)
    {
        var ids = new Dictionary<Vector3Int, int>();
        int[] spots = _points.Select(_point =>
        {
            Vector3Int key = Vector3Int.RoundToInt(_point * Weld);
            if (!ids.TryGetValue(key, out int id))
            {
                ids[key] = id = ids.Count;
            }
            return id;
        }).ToArray();
        int[] parents = Enumerable.Range(0, ids.Count).ToArray();
        int Root(int _spot)
        {
            while (parents[_spot] != _spot)
            {
                parents[_spot] = parents[parents[_spot]];
                _spot = parents[_spot];
            }
            return _spot;
        }
        for (int i = 0; i < _corners.Count; i += 3)
        {
            parents[Root(spots[_corners[i + 1]])] = Root(spots[_corners[i]]);
            parents[Root(spots[_corners[i + 2]])] = Root(spots[_corners[i]]);
        }
        return Enumerable.Range(0, _corners.Count / 3).Select(_face => Root(spots[_corners[_face * 3]])).ToArray();
    }

    private static bool Covers(Vector3 _a, Vector3 _b, Vector3 _c, Vector3 _spot)
    {
        float Side(Vector3 _from, Vector3 _to) => (_to.x - _from.x) * (_spot.z - _from.z) - (_to.z - _from.z) * (_spot.x - _from.x);
        float ab = Side(_a, _b);
        float bc = Side(_b, _c);
        float ca = Side(_c, _a);
        return Mathf.Abs((_a.y + _b.y + _c.y) / 3f - _spot.y) < SameHeight && ((ab > 0f && bc > 0f && ca > 0f) || (ab < 0f && bc < 0f && ca < 0f));
    }
}
