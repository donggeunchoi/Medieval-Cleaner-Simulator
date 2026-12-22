using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

internal sealed class InteractionGlow : ScriptableRenderPass
{
    private sealed class PassData
    {
        internal TextureHandle color;
        internal TextureHandle mask;
        internal TextureHandle soft;
        internal Renderer[] parts;
        internal Material material;
    }

    private static readonly int maskId = Shader.PropertyToID("_ItemMask");
    private static readonly int tint = Shader.PropertyToID("_GlowTint");
    private readonly Material material;
    private readonly Plane[] planes = new Plane[6];
    private readonly List<Material> slots = new List<Material>();
    private Renderer[] parts;

    internal InteractionGlow(Shader _shader)
    {
        material = new Material(_shader);
        renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        ConfigureInput(ScriptableRenderPassInput.Depth);
    }

    internal void Draw(Renderer[] _parts, bool _valid, UniversalAdditionalCameraData _camera)
    {
        if (_parts == null)
        {
            return;
        }

        parts = _parts;
        material.SetColor(tint, _valid ? new Color(0.18f, 0.52f, 1f) : new Color(1f, 0.16f, 0.08f));
        _camera.scriptableRenderer.EnqueuePass(this);
    }

    public override void RecordRenderGraph(RenderGraph _graph, ContextContainer _frame)
    {
        UniversalResourceData resources = _frame.Get<UniversalResourceData>();
        GeometryUtility.CalculateFrustumPlanes(_frame.Get<UniversalCameraData>().camera, planes);
        using var builder = _graph.AddUnsafePass<PassData>("Interaction Glow", out var data);
        data.color = resources.activeColorTexture;
        data.material = material;
        data.parts = parts;
        var desc = data.color.GetDescriptor(_graph);
        desc.msaaSamples = MSAASamples.None;
        desc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8_UNorm;
        desc.name = "Item Mask";
        desc.clearBuffer = false;
        desc.filterMode = FilterMode.Bilinear;
        data.mask = _graph.CreateTexture(desc);
        desc.width = Mathf.Max(1, desc.width / 2);
        desc.height = Mathf.Max(1, desc.height / 2);
        desc.name = "Item Blur";
        data.soft = _graph.CreateTexture(desc);
        builder.UseTexture(resources.cameraDepthTexture, AccessFlags.Read);
        builder.UseTexture(data.color, AccessFlags.ReadWrite);
        builder.UseTexture(data.mask, AccessFlags.WriteAll);
        builder.UseTexture(data.soft, AccessFlags.WriteAll);
        builder.AllowGlobalStateModification(true);
        builder.SetRenderFunc<PassData>(Render);
    }

    private void Render(PassData _data, UnsafeGraphContext _context)
    {
        CommandBuffer commands = CommandBufferHelpers.GetNativeCommandBuffer(_context.cmd);
        RenderTargetIdentifier mask = _data.mask;
        RenderTargetIdentifier soft = _data.soft;
        RenderTargetIdentifier color = _data.color;
        commands.SetRenderTarget(mask);
        commands.ClearRenderTarget(false, true, Color.clear);
        foreach (Renderer part in _data.parts)
        {
            if (part != null && part.enabled && part.gameObject.activeInHierarchy && GeometryUtility.TestPlanesAABB(planes, part.bounds))
            {
                // 재질이 여러 개인 물건도 전체 윤곽을 그린다.
                part.GetSharedMaterials(slots);
                for (int slot = 0; slot < slots.Count; slot++)
                {
                    commands.DrawRenderer(part, _data.material, slot, 0);
                }
            }
        }

        commands.SetGlobalTexture(maskId, mask);
        commands.Blit(mask, soft, _data.material, 1);
        commands.Blit(soft, color, _data.material, 2);
    }

    internal void Dispose()
    {
        Object.Destroy(material);
    }
}
