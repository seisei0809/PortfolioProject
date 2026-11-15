using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 発動した場を残したまま、通常の戦闘を続ける周回位置へ戻る。
/// </summary>
internal sealed class DragonCalderaReturnStep : DragonCalderaTravelStep {

    /// <summary>
    /// 戦闘の周回位置へ戻る秒数を取得する。
    /// </summary>
    protected override float Duration => Motion.ReturnSeconds;

    /// <summary>
    /// 中央の隕石攻撃一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">所有者・設定・残留する場</param>
    internal DragonCalderaReturnStep(DragonCalderaContext context) : base(context) {

    }
    /// <summary>
    /// 現在地から決めておいた周回位置へ、移動のClipで戻り始める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        BeginPath(Owner.Position, Context.ReturnPoint);
        Context.Play(Flight.DashClip, true);

    }

}
