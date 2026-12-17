using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 잔상형 모션 블러. Renderer2D의 Add Renderer Feature로 붙여서 쓴다.
///
/// 지난 화면을 텍스처에 기억해 두고, 매 프레임 "지금 화면"과 "지난 화면"을 섞어 출력한다.
/// 섞은 결과를 다시 기억해 두므로, 움직이는 것 뒤로 점점 옅어지는 꼬리가 생긴다.
/// 강도는 MotionAfterimage.Strength로 정하고, 0이면 아무것도 하지 않는다.
/// (2D 렌더러는 물체의 움직임 정보를 만들지 않아서 URP 기본 모션 블러가 동작하지 않는다)
/// </summary>
public class AfterimageRendererFeature : ScriptableRendererFeature
{
    [Tooltip("잔상을 섞는 셰이더. 비워 두면 ProjectZ/Afterimage를 찾아 쓴다.")]
    public Shader shader;

    [Tooltip("켜면 지금 화면은 흐려지지 않고 선명하게 보이고, 지난 자리의 꼬리만 옅어지며 번진다. 끄면 예전처럼 두 화면을 섞는다(지금 화면도 같이 옅어짐).")]
    public bool sharpCurrentFrame = true;

    [Tooltip("선명 모드에서 꼬리가 한 프레임마다 번지는 거리 (화면 픽셀, 1080p 기준). 오래된 꼬리일수록 더 흐려진다. 0이면 번지지 않는다.")]
    [Range(0f, 4f)] public float trailBlurPixels = 1f;

    Material material;
    AfterimagePass pass;

    public override void Create()
    {
        if (shader == null) shader = Shader.Find("ProjectZ/Afterimage");
        if (shader != null) material = CoreUtils.CreateEngineMaterial(shader);

        pass = new AfterimagePass { renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        // 게임 화면에만 건다. (Scene 뷰나 미리보기 창과 기억해 둔 화면을 섞지 않게)
        if (renderingData.cameraData.cameraType != CameraType.Game) return;

        if (material == null) return;

        // 잔상이 꺼져 있어도(0) 패스는 늘 건다. 섞는 비율이 0이면 지금 화면 그대로라 보이는 것은 같다.
        // 피격 때만 패스를 켜면 그 순간 화면용 텍스처를 새로 만들고 렌더링 순서를 다시 짜느라 잠깐 멈칫한다.
        float persistence = MotionAfterimage.FramePersistence;
        pass.Setup(material, persistence, sharpCurrentFrame, ScreenInvert.IsInverted, MotionAfterimage.Frozen, trailBlurPixels);
        pass.requiresIntermediateTexture = true;   // 화면을 읽어야 하므로 중간 텍스처가 필요하다.
        renderer.EnqueuePass(pass);
    }

    protected override void Dispose(bool disposing)
    {
        pass?.Dispose();
        CoreUtils.Destroy(material);
    }

    class AfterimagePass : ScriptableRenderPass
    {
        static readonly int BlitTextureId = Shader.PropertyToID("_BlitTexture");
        static readonly int BlitScaleBiasId = Shader.PropertyToID("_BlitScaleBias");
        static readonly int HistoryId = Shader.PropertyToID("_AfterimageHistory");
        static readonly int AmountId = Shader.PropertyToID("_AfterimageAmount");
        static readonly int SharpId = Shader.PropertyToID("_AfterimageSharp");
        static readonly int InvertedId = Shader.PropertyToID("_AfterimageInverted");
        static readonly int FreezeId = Shader.PropertyToID("_AfterimageFreeze");
        static readonly int BlurStepId = Shader.PropertyToID("_AfterimageBlurStep");

        readonly MaterialPropertyBlock properties = new MaterialPropertyBlock();
        Material material;
        float persistence;
        bool sharp, inverted, frozen;
        float blurPixels;
        RTHandle history;        // 지난 화면 (프레임이 바뀌어도 남아 있어야 해서 직접 들고 있는다)
        bool historyValid;

        class PassData
        {
            public Material material;
            public MaterialPropertyBlock properties;
            public TextureHandle source;
            public TextureHandle history;
            public float persistence;
            public float sharp, inverted, frozen;
            public Vector2 blurStep;
        }

        public void Setup(Material material, float persistence, bool sharp, bool inverted, bool frozen, float blurPixels)
        {
            this.material = material;
            this.persistence = persistence;
            this.sharp = sharp;
            this.inverted = inverted;
            this.frozen = frozen;
            this.blurPixels = blurPixels;
        }

        public void InvalidateHistory() => historyValid = false;

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            var cameraData = frameData.Get<UniversalCameraData>();

            // 이미 화면에 바로 그려진 뒤라면 읽을 수 없으므로 건너뛴다.
            if (resources.isActiveTargetBackBuffer) return;

            TextureHandle source = resources.cameraColor;
            var resultDesc = renderGraph.GetTextureDesc(source);
            resultDesc.name = "_AfterimageResult";
            resultDesc.clearBuffer = false;
            TextureHandle result = renderGraph.CreateTexture(resultDesc);

            // 지난 화면을 담을 텍스처. 화면 크기가 바뀌면 새로 만들고 기억도 새로 잡는다.
            var historyDesc = cameraData.cameraTargetDescriptor;
            historyDesc.depthBufferBits = 0;
            historyDesc.depthStencilFormat = GraphicsFormat.None;
            historyDesc.msaaSamples = 1;
            if (RenderingUtils.ReAllocateHandleIfNeeded(ref history, historyDesc, FilterMode.Bilinear, TextureWrapMode.Clamp, name: "_AfterimageHistory"))
            {
                historyValid = false;
            }
            TextureHandle historyHandle = renderGraph.ImportTexture(history);

            // 막 켜졌으면 지금 화면을 기억으로 삼는다. (오래된 화면이 비치지 않게)
            if (!historyValid)
            {
                renderGraph.AddBlitPass(source, historyHandle, Vector2.one, Vector2.zero, passName: "Afterimage Reset");
                historyValid = true;
            }

            // 지금 화면과 지난 화면을 섞는다.
            using (var builder = renderGraph.AddRasterRenderPass<PassData>("Afterimage Blend", out var data))
            {
                data.material = material;
                data.properties = properties;
                data.source = source;
                data.history = historyHandle;
                data.persistence = persistence;
                data.sharp = sharp ? 1f : 0f;
                data.inverted = inverted ? 1f : 0f;
                data.frozen = frozen ? 1f : 0f;

                // 번지는 거리는 1080p 기준 픽셀이라, 화면이 크면(포스터 해상도) 그만큼 늘려 모양이 같게 한다.
                float pixels = blurPixels * historyDesc.height / 1080f;
                data.blurStep = new Vector2(pixels / Mathf.Max(1, historyDesc.width), pixels / Mathf.Max(1, historyDesc.height));

                builder.UseTexture(source, AccessFlags.Read);
                builder.UseTexture(historyHandle, AccessFlags.Read);
                builder.SetRenderAttachment(result, 0, AccessFlags.Write);

                builder.SetRenderFunc(static (PassData d, RasterGraphContext context) =>
                {
                    RTHandle sourceTexture = d.source;
                    RTHandle historyTexture = d.history;

                    d.properties.Clear();
                    d.properties.SetTexture(BlitTextureId, sourceTexture);
                    d.properties.SetTexture(HistoryId, historyTexture);
                    d.properties.SetVector(BlitScaleBiasId, new Vector4(1f, 1f, 0f, 0f));
                    d.properties.SetFloat(AmountId, d.persistence);
                    d.properties.SetFloat(SharpId, d.sharp);
                    d.properties.SetFloat(InvertedId, d.inverted);
                    d.properties.SetFloat(FreezeId, d.frozen);
                    d.properties.SetVector(BlurStepId, d.blurStep);

                    context.cmd.DrawProcedural(Matrix4x4.identity, d.material, 0, MeshTopology.Triangles, 3, 1, d.properties);
                });
            }

            // 섞은 결과를 다음 프레임을 위해 기억해 두고, 화면 출력으로도 쓴다.
            renderGraph.AddBlitPass(result, historyHandle, Vector2.one, Vector2.zero, passName: "Afterimage Store");
            resources.cameraColor = result;
        }

        public void Dispose()
        {
            history?.Release();
            history = null;
        }
    }
}
