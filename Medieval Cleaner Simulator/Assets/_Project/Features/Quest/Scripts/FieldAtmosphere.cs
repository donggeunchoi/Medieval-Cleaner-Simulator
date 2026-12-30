using UnityEngine;
using UnityEngine.Rendering;

// 야외 현장의 하늘과 안개, 환경광을 입장한 동안만 씬에 적용하고 떠날 때 마을의 설정을 되돌린다.
public sealed class FieldAtmosphere : MonoBehaviour, IFieldSceneBinding
{
    void IFieldSceneBinding.BindScene(Light _sun, Transform _eyes)
    {
        villageSun = _sun;
    }

    [SerializeField] private Material sky;
    [SerializeField] private Color ambient;
    [SerializeField] private Color fogColor;
    [SerializeField] private float fogStart;
    [SerializeField] private float fogEnd;
    // 마을과 함께 있는 씬에서만 연결한다. 두 햇빛이 겹치지 않게 현장에 있는 동안 끈다
    [SerializeField] private Light villageSun;

    private Material previousSky;
    private AmbientMode previousAmbientMode;
    private Color previousAmbient;
    private SphericalHarmonicsL2 previousProbe;
    private bool previousFog;
    private FogMode previousFogMode;
    private Color previousFogColor;
    private float previousFogStart;
    private float previousFogEnd;

    private void OnEnable()
    {
        previousSky = RenderSettings.skybox;
        previousAmbientMode = RenderSettings.ambientMode;
        previousAmbient = RenderSettings.ambientLight;
        previousProbe = RenderSettings.ambientProbe;
        previousFog = RenderSettings.fog;
        previousFogMode = RenderSettings.fogMode;
        previousFogColor = RenderSettings.fogColor;
        previousFogStart = RenderSettings.fogStartDistance;
        previousFogEnd = RenderSettings.fogEndDistance;

        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;
        if (villageSun)
        {
            villageSun.enabled = false;
        }
    }

    private void OnDisable()
    {
        RenderSettings.skybox = previousSky;
        RenderSettings.ambientLight = previousAmbient;
        RenderSettings.ambientMode = previousAmbientMode;
        RenderSettings.ambientProbe = previousProbe;
        RenderSettings.fog = previousFog;
        RenderSettings.fogMode = previousFogMode;
        RenderSettings.fogColor = previousFogColor;
        RenderSettings.fogStartDistance = previousFogStart;
        RenderSettings.fogEndDistance = previousFogEnd;
        if (villageSun)
        {
            villageSun.enabled = true;
        }
    }
}
