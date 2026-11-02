using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 出発点から接点へ流れ込み、接点で弾けて戻る周回。接点へ向かう束の太さは接点に近いほど細くなる。
/// </summary>
internal sealed class FairyStreamHome : IFairyHome {

    /// <summary>
    /// 流れの出発点のWorld位置を保持する。
    /// </summary>
    private Vector3 _origin;
    /// <summary>
    /// 流れ込む先の接点のWorld位置を保持する。
    /// </summary>
    private Vector3 _contact;
    /// <summary>
    /// 1周にかける秒数を保持する。
    /// </summary>
    private float _streamSeconds = 1.0f;
    /// <summary>
    /// 周回半径の倍率を保持する。
    /// </summary>
    private float _radiusScale = 1.0f;

    /// <summary>
    /// 流れの経路へ追従を移すため、trueを返す。
    /// </summary>
    public bool BlendsIntoPath => true;

    /// <summary>
    /// 1周の秒数の下限を保持する。0に近い値で割らないようにする。
    /// </summary>
    private const float StreamMinimumSeconds = 0.05f; // 1周の秒数の下限
    /// <summary>
    /// 接点へ突っ込む前半が1周に占める割合を保持する。
    /// </summary>
    private const float StreamDashShare = 0.6f; // 接点へ突っ込む前半が1周に占める割合
    /// <summary>
    /// 後半の戻りの減速の指数を保持する。
    /// </summary>
    private const float StreamReturnExponent = 0.6f; // 後半の戻りの減速の指数
    /// <summary>
    /// 後半の渦の残りの割合を保持する。後半は渦を半分まで縮める。
    /// </summary>
    private const float StreamReturnSwirlRatio = 0.5f; // 後半の渦の残りの割合
    /// <summary>
    /// 渦の半径に足す最小の値を保持する。接点で渦が消えないようにする。
    /// </summary>
    private const float StreamSwirlFloor = 0.15f; // 渦の半径に足す最小の値
    /// <summary>
    /// 1周で回る渦の回転数を保持する。
    /// </summary>
    private const float StreamTurns = 4.0f; // 1周で回る渦の回転数
    /// <summary>
    /// 出発点と接点がほぼ同じ位置にある時の長さの下限を保持する。
    /// </summary>
    private const float StreamMinimumLength = 1.0e-4f; // 出発点と接点の長さの下限
    /// <summary>
    /// 流れの横方向の基準が決まらない時に、横の向きをずらす量を保持する。
    /// </summary>
    private const float StreamSideBias = 1.0e-4f; // 横方向の基準をずらす量

    /// <summary>
    /// 流れの周期の位置を求める。妖精ごとの位相をずらし、接点へ入る時刻を揃えない。
    /// </summary>
    /// <param name = "input">時刻・所有者の位置と向き・周回の調整値</param>
    /// <returns>この妖精の今の位置</returns>
    public Vector3 Evaluate(FairyHomeInput input) {

        float cycle = input.Time / MathF.Max(_streamSeconds, StreamMinimumSeconds) + input.Orbit.PhaseDegrees / 360.0f;
        cycle -= MathF.Floor(cycle);
        // 前半で接点へ加速して突っ込み、後半は弧を描いて素早く出発点側へ戻る。
        float along = cycle < StreamDashShare ? MathF.Pow(cycle / StreamDashShare,
            2.0f) : 1.0f - MathF.Pow((cycle - StreamDashShare) / (1.0f - StreamDashShare), StreamReturnExponent);
        Vector3 axis = _contact - _origin;
        float length = axis.Length();
        Vector3 direction = length > StreamMinimumLength ? axis / length : Vector3.UnitZ;
        Vector3 side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, direction) + new Vector3(0.0f, StreamSideBias, 0.0f));
        Vector3 up = Vector3.Cross(direction, side);
        float swirl = (cycle < StreamDashShare ? 1.0f - along : 1.0f - along * StreamReturnSwirlRatio) * input.Orbit.Radius * _radiusScale + StreamSwirlFloor;
        float angle = cycle * MathF.PI * StreamTurns + GameMath.DegreesToRadians(input.Orbit.PhaseDegrees);
        return _origin + axis * along + (side * MathF.Cos(angle) + up * MathF.Sin(angle)) * swirl;

    }

    /// <summary>
    /// 出発点・接点・1周の秒数・半径の倍率を設定する。
    /// </summary>
    /// <param name = "origin">流れの出発点のWorld位置</param>
    /// <param name = "contact">流れ込む先の接点のWorld位置</param>
    /// <param name = "streamSeconds">1周にかける秒数</param>
    /// <param name = "radiusScale">周回半径の倍率</param>
    internal void Set(Vector3 origin, Vector3 contact, float streamSeconds, float radiusScale) {

        _origin = origin;
        _contact = contact;
        _streamSeconds = streamSeconds;
        _radiusScale = radiusScale;

    }

}
