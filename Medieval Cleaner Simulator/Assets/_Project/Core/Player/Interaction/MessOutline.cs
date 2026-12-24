using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// 조준한 오염이나 쓰레기 하나에 가장 바깥 테두리 선을 그린다.
internal sealed class MessOutline : ScriptableRenderPass
{
    private sealed class PassData
    {
        internal TextureHandle color;
        internal TextureHandle mask;
        internal TextureHandle small;
        internal TextureHandle filled;
    }

    private const int SolidPass = 0;
    private const int PaintedPass = 1;
    private const int ShrinkPass = 2;
    private const int FillPass = 3;
    private const int LinePass = 4;
    private const int Shrink = 4;
    private static readonly int tint = Shader.PropertyToID("_LineTint");
    private static readonly int width = Shader.PropertyToID("_LineWidth");
    private static readonly int gap = Shader.PropertyToID("_Gap");
    private readonly Material material;
    private readonly List<Material> slots = new List<Material>();
    private IMess mess;

    internal MessOutline(Shader _shader)
    {
        material = new Material(_shader);
        renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        ConfigureInput(ScriptableRenderPassInput.Depth);
    }

    internal void Draw(IMess _mess, Camera _view, UniversalAdditionalCameraData _camera, Color _color, float _width)
    {
        mess = _mess;
        material.SetColor(tint, _color);
        material.SetFloat(width, _width);
        float distance = Vector3.Distance(_view.transform.position, _mess.Parts[0].bounds.center);
        material.SetFloat(gap, _mess.Gap / (2f * distance * Mathf.Tan(_view.fieldOfView * 0.5f * Mathf.Deg2Rad)));
        _camera.scriptableRenderer.EnqueuePass(this);
    }

    public override void RecordRenderGraph(RenderGraph _graph, ContextContainer _frame)
    {
        UniversalResourceData resources = _frame.Get<UniversalResourceData>();
        using var builder = _graph.AddUnsafePass<PassData>("Mess Outline", out var data);
        data.color = resources.activeColorTexture;
        var desc = data.color.GetDescriptor(_graph);
        desc.msaaSamples = MSAASamples.None;
        desc.colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8_UNorm;
        desc.name = "Mess Mask";
        desc.clearBuffer = false;
        desc.filterMode = FilterMode.Bilinear;
        data.mask = _graph.CreateTexture(desc);
        desc.width = Mathf.Max(1, desc.width / Shrink);
        desc.height = Mathf.Max(1, desc.height / Shrink);
        desc.name = "Mess Small";
        data.small = _graph.CreateTexture(desc);
        desc.name = "Mess Filled";
        data.filled = _graph.CreateTexture(desc);
        builder.UseTexture(resources.cameraDepthTexture, AccessFlags.Read);
        builder.UseTexture(data.color, AccessFlags.ReadWrite);
        builder.UseTexture(data.mask, AccessFlags.WriteAll);
        builder.UseTexture(data.small, AccessFlags.WriteAll);
        builder.UseTexture(data.filled, AccessFlags.WriteAll);
        builder.AllowGlobalStateModification(true);
        builder.SetRenderFunc<PassData>(Render);
    }

    private void Render(PassData _data, UnsafeGraphContext _context)
    {
        CommandBuffer commands = CommandBufferHelpers.GetNativeCommandBuffer(_context.cmd);
        RenderTargetIdentifier mask = _data.mask;
        RenderTargetIdentifier color = _data.color;
        commands.SetRenderTarget(mask);
        commands.ClearRenderTarget(false, true, Color.clear);
        int pass = mess.IsPainted ? PaintedPass : SolidPass;
        foreach (Renderer part in mess.Parts)
        {
            if (part == null || !part.enabled || !part.gameObject.activeInHierarchy)
            {
                continue;
            }
            part.GetSharedMaterials(slots);
            for (int slot = 0; slot < slots.Count; slot++)
            {
                commands.DrawRenderer(part, material, slot, pass);
            }
        }
        commands.Blit(mask, _data.small, material, ShrinkPass);
        commands.Blit(_data.small, _data.filled, material, FillPass);
        commands.Blit(_data.filled, color, material, LinePass);
    }

    internal void Dispose()
    {
        Object.Destroy(material);
    }
}
