using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 離陸・遠方への移動・帰還で使う、区間ごとの両端と滑らかな補間。
/// </summary>
internal abstract class DragonCalderaTravelStep : DragonCalderaStep {

    /// <summary>
    /// 今回の移動区間。拘束で動かされた後は、その位置から同じ終点へ続ける。別の段階の経路とは共有しない。
    /// </summary>
    private ResumableSegment _path;
    /// <summary>
    /// 区間の開始時の進む向き。途中で再開しても向き直りの目標は変えない。
    /// </summary>
    private Vector3 _direction;

    /// <summary>
    /// 今回の区間を移動する秒数を取得する。
    /// </summary>
    protected abstract float Duration { get; }
    /// <summary>
    /// 移動方向へ向き直る区間かを取得する。
    /// </summary>
    protected virtual bool FacesTravel => true;
    /// <summary>
    /// 地上の離陸Clipの上昇を使う区間かを取得する。
    /// </summary>
    protected virtual bool UsesAuthoredLift => false;
    /// <summary>
    /// 区間の時間の進み具合（0〜1）を取得する。
    /// </summary>
    private float Progress => Math.Clamp(Elapsed / Duration, 0, 1);

    /// <summary>
    /// 移動区間を隕石攻撃の共有データへ接続する。
    /// </summary>
    /// <param name="context">所有者・設定・場</param>
    protected DragonCalderaTravelStep(DragonCalderaContext context) : base(context) {

    }
    /// <summary>
    /// 拘束で動かされた今の位置を始点にし、残りの時間で同じ終点へ着くようにする。
    /// </summary>
    internal override void ResumeAfterHold() => _path.ResumeFrom(Owner.Position, GameMath.SmoothStep(Progress));

    /// <summary>
    /// 区間の両端を決める。
    /// </summary>
    /// <param name="from">始点</param>
    /// <param name="to">終点</param>
    protected void BeginPath(Vector3 from, Vector3 to) {

        _path.Begin(from, to);
        _direction = to - from;

    }
    /// <summary>
    /// 区間の両端を補間し、離陸の高さと移動の正面を反映する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>終点まで移動したか</returns>
    protected override bool Advance(float deltaSeconds) {

        float t = Progress;
        // 地上からの上昇はClipの中で行い、終端で同じ高さを論理位置へ渡す。それまでは始点に留まる。
        Vector3 point = UsesAuthoredLift && Context.GroundLift && t < 1 ? _path.At(0) : _path.At(GameMath.SmoothStep(t));
        Owner.Motor.Teleport(point + Vector3.UnitY * Owner.FootOffset);
        if (FacesTravel) {

            Owner.Motor.Face(_direction, Flight.DashTurnSpeed * deltaSeconds);

        }
        return t >= 1;

    }

}
