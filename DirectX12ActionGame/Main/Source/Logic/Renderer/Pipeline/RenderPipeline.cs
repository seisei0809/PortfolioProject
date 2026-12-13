namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 1Frameの描画の手順を組み立てる基底。派生がRenderContextへパスを並べた順に、Coreが描く。
/// エンジンは描画の部品だけを持ち、どの順に何を描くかはこのクラスの派生（ゲーム側）が決める。
/// </summary>
public abstract class RenderPipeline {

    /// <summary>
    /// 1Frameの描画の手順をRenderContextへ並べる。毎Frame呼ばれ、並びが前のFrameと同じならCoreへ送り直さない。
    /// </summary>
    /// <param name="context">パスを並べる先</param>
    protected internal abstract void Render(RenderContext context);

}
