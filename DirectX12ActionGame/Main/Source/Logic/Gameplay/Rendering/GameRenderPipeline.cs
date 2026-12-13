using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// このゲームの描画手順。不透明の物は小物→床・壁の順に描いて段ごとの深度を写し、シルエットとデカールに使う。
/// 画面への写しでは、再生中の全画面効果を順にBlitで重ねてから、Overlayレイヤーの物を描く。
/// </summary>
internal sealed class GameRenderPipeline : StandardRenderPipeline {

    /// <summary>
    /// 再生中の全画面効果のMaterialを掛ける順に保持する一覧。
    /// </summary>
    private readonly ScreenEffectStack _effects;
    /// <summary>
    /// 効果を交互に受け渡す画面と同じ大きさの描画先（画面と同じ8bitの色）。
    /// </summary>
    private readonly RenderTexture[] _swap;

    /// <summary>
    /// 場面として描くレイヤー。画面効果の後に重ねるOverlayを除く。
    /// </summary>
    protected override LayerMask SceneLayers => ~GameLayers.Overlay;

    /// <summary>
    /// 効果の受け渡し先を作る。
    /// </summary>
    /// <param name="core">描画先を作るCore</param>
    /// <param name="effects">再生中の全画面効果の一覧</param>
    internal GameRenderPipeline(CoreRuntime core, ScreenEffectStack effects) {

        _effects = effects;
        _swap = [new RenderTexture(core, RenderTextureFormat.Rgba8), new RenderTexture(core, RenderTextureFormat.Rgba8)];

    }

    /// <summary>
    /// 小物→小物の深度を写す→床・壁→ここまでの深度を写す→デカール→人物など残りの順に描く。
    /// </summary>
    /// <param name="context">パスを並べる先</param>
    protected override void DrawOpaqueObjects(RenderContext context) {

        // 小物だけの深度（Slot0）は、柱に隠れた人物をシルエットで見せるMaterialが読む。
        context.DrawOpaque(GameLayers.Prop);
        context.CaptureLayerDepth(0);
        // 小物と床・壁の深度（Slot1）は、画面効果後のデカールが人物を除いた面へ投影するために使う。
        context.DrawOpaque(GameLayers.Environment);
        context.CaptureLayerDepth(1);
        // 人物を描く前に投影し、デカールが人物に乗らないようにする。
        context.DrawDecals(SceneLayers);
        context.DrawRemainingOpaque(SceneLayers);

    }
    /// <summary>
    /// 効果が無ければそのまま画面へ写す。効果があれば受け渡し先へ写してから順にBlitで重ね、最後の効果は画面へ直接描く。
    /// </summary>
    /// <param name="context">パスを並べる先</param>
    protected override void ComposeToScreen(RenderContext context) {

        if (_effects.Count == 0) {

            context.ComposeScene();
            return;

        }
        context.ComposeScene(_swap[0]);
        for (int index = 0; index < _effects.Count; ++index) {

            RenderTexture source = _swap[index % 2];
            bool last = index == _effects.Count - 1;
            context.Blit(_effects[index], source, last ? null : _swap[(index + 1) % 2]);

        }

    }
    /// <summary>
    /// 画面効果の後に、Overlayレイヤーのデカールと、残像・シルエットなどのModelを場面の深度で遮って重ねる。
    /// </summary>
    /// <param name="context">パスを並べる先</param>
    protected override void DrawAfterComposition(RenderContext context) {

        context.DrawDecals(GameLayers.Overlay);
        context.DrawRenderers(GameLayers.Overlay, RendererKinds.Transparent);

    }

}
