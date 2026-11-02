using System.Numerics;

using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃の判定範囲の1瞬間の位置と向き。範囲は水平面で判定する。
/// </summary>
/// <param name="Origin">判定の中心の足元のWorld位置</param>
/// <param name="Forward">判定の正面の水平な単位ベクトル</param>
/// <param name="Progress">判定が有効な時間のうち、今までに進んだ割合（0から1）</param>
/// <param name="PreviousProgress">高速の飛行判定が前Frameで通った位置の割合</param>
/// <param name="SourceOrigin">現在の攻撃者の足元にイベントのOffsetを加えた位置。追従判定だけが使う</param>
internal readonly record struct StrikeVolume(Vector3 Origin, Vector3 Forward, float Progress,
    float PreviousProgress = 0.0f, Vector3? SourceOrigin = null) {

    /// <summary>
    /// 正面から見た右の水平な単位ベクトルを取得する。
    /// </summary>
    internal Vector3 Right => GameMath.RightOf(Forward);

}

/// <summary>
/// 攻撃の判定範囲の形。扇・直線・円・輪など、形ごとのクラスがこの基底を継承する。
/// </summary>
internal abstract class HitShape {

    /// <summary>
    /// 必要な基本形状を取得する。
    /// </summary>
    internal abstract PhysicsShape ColliderShape { get; }
    /// <summary>
    /// 掃引が必要かを取得する。
    /// </summary>
    internal virtual bool Swept => false;
    /// <summary>
    /// 表示と同じ範囲の実体配置を求める。
    /// </summary>
    /// <param name="volume">現在の範囲</param>
    /// <param name="height">当たる全高</param>
    /// <returns>形状配置</returns>
    internal abstract ColliderPose GetCollider(in StrikeVolume volume, float height);
    /// <summary>
    /// 基本形状だけでは表せない角度・内側の条件を調べる。
    /// </summary>
    /// <param name="volume">現在の範囲</param>
    /// <param name="offset">相手までの水平差</param>
    /// <param name="radius">相手の半径</param>
    /// <returns>追加条件を満たすか</returns>
    internal virtual bool Accepts(in StrikeVolume volume, Vector3 offset, float radius) => true;
    /// <summary>
    /// 水平な位置が判定範囲の中にあるかを調べる。
    /// </summary>
    /// <param name="volume">判定範囲の位置と向き</param>
    /// <param name="offset">判定の中心から対象の足元への水平なベクトル</param>
    /// <param name="radius">対象の体の半径。範囲に触れるかを判定するために広げる</param>
    /// <returns>範囲に入っている場合はtrue</returns>
    internal abstract bool Contains(in StrikeVolume volume, Vector3 offset, float radius);
    /// <summary>
    /// 持続時間と移動量から、範囲を広げる割合を求める。
    /// </summary>
    /// <param name="timeProgress">持続時間の進行度</param>
    /// <param name="displacement">発生位置から攻撃者までの移動量</param>
    /// <param name="forward">判定の正面</param>
    /// <returns>範囲の進行度</returns>
    internal virtual float GetProgress(float timeProgress, Vector3 displacement, Vector3 forward) => timeProgress;
    /// <summary>
    /// 移動する判定は次の時刻までの区間を使う。静止・拡大する既存形状は従来時刻を維持する。
    /// </summary>
    /// <param name="progress">現在の時間進行度</param>
    /// <param name="deltaProgress">このFrameで進む割合</param>
    /// <returns>判定に使う時間進行度</returns>
    internal virtual float EndProgress(float progress, float deltaProgress) => progress;

}

