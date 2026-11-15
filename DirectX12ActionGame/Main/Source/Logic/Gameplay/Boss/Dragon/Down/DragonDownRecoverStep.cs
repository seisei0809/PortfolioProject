using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 接地を保って起き上がり、通常の地上移動へ返す。
/// </summary>
internal sealed class DragonDownRecoverStep : DragonDownStep {

    /// <summary>
    /// 起き上がる間も接地曲線で支持面を床へ揃える。
    /// </summary>
    protected override bool AlignsContact => true;

    /// <summary>
    /// 撃墜一回の所有者・設定・接地先を受け取る。
    /// </summary>
    /// <param name="context">撃墜の共有データ</param>
    internal DragonDownRecoverStep(DragonDownContext context) : base(context) {

    }
    /// <summary>
    /// 起き上がりのClipを始める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Context.Play(Motion.RecoverClip, loop: false);

    }
    /// <summary>
    /// 起き上がりのClipの終端で撃墜一回の進行を終える。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        return Elapsed >= Motion.RecoverSeconds;

    }

}
