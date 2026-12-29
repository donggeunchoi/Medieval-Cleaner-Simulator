using UnityEngine;

// 공통 오염의 종류별 그림을 그린다. 좌표는 판의 중심이 0이고 가장자리가 0.5다.
internal static class DirtPatterns
{
    private static readonly Vector3[][] waterPools =
    {
        new[] { new Vector3(-0.08f, 0.02f, 0.25f), new Vector3(0.17f, -0.05f, 0.17f), new Vector3(0.05f, 0.2f, 0.12f), new Vector3(0.36f, 0.16f, 0.035f) },
        new[] { new Vector3(-0.3f, 0.24f, 0.12f), new Vector3(-0.17f, 0.12f, 0.09f), new Vector3(-0.03f, 0.04f, 0.08f), new Vector3(0.1f, -0.06f, 0.1f), new Vector3(0.24f, -0.2f, 0.16f) },
        new[] { new Vector3(-0.24f, 0.17f, 0.15f), new Vector3(0.2f, 0.24f, 0.09f), new Vector3(0.17f, -0.16f, 0.18f), new Vector3(-0.2f, -0.24f, 0.08f), new Vector3(-0.02f, 0.02f, 0.03f) }
    };
    private static readonly Vector3[][] winePools =
    {
        new[] { new Vector3(-0.1f, -0.08f, 0.2f), new Vector3(0.08f, 0.06f, 0.15f), new Vector3(0.23f, 0.17f, 0.07f), new Vector3(0.33f, 0.27f, 0.03f), new Vector3(-0.3f, 0.12f, 0.03f), new Vector3(0.24f, -0.12f, 0.025f) },
        new[] { new Vector3(-0.34f, 0f, 0.08f), new Vector3(-0.2f, 0.03f, 0.06f), new Vector3(-0.07f, 0f, 0.075f), new Vector3(0.07f, -0.05f, 0.09f), new Vector3(0.22f, -0.03f, 0.13f), new Vector3(0.2f, 0.15f, 0.05f), new Vector3(0.3f, -0.2f, 0.04f) },
        new[] { new Vector3(0.3f, 0.28f, 0.025f), new Vector3(0.34f, 0.17f, 0.014f), new Vector3(-0.32f, -0.26f, 0.03f), new Vector3(-0.24f, -0.33f, 0.016f), new Vector3(0.05f, 0.35f, 0.018f) }
    };
    private static readonly Vector3[][] slopPools =
    {
        new[] { new Vector3(-0.09f, 0.04f, 0.23f), new Vector3(0.17f, 0.02f, 0.14f), new Vector3(0.31f, -0.05f, 0.07f), new Vector3(-0.02f, -0.24f, 0.09f), new Vector3(0.26f, 0.27f, 0.045f) },
        new[] { new Vector3(-0.02f, 0.3f, 0.09f), new Vector3(0.03f, 0.16f, 0.1f), new Vector3(-0.03f, 0f, 0.12f), new Vector3(0.02f, -0.18f, 0.18f), new Vector3(0.22f, -0.26f, 0.08f) },
        new[] { new Vector3(-0.18f, -0.1f, 0.19f), new Vector3(0.22f, 0.13f, 0.14f), new Vector3(-0.04f, 0.28f, 0.07f), new Vector3(0.24f, -0.24f, 0.06f) }
    };
    private static readonly Vector3[][] mossPatches =
    {
        new[] { new Vector3(-0.06f, 0.03f, 0.23f), new Vector3(0.17f, -0.07f, 0.17f), new Vector3(0.08f, 0.2f, 0.12f) },
        new[] { new Vector3(-0.4f, -0.1f, 0.045f), new Vector3(-0.28f, -0.05f, 0.07f), new Vector3(-0.14f, 0.02f, 0.05f), new Vector3(-0.02f, 0f, 0.08f), new Vector3(0.13f, 0.05f, 0.05f), new Vector3(0.25f, 0.12f, 0.075f), new Vector3(0.39f, 0.13f, 0.04f) },
        new[] { new Vector3(-0.24f, 0.22f, 0.1f), new Vector3(0.05f, 0.27f, 0.06f), new Vector3(0.25f, 0.1f, 0.11f), new Vector3(-0.08f, -0.02f, 0.08f), new Vector3(-0.27f, -0.2f, 0.07f), new Vector3(0.12f, -0.26f, 0.12f) }
    };
    private static readonly Vector3[][] waxDrops =
    {
        new[] { new Vector3(-0.1f, 0.05f, 0.12f), new Vector3(0.07f, -0.02f, 0.09f), new Vector3(0.21f, 0.12f, 0.055f), new Vector3(-0.23f, -0.13f, 0.05f), new Vector3(0.02f, -0.22f, 0.04f), new Vector3(0.27f, -0.12f, 0.03f), new Vector3(-0.05f, 0.27f, 0.035f), new Vector3(-0.31f, 0.17f, 0.025f) },
        new[] { new Vector3(0f, 0.04f, 0.27f), new Vector3(0.21f, -0.13f, 0.12f), new Vector3(-0.2f, -0.13f, 0.11f), new Vector3(0.3f, -0.3f, 0.03f), new Vector3(-0.33f, 0.22f, 0.03f), new Vector3(0.02f, -0.32f, 0.045f) },
        new[] { new Vector3(-0.38f, -0.2f, 0.04f), new Vector3(-0.27f, -0.13f, 0.055f), new Vector3(-0.15f, -0.09f, 0.035f), new Vector3(-0.04f, 0.01f, 0.06f), new Vector3(0.09f, 0.04f, 0.04f), new Vector3(0.18f, 0.13f, 0.05f), new Vector3(0.3f, 0.16f, 0.03f), new Vector3(0.38f, 0.26f, 0.04f) }
    };
    private static readonly Vector3[][] greaseDrops =
    {
        new[] { new Vector3(-0.07f, 0f, 0.22f), new Vector3(0.15f, 0.09f, 0.15f), new Vector3(0.3f, -0.18f, 0.04f), new Vector3(0.22f, -0.27f, 0.025f), new Vector3(-0.32f, 0.2f, 0.03f) },
        new[] { new Vector3(-0.22f, 0.3f, 0.07f), new Vector3(-0.02f, 0.32f, 0.09f), new Vector3(0.2f, 0.29f, 0.075f) },
        new[] { new Vector3(-0.2f, 0.2f, 0.055f), new Vector3(0.02f, 0.28f, 0.03f), new Vector3(0.22f, 0.2f, 0.07f), new Vector3(-0.32f, -0.02f, 0.035f), new Vector3(-0.08f, 0.04f, 0.075f), new Vector3(0.14f, -0.03f, 0.04f), new Vector3(0.33f, -0.06f, 0.03f), new Vector3(-0.2f, -0.22f, 0.065f), new Vector3(0.04f, -0.24f, 0.045f), new Vector3(0.24f, -0.27f, 0.055f), new Vector3(-0.02f, -0.36f, 0.02f) }
    };

    internal static Color Sample(FloorDirt.EResidue _residue, int _variation, Vector2 _point, float _grain, float _clump)
    {
        Color color = _residue switch
        {
            FloorDirt.EResidue.Water => Water(_variation, _point, _clump),
            FloorDirt.EResidue.Wine => Wine(_variation, _point, _grain, _clump),
            FloorDirt.EResidue.Slop => Slop(_variation, _point, _grain, _clump),
            FloorDirt.EResidue.Moss => Moss(_variation, _point, _grain, _clump),
            FloorDirt.EResidue.Wax => Wax(_variation, _point, _clump),
            FloorDirt.EResidue.Rust => Rust(_variation, _point, _grain, _clump),
            FloorDirt.EResidue.Soot => Soot(_variation, _point, _grain, _clump),
            FloorDirt.EResidue.Grease => Grease(_variation, _point, _grain, _clump),
            FloorDirt.EResidue.Handprints => Handprints(_variation, _point, _grain, _clump, new Color32(48, 33, 21, 255), new Color32(96, 69, 44, 255)),
            FloorDirt.EResidue.BlueHandprints => Handprints(_variation, _point, _grain, _clump, new Color32(20, 52, 132, 255), new Color32(46, 98, 188, 255)),
            FloorDirt.EResidue.SnoutPrints => SnoutPrints(_variation, _point, _grain, _clump),
            _ => Color.clear
        };
        // 판의 네모난 경계가 드러나지 않게 가장자리를 비운다.
        color.a *= Mathf.Clamp01((0.495f - Mathf.Max(Mathf.Abs(_point.x), Mathf.Abs(_point.y))) * 30f);
        return color;
    }




    private static Color Water(int _variation, Vector2 _point, float _clump)
    {
        float ripple = Mathf.PerlinNoise(_point.x * 7f + 30f + _variation * 5f, _point.y * 7f + 30f);
        float distance = Pool(_point, waterPools[_variation], 0.07f) + (ripple - 0.5f) * 0.05f;
        float inside = Mathf.Clamp01(-distance * 110f);
        // 물은 바닥을 어둡게 비추고 가장자리와 물결에서만 밝게 빛난다.
        float rim = Mathf.Clamp01(1f - Mathf.Abs(distance + 0.011f) * 130f);
        float glint = Mathf.Clamp01(1f - Mathf.Abs(Mathf.PerlinNoise(_point.x * 4f + 11f, _point.y * 11f + 11f + _variation) - 0.62f) * 26f) * Mathf.Clamp01(-distance * 22f - 0.5f);
        Color water = Color.Lerp(new Color32(52, 74, 88, 255), new Color32(88, 118, 134, 255), _clump);
        water = Color.Lerp(water, new Color32(226, 240, 246, 255), Mathf.Max(rim * 0.55f, glint * 0.8f));
        water.a = inside * Mathf.Lerp(0.5f, 0.85f, Mathf.Max(rim * 0.6f, glint));
        return water;
    }

    private static Color Wine(int _variation, Vector2 _point, float _grain, float _clump)
    {
        float distance = Pool(_point, winePools[_variation], 0.035f);
        if (_variation == 2)
        {
            // 잔 바닥이 남긴 두 고리. 한쪽이 옅어지며 끊긴다.
            float first = Mathf.Abs((_point - new Vector2(-0.09f, 0.05f)).magnitude - 0.2f) - 0.021f + (_clump - 0.45f) * 0.035f;
            float second = Mathf.Abs((_point - new Vector2(0.15f, -0.13f)).magnitude - 0.2f) - 0.014f + (_clump - 0.4f) * 0.045f;
            distance = Mathf.Min(distance, Mathf.Min(first, second));
        }
        else
        {
            distance += (_clump - 0.5f) * 0.045f;
        }
        float rim = Mathf.Clamp01(1f - Mathf.Abs(distance + 0.008f) * 95f);
        Color wine = Color.Lerp(new Color32(74, 12, 38, 255), new Color32(116, 22, 54, 255), _clump);
        wine = Color.Lerp(wine, new Color32(40, 5, 22, 255), rim * 0.75f);
        float sheen = Mathf.Clamp01(1f - Mathf.Abs(Mathf.PerlinNoise(_point.x * 5f + 70f, _point.y * 12f + 70f) - 0.63f) * 28f) * Mathf.Clamp01(-distance * 16f - 0.5f);
        wine = Color.Lerp(wine, new Color32(214, 146, 166, 255), sheen * 0.55f);
        wine.a = Mathf.Clamp01(-distance * 120f) * (0.86f + 0.14f * _grain);
        return wine;
    }

    private static Color Slop(int _variation, Vector2 _point, float _grain, float _clump)
    {
        float distance = Pool(_point, slopPools[_variation], 0.06f) + (_clump - 0.5f) * 0.08f + (_grain - 0.5f) * 0.012f;
        float murk = Mathf.PerlinNoise(_point.x * 9f + 50f, _point.y * 9f + 50f + _variation * 7f);
        Color slop = Color.Lerp(new Color32(66, 64, 34, 255), new Color32(120, 112, 62, 255), murk);
        // 떠 있는 찌꺼기와 가장자리에 모인 거품
        float scraps = Mathf.Clamp01((Mathf.PerlinNoise(_point.x * 44f + 90f, _point.y * 44f + 90f) - 0.7f) * 16f);
        slop = Color.Lerp(slop, new Color32(44, 34, 19, 255), scraps * 0.85f);
        float foam = Mathf.Clamp01((_grain - 0.5f) * 6f) * Mathf.Clamp01(1f - Mathf.Abs(distance + 0.026f) * 42f);
        slop = Color.Lerp(slop, new Color32(190, 184, 140, 255), foam * 0.7f);
        slop.a = Mathf.Clamp01(-distance * 90f) * 0.93f;
        return slop;
    }

    private static Color Moss(int _variation, Vector2 _point, float _grain, float _clump)
    {
        float distance = Pool(_point, mossPatches[_variation], 0.03f) + (_clump - 0.5f) * 0.1f + (_grain - 0.5f) * 0.05f;
        float tuft = Mathf.PerlinNoise(_point.x * 42f + 20f, _point.y * 42f + 20f + _variation * 3f);
        float light = tuft * 0.65f + _grain * 0.35f - Mathf.Clamp01(distance * 14f + 0.5f) * 0.25f;
        Color moss = Color.Lerp(new Color32(27, 44, 18, 255), new Color32(132, 157, 62, 255), light);
        moss.a = Mathf.Clamp01(-distance * 60f);
        return moss;
    }

    private static Color Wax(int _variation, Vector2 _point, float _clump)
    {
        Vector2 wobble = _point + new Vector2(_clump - 0.5f, Mathf.PerlinNoise(_point.x * 9f + 80f, _point.y * 9f + 80f) - 0.5f) * 0.03f;
        float height = 0f;
        Vector2 slope = Vector2.zero;
        foreach (Vector3 drop in waxDrops[_variation])
        {
            Vector2 offset = (wobble - (Vector2)drop) / drop.z;
            float dome = 1f - offset.sqrMagnitude;
            if (dome > 0f && dome * drop.z > height)
            {
                height = dome * drop.z;
                slope = offset * offset.sqrMagnitude;
            }
        }
        // 왼쪽 위에서 빛을 받는 볼록한 방울로 칠한다.
        float light = 0.76f + 0.3f * Vector2.Dot(slope, new Vector2(-0.6f, 0.8f));
        Color wax = Color.Lerp(new Color32(140, 112, 64, 255), new Color32(255, 246, 216, 255), light);
        wax.a = Mathf.Clamp01(height * 190f);
        return wax;
    }

    private static Color Rust(int _variation, Vector2 _point, float _grain, float _clump)
    {
        float distance = _variation switch
        {
            // 쇠테를 두른 통이 남긴 고리
            1 => Mathf.Abs(_point.magnitude - 0.33f) - 0.035f,
            // 못에서 아래로 흘러내린 줄
            2 => RustStreaks(_point),
            _ => new Vector2(_point.x * 0.9f, _point.y * 1.2f - _point.x * 0.25f).magnitude - 0.27f
        };
        distance += (_clump - 0.5f) * (_variation == 0 ? 0.2f : 0.06f) + (_grain - 0.5f) * 0.05f;
        Color rust = Color.Lerp(new Color32(84, 34, 16, 255), new Color32(196, 98, 36, 255), _grain * 0.6f + _clump * 0.4f);
        float stain = Mathf.Clamp01((0.05f - distance) * 9f) * 0.42f;
        rust.a = Mathf.Max(Mathf.Clamp01(-distance * 45f) * (0.7f + 0.3f * _grain), stain);
        return rust;
    }

    private static float RustStreaks(Vector2 _point)
    {
        float distance = 1f;
        for (int i = 0; i < 4; i++)
        {
            float x = -0.29f + i * 0.19f;
            float top = 0.33f - 0.05f * (i * 7 % 3);
            float length = 0.32f + 0.12f * (i * 5 % 4);
            float t = Mathf.Clamp01((top - _point.y) / length);
            Vector2 nearest = new Vector2(x + 0.012f * Mathf.Sin(t * 8f + i), top - t * length);
            distance = Mathf.Min(distance, (_point - nearest).magnitude - Mathf.Lerp(0.04f, 0.008f, Mathf.Sqrt(t)));
        }
        return distance;
    }

    private static Color Soot(int _variation, Vector2 _point, float _grain, float _clump)
    {
        float density;
        if (_variation == 1)
        {
            // 촛불 위로 번지는 연기 자국
            float rise = Mathf.Clamp01(_point.y + 0.46f);
            float width = Mathf.Lerp(0.03f, 0.31f, rise);
            density = Mathf.Clamp01(1.15f - Mathf.Abs(_point.x + 0.04f * Mathf.Sin(rise * 7f)) / width) * Mathf.Clamp01(1.12f - rise) * Mathf.Clamp01(rise * 14f) * 1.5f;
        }
        else if (_variation == 2)
        {
            // 소매로 문질러 옆으로 번진 자국
            float bend = _point.y + 0.35f * _point.x * _point.x - 0.02f;
            float streak = Mathf.PerlinNoise(_point.x * 3f + 40f, bend * 48f + 40f);
            density = Mathf.Clamp01((0.19f - Mathf.Abs(bend)) * 9f) * Mathf.Clamp01((0.45f - Mathf.Abs(_point.x)) * 5f) * Mathf.Clamp01(streak * 2.3f - 0.55f);
        }
        else
        {
            density = Mathf.Clamp01((0.42f - _point.magnitude + (_clump - 0.5f) * 0.12f) * 3f);
        }
        Color soot = Color.Lerp(new Color32(18, 17, 18, 255), new Color32(52, 48, 46, 255), _grain);
        soot.a = Mathf.Clamp01(density * (0.85f + 0.15f * _clump + 0.15f * _grain)) * 0.94f;
        return soot;
    }

    private static Color Grease(int _variation, Vector2 _point, float _grain, float _clump)
    {
        Vector3[] drops = greaseDrops[_variation];
        float distance = Pool(_point, drops, 0.03f);
        if (_variation == 1)
        {
            // 위에서 튄 기름이 벽을 타고 흘러내린다.
            foreach (Vector3 drop in drops)
            {
                float length = 0.35f + drop.z * 3f;
                float t = Mathf.Clamp01((drop.y - _point.y) / length);
                Vector2 nearest = new Vector2(drop.x + 0.01f * Mathf.Sin(t * 9f), drop.y - t * length);
                distance = Mathf.Min(distance, (_point - nearest).magnitude - (t > 0.97f ? 0.027f : Mathf.Lerp(0.032f, 0.015f, t)));
            }
        }
        distance += (_clump - 0.5f) * (_variation == 0 ? 0.07f : 0.02f);
        float edge = Mathf.Clamp01(1f - Mathf.Abs(distance + 0.007f) * 110f);
        float shine = Mathf.Clamp01(1f - Mathf.Abs(Mathf.PerlinNoise(_point.x * 9f + 15f, _point.y * 9f + 15f) - 0.6f) * 22f) * Mathf.Clamp01(-distance * 40f - 0.4f);
        Color grease = Color.Lerp(new Color32(112, 78, 22, 255), new Color32(172, 130, 48, 255), _clump);
        grease = Color.Lerp(grease, new Color32(76, 48, 14, 255), edge * 0.7f);
        grease = Color.Lerp(grease, new Color32(252, 236, 178, 255), shine * 0.75f);
        grease.a = Mathf.Clamp01(-distance * 110f) * (0.74f + 0.14f * _grain + 0.12f * edge);
        return grease;
    }

    private static Color Handprints(int _variation, Vector2 _point, float _grain, float _clump, Color _dark, Color _light)
    {
        float distance = _variation switch
        {
            1 => Mathf.Min(Hand((_point - new Vector2(-0.22f, 0.06f)) / 0.72f, 0.2f, 1f), Hand((_point - new Vector2(0.21f, -0.07f)) / 0.72f, -0.25f, -1f)) * 0.72f,
            2 => Hand((_point - new Vector2(0f, 0.15f)) / 0.8f, 0.1f, 1f) * 0.8f,
            _ => Hand(_point, -0.12f, 1f)
        };
        float print = Mathf.Clamp01((-distance + (_grain - 0.55f) * 0.03f) * 70f) * Mathf.Clamp01(0.35f + _clump * 0.75f + _grain * 0.2f);
        if (_variation == 2)
        {
            // 손이 미끄러지며 아래로 끌린 줄
            float streak = Mathf.PerlinNoise(_point.x * 46f + 25f, _point.y * 3f + 25f);
            float smear = Mathf.Clamp01((0.15f - Mathf.Abs(_point.x)) * 16f) * Mathf.Clamp01((0.14f - _point.y) * 12f) * Mathf.Clamp01((_point.y + 0.47f) * 3.2f);
            print = Mathf.Max(print, smear * Mathf.Clamp01(streak * 2.4f - 0.75f) * 0.85f);
        }
        Color dirt = Color.Lerp(_dark, _light, _grain);
        dirt.a = print * 0.92f;
        return dirt;
    }

    // 돼지가 코를 댄 자리. 둥근 코 안쪽에 콧구멍 두 개가 비어 있고, 2번은 비비며 옆으로 끌렸다.
    private static Color SnoutPrints(int _variation, Vector2 _point, float _grain, float _clump)
    {
        float tilt = (_variation - 1) * 0.22f;
        Vector2 snout = new Vector2(_point.x + _point.y * tilt, _point.y - _point.x * tilt);
        float distance = new Vector2(snout.x / 0.3f, snout.y / 0.23f).magnitude;
        float edge = (_grain - 0.5f) * 0.12f + (_clump - 0.5f) * 0.1f;
        float disc = Mathf.Clamp01((1f - distance + edge) * 14f) * Mathf.Clamp01(0.45f + distance * 0.5f + (_clump - 0.5f) * 0.5f);
        float nostril = new Vector2((Mathf.Abs(snout.x) - 0.105f) / 0.05f, (snout.y - 0.01f) / 0.085f).magnitude;
        float print = disc * Mathf.Clamp01((nostril - 0.9f) * 6f);
        if (_variation == 2)
        {
            float streak = Mathf.PerlinNoise(_point.x * 4f + 35f, _point.y * 44f + 35f);
            float smear = Mathf.Clamp01((0.13f - Mathf.Abs(_point.y)) * 18f) * Mathf.Clamp01(_point.x * 9f) * Mathf.Clamp01((0.47f - _point.x) * 7f);
            print = Mathf.Max(print, smear * Mathf.Clamp01(streak * 2.2f - 0.7f) * 0.7f);
        }
        Color mud = Color.Lerp(new Color32(84, 56, 38, 255), new Color32(140, 100, 72, 255), _grain);
        mud.a = print * 0.9f;
        return mud;
    }

    // 손바닥과 다섯 손가락. _side가 -1이면 반대쪽 손이다.
    private static float Hand(Vector2 _point, float _turn, float _side)
    {
        float cos = Mathf.Cos(_turn);
        float sin = Mathf.Sin(_turn);
        Vector2 p = new Vector2((_point.x * cos + _point.y * sin) * _side, _point.y * cos - _point.x * sin);
        float palm = (new Vector2(p.x / 0.14f, (p.y + 0.09f) / 0.155f).magnitude - 1f) * 0.13f;
        float distance = palm;
        for (int i = 0; i < 4; i++)
        {
            float x = -0.094f + i * 0.062f;
            float reach = 0.15f - 0.03f * Mathf.Abs(i - 1.6f);
            distance = Mathf.Min(distance, Capsule(p, new Vector2(x, 0.05f), new Vector2(x * 1.4f, 0.11f + reach), 0.031f));
        }
        return Mathf.Min(distance, Capsule(p, new Vector2(0.13f, -0.09f), new Vector2(0.23f, 0.03f), 0.034f));
    }

    private static float Capsule(Vector2 _point, Vector2 _from, Vector2 _to, float _radius)
    {
        Vector2 path = _to - _from;
        float t = Mathf.Clamp01(Vector2.Dot(_point - _from, path) / path.sqrMagnitude);
        return (_point - _from - path * t).magnitude - _radius;
    }

    // 원들을 부드럽게 이어 붙인 윤곽까지의 거리. 안쪽이 음수다.
    private static float Pool(Vector2 _point, Vector3[] _circles, float _blend)
    {
        float distance = 1f;
        foreach (Vector3 circle in _circles)
        {
            float next = (_point - (Vector2)circle).magnitude - circle.z;
            float overlap = Mathf.Max(_blend - Mathf.Abs(distance - next), 0f) / _blend;
            distance = Mathf.Min(distance, next) - overlap * overlap * _blend * 0.25f;
        }
        return distance;
    }

    // 흩어진 조각의 (x, y, 각도, 0~1 개성). 배열은 0 = 고르게, 1 = 한 방향 더미, 2 = 두 무더기다.
}
