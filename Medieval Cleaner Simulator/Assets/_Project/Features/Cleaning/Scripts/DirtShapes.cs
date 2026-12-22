using UnityEngine;

// 같은 오염이 반복돼 보이지 않도록 FloorDirt의 모양 번호별 윤곽을 정한다. 좌표는 판의 중심이 0이다.
internal static class DirtShapes
{
    // 원은 (x, y, 반지름), 발자국은 (x, y, 좌우)다.
    private static readonly Vector3[] dustClumps = { new Vector3(-0.2f, 0.17f, 0.62f), new Vector3(0.22f, 0.06f, 0.55f), new Vector3(-0.04f, -0.25f, 0.5f) };
    private static readonly Vector3[] crustPatches = { new Vector3(-0.17f, 0.13f, 0.6f), new Vector3(0.16f, 0.2f, 0.36f), new Vector3(0.12f, -0.16f, 0.52f), new Vector3(-0.22f, -0.2f, 0.26f) };
    private static readonly Vector3[][] footprints =
    {
        new[] { new Vector3(-0.115f, -0.28f, -1f), new Vector3(0.115f, 0f, 1f), new Vector3(-0.115f, 0.28f, -1f) },
        new[] { new Vector3(-0.13f, -0.14f, -1f), new Vector3(0.15f, 0.13f, 1f) },
        new[] { new Vector3(0.13f, -0.24f, 1f), new Vector3(-0.17f, 0.25f, -1f) }
    };
    private static readonly Vector3[] freshSpatter = Spatter(11, 30, new Vector3(-0.2f, -0.16f, 0.13f), 0.62f, 0.05f);
    private static readonly Vector3[] freshDrips =
    {
        new Vector3(-0.27f, -0.25f, 0.13f), new Vector3(-0.14f, -0.13f, 0.07f), new Vector3(-0.02f, -0.07f, 0.085f), new Vector3(0.09f, 0.045f, 0.045f),
        new Vector3(0.17f, 0.09f, 0.06f), new Vector3(0.24f, 0.21f, 0.033f), new Vector3(0.31f, 0.25f, 0.042f), new Vector3(0.36f, 0.34f, 0.02f), new Vector3(0.03f, 0.1f, 0.014f), new Vector3(0.13f, -0.06f, 0.017f)
    };
    private static readonly Vector3[] driedSpatter = Spatter(23, 46, new Vector3(-0.3f, 0.05f, 0.06f), 0.05f, 0.036f);

    internal static Vector3[] Footprints(int _variation)
    {
        return footprints[_variation];
    }

    internal static float Dust(Vector2 _point, int _variation)
    {
        return _variation switch
        {
            // 빗자루에 밀려 활 모양으로 쌓인 먼지
            1 => new Vector2(_point.x * 0.95f, (_point.y + 0.8f * _point.x * _point.x - 0.07f) * 2.5f).magnitude,
            2 => Patches(_point, dustClumps),
            _ => _point.magnitude
        };
    }

    internal static float Crust(Vector2 _point, int _variation)
    {
        return _variation switch
        {
            // 젖은 그릇이나 통을 놓았던 자리의 고리
            1 => Mathf.Abs(_point.magnitude - 0.31f) * 2.6f + 0.17f,
            2 => Patches(_point, crustPatches),
            _ => new Vector2(_point.x, _point.y * 1.32f + _point.x * 0.34f).magnitude
        };
    }

    internal static float FreshBlood(Vector2 _point, int _variation)
    {
        return Nearest(_point, _variation == 1 ? freshSpatter : freshDrips);
    }

    internal static float DriedSpatter(Vector2 _point)
    {
        return Nearest(_point, driedSpatter);
    }

    // 여러 덩어리 중 가장 가까운 것의 상대 거리. 반지름 1이 판 하나 크기의 덩어리다.
    private static float Patches(Vector2 _point, Vector3[] _patches)
    {
        float distance = 1f;
        foreach (Vector3 patch in _patches)
        {
            distance = Mathf.Min(distance, (_point - (Vector2)patch).magnitude / patch.z);
        }
        return distance;
    }

    private static float Nearest(Vector2 _point, Vector3[] _drops)
    {
        float distance = 1f;
        foreach (Vector3 drop in _drops)
        {
            distance = Mathf.Min(distance, (_point - (Vector2)drop).magnitude - drop.z);
        }
        return distance;
    }

    // 한 지점에서 한쪽으로 튄 방울. 멀리 갈수록 넓게 퍼지고 작아진다.
    private static Vector3[] Spatter(int _seed, int _count, Vector3 _origin, float _direction, float _largest)
    {
        System.Random random = new System.Random(_seed);
        Vector3[] drops = new Vector3[_count];
        drops[0] = _origin;
        for (int i = 1; i < _count; i++)
        {
            float travel = Mathf.Lerp(_origin.z, 0.66f, (float)random.NextDouble());
            float angle = _direction + ((float)random.NextDouble() - (float)random.NextDouble()) * 0.75f;
            Vector2 position = (Vector2)_origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * travel;
            float size = _largest * Mathf.Lerp(1f, 0.3f, travel / 0.66f) * Mathf.Lerp(0.3f, 1f, (float)random.NextDouble());
            position = Vector2.ClampMagnitude(position, 0.46f - size);
            drops[i] = new Vector3(position.x, position.y, size);
        }
        return drops;
    }
}
