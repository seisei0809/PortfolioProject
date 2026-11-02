using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// フィニッシュの地上経路と着地点を、通常移動と同じ地形判定で選ぶ。
/// </summary>
internal sealed class OrcFinisherPlacement {

    /// <summary>
    /// 元の構図から近い順に調べる水平回転の分割数を保持する。
    /// </summary>
    private const int DirectionCount = 24;
    /// <summary>
    /// 地形Queryを持つプレイヤーを保持する。
    /// </summary>
    private readonly PlayerController _player;
    /// <summary>
    /// 壁の上を通過しないための地上の問い合わせ高さを保持する。
    /// </summary>
    private readonly float _groundY;

    /// <summary>
    /// 選んだ離陸位置からボスへ向かう水平軸を取得する。
    /// </summary>
    internal Vector3 Axis { get; }
    /// <summary>
    /// 壁の内側の離陸位置を取得する。
    /// </summary>
    internal Vector3 Takeoff { get; }
    /// <summary>
    /// 壁の内側の着地位置を取得する。
    /// </summary>
    internal Vector3 Landing { get; }
    /// <summary>
    /// 回り込み曲線の地上の制御点を取得する。
    /// </summary>
    internal Vector3 Control { get; }
    /// <summary>
    /// 元の背後を優先し、遮られる場合だけ近い角度の空き場所を選ぶ。
    /// </summary>
    /// <param name="boss">演出設定と地形Queryを持つボス</param>
    /// <param name="bossFoot">離陸と着地を計算する基準のボスの足元（中央へ跳ぶ前は現在の足元、跳んだ後は中央）</param>
    /// <param name="approachAxis">基準の足元からプレイヤーへの軸</param>
    internal OrcFinisherPlacement(OrcBossController boss, Vector3 bossFoot, Vector3 approachAxis) {

        _player = boss.Player;
        _groundY = bossFoot.Y;
        OrcFinishMotion motion = boss.Encounter.Finish.Aerial.Motion;
        Axis = approachAxis;
        Takeoff = Constrain(bossFoot, bossFoot - Axis * motion.BackDistance);
        Vector3 side = GameMath.RightOf(Axis);
        Landing = Constrain(Takeoff, Takeoff + side * motion.LandSide);
        // 半径を固定して切り詰めず、身体幅を含めた実際の壁判定で配置を選ぶ。
        for (int index = 0; index < DirectionCount; ++index) {

            int step = (index + 1) / 2 * (index % 2 == 0 ? -1 : 1);
            float angle = step * (MathF.Tau / DirectionCount);
            Vector3 axis = Vector3.Transform(approachAxis, Quaternion.CreateFromAxisAngle(Vector3.UnitY, angle));
            Vector3 takeoff = bossFoot - axis * motion.BackDistance;
            Vector3 landing = takeoff + GameMath.RightOf(axis) * motion.LandSide;
            if (Vector3.DistanceSquared(Constrain(bossFoot, takeoff), takeoff) <= 0.000001f
                && Vector3.DistanceSquared(Constrain(takeoff, landing), landing) <= 0.000001f) {

                Axis = axis;
                Takeoff = takeoff;
                Landing = landing;
                break;

            }

        }
        side = GameMath.RightOf(Axis);
        Control = Constrain(bossFoot, bossFoot + side * motion.PassSide);

    }
    /// <summary>
    /// 空中でも地上の壁判定を通し、求めた高度だけを最後に重ねる。
    /// </summary>
    /// <param name="from">移動元の足元</param>
    /// <param name="target">求める足元と高度</param>
    /// <returns>外周の壁を越えない足元</returns>
    internal Vector3 Constrain(Vector3 from, Vector3 target) {

        Vector3 center = new(from.X, _groundY + _player.FootOffset, from.Z);
        Vector3 resolved = _player.Motor.ResolveHorizontalPosition(center, target - from);
        return new Vector3(resolved.X, target.Y, resolved.Z);

    }

}
