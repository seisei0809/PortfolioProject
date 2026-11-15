using System.Numerics;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 飛んでいる飛び道具1発の状態（位置・速度・経過秒数・付随する表示）。
/// </summary>
internal sealed class BossProjectile {

    /// <summary>
    /// 飛び道具の設定を取得する。
    /// </summary>
    internal ProjectileTimelineEvent Event { get; }
    /// <summary>
    /// 着弾点を取得する。予告を出す弾だけが持つ。
    /// </summary>
    internal Vector3? Landing { get; }
    /// <summary>
    /// 飛んでいる間のエフェクトを取得する。
    /// </summary>
    internal EffekseerInstance? Effect { get; }
    /// <summary>
    /// 着弾点の予告を取得または設定する。
    /// </summary>
    internal BossAreaVisual? Visual { get; set; }
    /// <summary>
    /// 真下の地形へ落とす丸い影を取得または設定する。影を出さない弾ではnull。
    /// </summary>
    internal ProjectileShadow? Shadow { get; set; }
    /// <summary>
    /// 予告を出している着弾点を取得または設定する。
    /// </summary>
    internal Vector3? Mark { get; set; }
    /// <summary>
    /// 予告を出し始めた時の、撃ってからの秒数を取得または設定する。
    /// </summary>
    internal float MarkAge { get; set; }
    /// <summary>
    /// 予告を出してから着弾までの見込みの秒数を取得または設定する。
    /// </summary>
    internal float Expected { get; set; }
    /// <summary>
    /// 追うのをやめて向きが決まったかを取得または設定する。
    /// </summary>
    internal bool Locked { get; set; }
    /// <summary>
    /// 今の位置を取得または設定する。
    /// </summary>
    internal Vector3 Position { get; set; }
    /// <summary>
    /// 今の速度を取得または設定する。
    /// </summary>
    internal Vector3 Velocity { get; set; }
    /// <summary>
    /// 撃ってからの秒数を取得または設定する。
    /// </summary>
    internal float Age { get; set; }

    /// <summary>
    /// 撃った1発の状態を作る。
    /// </summary>
    /// <param name="value">飛び道具の設定</param>
    /// <param name="position">撃ち出した位置</param>
    /// <param name="velocity">初速</param>
    /// <param name="landing">着弾点</param>
    /// <param name="effect">飛んでいる間のエフェクト</param>
    /// <param name="visual">着弾点の予告</param>
    /// <param name="expected">着弾までの見込みの秒数</param>
    internal BossProjectile(ProjectileTimelineEvent value, Vector3 position, Vector3 velocity, Vector3? landing, EffekseerInstance? effect,
        BossAreaVisual? visual, float expected) {

        Event = value;
        Position = position;
        Velocity = velocity;
        Landing = landing;
        Effect = effect;
        Visual = visual;
        Mark = landing;
        Expected = expected;

    }

}
