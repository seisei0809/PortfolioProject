using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 直線の突撃の1体分の軌跡。対象へ向かう2次の曲線に、扇の角度を反映した飛び出しと入ってくる向きを持つ。
/// </summary>
internal sealed class StrikeFairyFlight : IFairyFlight {

    /// <summary>
    /// 発射1回の共有値（対象・固定位置・到着時の命中処理）を保持する。
    /// </summary>
    private readonly FairyVolley _volley;
    /// <summary>
    /// 飛び出す向きのPlayer基準の局所座標（右・上・前）を保持する。
    /// </summary>
    private readonly Vector3 _launchLocal;
    /// <summary>
    /// 対象へ入ってくる向きのPlayer基準の局所座標（右・上・前）を保持する。
    /// </summary>
    private readonly Vector3 _approachLocal;
    /// <summary>
    /// この妖精の扇の角度（度）を保持する。
    /// </summary>
    private readonly float _fanDegrees;
    /// <summary>
    /// この妖精が発射の中で最後の妖精かを保持する。最後だけ締めの演出を出す。
    /// </summary>
    private readonly bool _isLast;

    /// <summary>
    /// 対象へ到達するまでの秒数を取得する。
    /// </summary>
    public float ArriveSeconds => _volley.TimelineEvent.Arrive;

    /// <summary>
    /// 発射1回の共有値、扇の角度、最後の妖精かを受け取る。飛び出す向きはイベントの値を使う。
    /// </summary>
    /// <param name = "volley">発射1回の共有値</param>
    /// <param name = "fanDegrees">この妖精の扇の角度（度）</param>
    /// <param name = "isLast">発射の中で最後の妖精か</param>
    internal StrikeFairyFlight(FairyVolley volley, float fanDegrees, bool isLast) {

        _volley = volley;
        FairyTimelineEvent timelineEvent = volley.TimelineEvent;
        _launchLocal = new Vector3(timelineEvent.Launch[0], timelineEvent.Launch[1], timelineEvent.Launch[2]);
        _approachLocal = new Vector3(timelineEvent.Approach[0], timelineEvent.Approach[1], timelineEvent.Approach[2]);
        _fanDegrees = fanDegrees;
        _isLast = isLast;

    }

    /// <summary>
    /// 直線の突撃は発射前に固定する値がないため、何もしない。対象の位置は飛び出す時に読む。
    /// </summary>
    /// <param name = "body">妖精の位置と所有者の状態を扱う窓口</param>
    public void Prepare(IFairyFlightBody body) {

    }
    /// <summary>
    /// 飛び出す時の位置から、扇の角度を反映した曲線の突撃を作る。
    /// </summary>
    /// <param name = "body">妖精の位置と所有者の状態を扱う窓口</param>
    /// <returns>突撃の区間</returns>
    public IFairyFlightPhase Launch(IFairyFlightBody body) {

        // 対象の向きを軸にして、隣り合う妖精の曲線を扇状にずらす。
        Vector3 from = body.Position;
        Vector3 axis = _volley.TargetPoint() - from;
        Quaternion fan = axis.LengthSquared() > 1.0e-6f ? Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis),
            GameMath.DegreesToRadians(_fanDegrees)) : Quaternion.Identity;
        Vector3 launch = Vector3.Transform(FairyFlightMath.LocalToWorld(body.OwnerForward, _launchLocal), fan);
        Vector3 approach = Vector3.Transform(FairyFlightMath.LocalToWorld(body.OwnerForward, _approachLocal), fan);
        BezierFlight curve = new();
        curve.Begin(ArriveSeconds, k => {

            Vector3 end = _volley.TargetPoint();
            return ProjectileFlight.Cubic(from, from + launch, end + approach, end, k * k);

        }, end => Arrive(body, end, approach));
        return new OutFairyFlightPhase(curve);

    }
    /// <summary>
    /// 直線の突撃は解放する判定を持たないため、何もしない。
    /// </summary>
    public void Release() {

    }

    /// <summary>
    /// 曲線の終点で妖精を止め、命中を通知してから帰還へ移る。帰りは対象へ入ってきた向きのまま少し通り抜ける。
    /// </summary>
    /// <param name = "body">妖精の位置と区間の切り替えを扱う窓口</param>
    /// <param name = "end">到着位置</param>
    /// <param name = "approach">対象へ入ってくる向きのWorld Offset</param>
    private void Arrive(IFairyFlightBody body, Vector3 end, Vector3 approach) {

        Vector3 direction = -approach;
        direction = direction.LengthSquared() > 1.0e-6f ? Vector3.Normalize(direction) : body.OwnerForward;
        Vector3 control = end + direction * body.PassDistance + Vector3.UnitY * body.PassDistance;
        body.SetPosition(end);
        body.EnterPhase(new ReturnFairyFlightPhase(end, control, body.ReturnSeconds));
        body.SendArriveFlag();
        _volley.Arrive(_volley.Target, end, _isLast);

    }

}
