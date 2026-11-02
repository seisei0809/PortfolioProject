using System.Numerics;

using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 前方へ飛ぶ斬撃。見た目と同じ移動距離を使い、Frame間の通過も判定する。
/// </summary>
internal sealed class WaveHitShape : HitShape {

    /// <summary>
    /// 移動距離を保持する。
    /// </summary>
    private readonly float _length;
    /// <summary>
    /// 左右の幅を保持する。
    /// </summary>
    private readonly float _width;
    /// <summary>
    /// 前後の厚みを保持する。
    /// </summary>
    private readonly float _thickness;

    /// <summary>
    /// 箱形状を取得する。
    /// </summary>
    internal override PhysicsShape ColliderShape => PhysicsShape.Box;
    /// <summary>
    /// 通過区間を掃引する。
    /// </summary>
    internal override bool Swept => true;
    /// <summary>
    /// 検証済みの範囲を保持する。
    /// </summary>
    /// <param name="value">判定の定義</param>
    internal WaveHitShape(StrikeTimelineEvent value) {

        foreach (float number in new[] { value.Length, value.Width, value.Thickness }) {

            SettingsValidation.Require(float.IsFinite(number) && number > 0.0f, "strike.wave",
                "長さ、幅、厚さには正の有限値を指定してください。");

        }
        _length = value.Length;
        _width = value.Width;
        _thickness = value.Thickness;

    }
    /// <summary>
    /// 現在と前Frameの斬撃の箱を配置する。
    /// </summary>
    /// <param name="volume">現在の範囲</param>
    /// <param name="height">全高</param>
    /// <returns>形状配置</returns>
    internal override ColliderPose GetCollider(in StrikeVolume volume, float height) {

        Vector3 offset = Vector3.UnitY * (height * 0.5f);
        return new(volume.Origin + volume.Forward * (_length * volume.Progress) + offset,
            new Vector3(_width, height, _thickness), volume.Origin + volume.Forward * (_length * volume.PreviousProgress) + offset);

    }
    /// <summary>
    /// 現在Frameの終点までを連続判定する。
    /// </summary>
    /// <param name="progress">開始時刻</param>
    /// <param name="deltaProgress">進む時間</param>
    /// <returns>終了時刻</returns>
    internal override float EndProgress(float progress, float deltaProgress) => Math.Clamp(progress + deltaProgress, 0.0f, 1.0f);
    /// <summary>
    /// 斬撃がこのFrameで通る横長の帯に触れるかを調べる。
    /// </summary>
    /// <param name="volume">発射位置・向き・前後の時刻</param>
    /// <param name="offset">発射位置から相手への水平差</param>
    /// <param name="radius">相手の半径</param>
    /// <returns>帯に触れるか</returns>
    internal override bool Contains(in StrikeVolume volume, Vector3 offset, float radius) {

        float along = Vector3.Dot(offset, volume.Forward);
        float margin = _thickness * 0.5f + radius;
        return MathF.Abs(Vector3.Dot(offset,
            volume.Right)) <= _width * 0.5f + radius && along >= _length * volume.PreviousProgress - margin && along <= _length * volume.Progress + margin;

    }

}
