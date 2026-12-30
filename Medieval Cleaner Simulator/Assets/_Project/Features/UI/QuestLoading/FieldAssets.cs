using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// 프리팹이 직접 참조하는 자원과 활성화 시 만들어진 오염 텍스처를 한 번씩 확인한다.
internal sealed class FieldAssets
{
    private const int MaxChecksPerFrame = 32;
    private const double FrameBudget = 0.004;
    private static readonly int Surface = Shader.PropertyToID("_MainTex");
    private static readonly int Normal = Shader.PropertyToID("_DirtNormal");
    private readonly HashSet<Object> unique = new HashSet<Object>();
    private readonly List<Object> pending = new List<Object>();
    private readonly List<Material> materials = new List<Material>();
    private readonly List<Texture2D> requests = new List<Texture2D>();
    private readonly List<Renderer> renderers = new List<Renderer>();
    private readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
    private readonly List<MeshFilter> filters = new List<MeshFilter>();
    private readonly List<AudioSource> audioSources = new List<AudioSource>();
    private readonly List<Light> lights = new List<Light>();
    private IEnumerator<Object> collecting;
    private int cursor;

    internal bool Failed { get; private set; }
    internal int Total => unique.Count;
    internal int Prepared => Total - pending.Count;

    internal void Collect(GameObject _root)
    {
        collecting = Sources(_root).GetEnumerator();
    }

    private IEnumerable<Object> Sources(GameObject _root)
    {
        _root.GetComponentsInChildren(false, renderers);
        foreach (Renderer renderer in renderers)
        {
            if (renderer is SkinnedMeshRenderer skinned)
            {
                yield return skinned.sharedMesh;
            }
            renderer.GetSharedMaterials(materials);
            foreach (Material material in materials)
            {
                if (!material || unique.Contains(material))
                {
                    continue;
                }
                yield return material;
                foreach (int id in material.GetTexturePropertyNameIDs())
                {
                    yield return material.GetTexture(id);
                }
            }
            if (renderer.HasPropertyBlock())
            {
                renderer.GetPropertyBlock(properties);
                yield return properties.GetTexture(Surface);
                yield return properties.GetTexture(Normal);
            }
            yield return null;
        }
        _root.GetComponentsInChildren(false, filters);
        foreach (MeshFilter filter in filters)
        {
            yield return filter.sharedMesh;
        }
        _root.GetComponentsInChildren(true, audioSources);
        foreach (AudioSource source in audioSources)
        {
            yield return source.clip;
        }
        _root.GetComponentsInChildren(true, lights);
        foreach (Light lamp in lights)
        {
            yield return lamp.cookie;
        }
        ReleaseSources();
    }

    private void ReleaseSources()
    {
        filters.Clear();
        audioSources.Clear();
        lights.Clear();
        materials.Clear();
        renderers.Clear();
        properties.Clear();
    }

    private void Add(Object _asset)
    {
        if (!_asset || !unique.Add(_asset))
        {
            return;
        }
        if (_asset is Texture2D texture && texture.streamingMipmaps && QualitySettings.streamingMipmapsActive)
        {
            texture.requestedMipmapLevel = 0;
            requests.Add(texture);
        }
        if (_asset is AudioClip clip && clip.loadState == AudioDataLoadState.Unloaded)
        {
            clip.LoadAudioData();
        }
        pending.Add(_asset);
    }

    internal bool Prepare()
    {
        if (Failed)
        {
            return false;
        }
        // 한 프레임에 남은 대상을 한 번만 순회한다. 시간은 처리량만 제한하며 진척도 계산에는 쓰지 않는다.
        double deadline = Time.realtimeSinceStartupAsDouble + FrameBudget;
        while (collecting != null)
        {
            if (!collecting.MoveNext())
            {
                collecting.Dispose();
                collecting = null;
                break;
            }
            Add(collecting.Current);
            if (Time.realtimeSinceStartupAsDouble >= deadline)
            {
                return false;
            }
        }
        for (int i = Math.Min(MaxChecksPerFrame, pending.Count); i > 0; i--)
        {
            if (cursor >= pending.Count)
            {
                cursor = 0;
            }
            Object asset = pending[cursor];
            if (!asset || asset is AudioClip clip && clip.loadState == AudioDataLoadState.Failed ||
                SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && asset is Material material && (!material.shader || !material.shader.isSupported))
            {
                Failed = true;
                return false;
            }
            if (Ready(asset))
            {
                int last = pending.Count - 1;
                pending[cursor] = pending[last];
                pending.RemoveAt(last);
            }
            else
            {
                cursor++;
            }
            if (Time.realtimeSinceStartupAsDouble >= deadline)
            {
                break;
            }
        }
        return pending.Count == 0;
    }

    private static bool Ready(Object _asset)
    {
        if (_asset is AudioClip clip)
        {
            return clip.loadState == AudioDataLoadState.Loaded;
        }
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
        {
            return true;
        }
        if (_asset is Texture2D texture && texture.streamingMipmaps && QualitySettings.streamingMipmapsActive && !texture.IsRequestedMipmapLevelLoaded())
        {
            return false;
        }
        if (_asset is Texture image)
        {
            return image.GetNativeTexturePtr() != IntPtr.Zero;
        }
        if (_asset is Mesh mesh)
        {
            return mesh.vertexCount == 0 || mesh.GetNativeVertexBufferPtr(0) != IntPtr.Zero;
        }
        return _asset is Material material && material.shader && material.shader.isSupported;
    }

    internal void Clear()
    {
        foreach (var texture in requests)
        {
            if (texture)
            {
                texture.ClearRequestedMipmapLevel();
            }
        }
        collecting?.Dispose();
        collecting = null;
        ReleaseSources();
        Failed = false;
        requests.Clear();
        pending.Clear();
        unique.Clear();
        cursor = 0;
    }
}
