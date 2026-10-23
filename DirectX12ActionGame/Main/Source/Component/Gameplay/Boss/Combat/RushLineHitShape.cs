using System.Numerics;

using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 突進する本体の前方に追従する箱。直前のFrameからの移動だけを掃引する。
/// </summary>
internal sealed class RushLineHitShape : HitShape {

    /// <summary>
    /// 最大の到達距離を保持する。
    /// </summary>
    private readonly float _length;
    /// <summary>
    /// 本体より前方へ届く距離を保持する。
    /// </summary>
    private readonly float _leadingReach;
    /// <summary>
    /// 本体前方の判定幅を保持する。
    /// </summary>
    private readonly float _width;

    /// <summary>
    /// 箱形状を取得する。
    /// </summary>
    internal override PhysicsShape ColliderShape => PhysicsShape.Box;
    /// <summary>
    /// Frame間の移動によるすり抜けを掃引で補う。
    /// </summary>
    internal override bool Swept => true;

    /// <summary>
    /// 最大距離・幅・本体前方の到達距離を設定する。
    /// </summary>
    /// <param name="length">最大距離</param>
    /// <param name="width">帯の幅</param>
    /// <param name="leadingReach">本体前方の到達距離</param>
    private RushLineHitShape(float length, float width, float leadingReach) {

        _length = length;
        _leadingReach = leadingReach;
        _width = width;

    }

    /// <summary>
    /// 本体の足元から前端までの短い箱を配置する。
    /// </summary>
    /// <param name="volume">現在の範囲</param>
    /// <param name="height">全高</param>
    /// <returns>形状配置</returns>
    internal override ColliderPose GetCollider(in StrikeVolume volume, float height) {

        Vector3 source = ResolveSource(volume);
        Vector3 center = source + volume.Forward * (_leadingReach * 0.5f) + Vector3.UnitY * (height * 0.5f);
        return new(center, new Vector3(_width, height, _leadingReach), center);

    }
    /// <summary>
    /// 経路の予告表示に使う、実際に進んだ割合を求める。判定の箱はこの割合で伸ばさない。
    /// </summary>
    /// <param name="timeProgress">持続時間の進行度（未使用）</param>
    /// <param name="displacement">発生位置から攻撃者までの移動量</param>
    /// <param name="forward">突進の正面</param>
    /// <returns>本体の前端までの距離を最大距離で割った割合</returns>
    internal override float GetProgress(float timeProgress, Vector3 displacement, Vector3 forward) => Math.Clamp((Math.Max(0.0f, Vector3.Dot(displacement, forward)) + _leadingReach) / _length, 0.0f, 1.0f);
    /// <summary>
    /// 現在の本体から前端までの箱への水平な接触を判定する。
    /// </summary>
    /// <param name="volume">判定の現在の範囲</param>
    /// <param name="offset">対象までの水平な距離</param>
    /// <param name="radius">対象の半径</param>
    /// <returns>帯に接触している場合はtrue</returns>
    internal override bool Contains(in StrikeVolume volume, Vector3 offset, float radius) {

        Vector3 relative = volume.Origin + offset - ResolveSource(volume);
        float along = Vector3.Dot(relative, volume.Forward);
        return along >= -radius && along <= _leadingReach + radius && MathF.Abs(Vector3.Dot(relative, volume.Right)) <= _width * 0.5f + radius;

    }
    /// <summary>
    /// 突進に必要な設定を検証し、本体に追従する箱を作る。
    /// </summary>
    /// <param name="value">判定の設定</param>
    /// <returns>突進の帯</returns>
    internal static HitShape Create(StrikeTimelineEvent value) {

        SettingsValidation.Require(value.Grow && !value.Follow, "strike.rush", "grow must be true and follow must be false");
        SettingsValidation.Number(value.Length, "strike.rush.length", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(value.Width, "strike.rush.width", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(value.Radius, "strike.rush.radius", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(value.Radius <= value.Length, "strike.rush.radius", "radius must be at most length");

        return new RushLineHitShape(value.Length, value.Width, value.Radius);

    }

    /// <summary>
    /// 実行時は攻撃者の現在位置を使い、予測時だけ経路の進行度から位置を求める。
    /// </summary>
    /// <param name="volume">現在位置または予測範囲</param>
    /// <returns>本体を基準にした判定の足元</returns>
    private Vector3 ResolveSource(in StrikeVolume volume) {

        return volume.SourceOrigin ?? volume.Origin + volume.Forward * Math.Max(0.0f, _length * volume.Progress - _leadingReach);

    }

}
