using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// エンジンが用意する標準の描画手順。影→場面（空・不透明・霧・半透明・エフェクト）→Bloom→画面（合成・UI）の順に描く。
/// ゲームは派生して、区切りごとの仮想メソッドだけを差し替えれば、手順の他の部分を保ったまま独自の描き方を足せる。
/// 画面全体の効果は標準に含めず、ゲームがComposeToScreenを差し替えてBlitで重ねる。
/// </summary>
public class StandardRenderPipeline : RenderPipeline {

    /// <summary>
    /// 場面として描くレイヤーを取得する。標準は全てのレイヤー。画面効果の後に別に描くレイヤーがあれば派生で除く。
    /// </summary>
    protected virtual LayerMask SceneLayers => uint.MaxValue;

    /// <summary>
    /// 標準の順に1Frameのパスを並べる。
    /// </summary>
    /// <param name="context">パスを並べる先</param>
    protected internal sealed override void Render(RenderContext context) {

        context.DrawShadows(SceneLayers);
        context.BeginScene();
        context.DrawSky();
        DrawOpaqueObjects(context);
        context.DrawFog();
        DrawTransparentObjects(context);
        context.EndScene();
        DrawSceneEffects(context);
        context.BeginScreen();
        ComposeToScreen(context);
        DrawAfterComposition(context);
        DrawOverlays(context);
        context.EndScreen();

    }
    /// <summary>
    /// 不透明の物を描く。標準は全ての不透明面を描いてから深度をSlot0へ写し、場面のデカールを投影する。
    /// </summary>
    /// <param name="context">パスを並べる先</param>
    protected virtual void DrawOpaqueObjects(RenderContext context) {

        context.DrawRemainingOpaque(SceneLayers);
        context.CaptureLayerDepth(0);
        context.DrawDecals(SceneLayers);

    }
    /// <summary>
    /// 霧の後の半透明の物を描く。標準は半透明のModel→Effekseer→粒子の順。
    /// </summary>
    /// <param name="context">パスを並べる先</param>
    protected virtual void DrawTransparentObjects(RenderContext context) {

        context.DrawTransparent(SceneLayers);
        // 透過エフェクトの後に独自の粒子を重ね、発光色が後から覆われるのを防ぐ。
        context.DrawEffekseer();
        context.DrawParticles();

    }
    /// <summary>
    /// 場面を描き終えた後、画面へ合成する前の処理を行う。標準はBloomのぼかしを作る。
    /// </summary>
    /// <param name="context">パスを並べる先</param>
    protected virtual void DrawSceneEffects(RenderContext context) {

        context.DrawBloom();

    }
    /// <summary>
    /// 場面を画面へ写す。標準はBloomを重ねてそのままBack Bufferへ描く。
    /// 画面全体の効果を掛けるゲームは、描画先へ合成してからBlitを重ね、最後をBack Bufferへ描く形に差し替える。
    /// </summary>
    /// <param name="context">パスを並べる先</param>
    protected virtual void ComposeToScreen(RenderContext context) {

        context.ComposeScene();

    }
    /// <summary>
    /// 場面を画面へ写した後の物を描く。標準は何も描かない。
    /// </summary>
    /// <param name="context">パスを並べる先</param>
    protected virtual void DrawAfterComposition(RenderContext context) {

    }
    /// <summary>
    /// 一番手前に重ねる物を描く。標準は物理のDebug線→SpriteとText→Debug UI。
    /// </summary>
    /// <param name="context">パスを並べる先</param>
    protected virtual void DrawOverlays(RenderContext context) {

        context.DrawPhysicsDebug();
        context.DrawSprites();
        context.DrawDebugUi();

    }

}
