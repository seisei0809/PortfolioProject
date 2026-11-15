using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 中央と回廊の床を調べ、欠け目や縁を避けて着地点と地上の移動範囲を求める。
/// </summary>
internal sealed class DragonFloorResolver {

    // 同じ床として扱う高低差（m）。回廊の上面のわずかな凹凸を、別の床の段差と区別するための許容幅。
    private const float SameFloorHeightTolerance = 0.2f;

    /// <summary>
    /// 床の配置と着地の設定を保持する。
    /// </summary>
    private readonly DragonFlightSettings _settings;
    /// <summary>
    /// 各回廊を動かす部品を保持する。初回に一度だけ検索する。
    /// </summary>
    private RotatingPlatform?[]? _platforms;
    /// <summary>
    /// 地形Raycastを使う共通の床の検査部品を保持する。
    /// </summary>
    private GroundSupportQuery? _support;

    /// <summary>
    /// 配置と着地の設定を受け取る。
    /// </summary>
    /// <param name="settings">飛行の設定</param>
    internal DragonFloorResolver(DragonFlightSettings settings) {

        _settings = settings;

    }
    /// <summary>
    /// 床の番号に対応する回転部品を返す。
    /// </summary>
    /// <param name="owner">床と同じSceneのボス</param>
    /// <param name="lane">床の番号。中央は-1</param>
    /// <returns>回転する足場。中央はnull</returns>
    internal RotatingPlatform? Platform(BossController owner, int lane) {

        if (_platforms is null) {

            RotatingPlatform[] platforms = owner.Scene.GetComponents<RotatingPlatform>().ToArray();
            _platforms = _settings.Lanes.Lanes.Select(l => platforms.FirstOrDefault(p => p.GameObject.Name == l.Platform)
                ?? throw new InvalidDataException($"回廊を動かすRotatingPlatformが見つかりません: {l.Platform}")).ToArray();

        }
        return lane < 0 ? null : _platforms[lane];

    }
    /// <summary>
    /// 指定位置に近い同じ床から、安全に降りられる点を探す。回廊の穴は実際の床判定で避ける。
    /// </summary>
    /// <param name="owner">床を調べるボス</param>
    /// <param name="desired">狙いたいWorld位置</param>
    /// <param name="centerRadius">中央へ降りる場合の半径の上限</param>
    /// <returns>足場に結び付いた着地点。見つからなければnull</returns>
    internal DragonFloorPoint? Resolve(BossController owner, Vector3 desired, float centerRadius) {

        Vector3 center = new(_settings.Lanes.Center[0], 0.0f, _settings.Lanes.Center[1]);
        Vector3 offset = GameMath.Flat(desired - center);
        int lane = _settings.Lanes.LaneAt(offset.Length());
        float height = lane < 0 ? _settings.Landing.FloorHeight : _settings.Lanes.Lanes[lane].Top;
        float margin = _settings.Landing.EdgeMargin;
        float radius = lane < 0 ? MathF.Min(offset.Length(), centerRadius)
            : Math.Clamp(offset.Length(), _settings.Lanes.Lanes[lane].Inner + margin, _settings.Lanes.Lanes[lane].Outer - margin);
        float angle = MathF.Atan2(offset.Z, offset.X);
        for (int step = 0; step <= 36; ++step) {

            // 同じ角度から左右へ交互に探し、遠い別の床へ勝手に戻さない。
            float turn = GameMath.DegreesToRadians(5.0f * ((step + 1) / 2) * (step % 2 == 0 ? -1.0f : 1.0f));
            Vector3 point = center + new Vector3(MathF.Cos(angle + turn) * radius, height, MathF.Sin(angle + turn) * radius);
            if (Supports(owner, point)) {

                return new DragonFloorPoint(point, lane, height, Platform(owner, lane));

            }

        }

        return null;

    }
    /// <summary>
    /// 指定した床からはみ出さない、直線移動の終点を返す。
    /// </summary>
    /// <param name="owner">移動するボス</param>
    /// <param name="from">移動の開始位置</param>
    /// <param name="to">移動の希望位置</param>
    /// <param name="lane">移動する床の番号</param>
    /// <returns>縁や欠け目の手前までに収めた位置</returns>
    internal Vector3 Limit(BossController owner, Vector3 from, Vector3 to, int lane) {

        float height = lane < 0 ? _settings.Landing.FloorHeight : _settings.Lanes.Lanes[lane].Top;
        Vector3 limited = Support(owner).Limit(new Vector3(from.X, height, from.Z), new Vector3(to.X, height, to.Z),
            _settings.Landing.EdgeMargin, SameFloorHeightTolerance);
        return new Vector3(limited.X, to.Y, limited.Z);

    }

    /// <summary>
    /// 床の高さと、胴体を支える範囲に床があることを調べる。
    /// </summary>
    /// <param name="owner">床を調べるボス</param>
    /// <param name="point">調べる位置</param>
    /// <returns>床が途切れずにある場合はtrue</returns>
    internal bool Supports(BossController owner, Vector3 point) => Support(owner).Supports(point, _settings.Landing.EdgeMargin, SameFloorHeightTolerance);
    /// <summary>
    /// 同じボスの地形検索を共通の床検査へ一度だけ接続する。
    /// </summary>
    /// <param name="owner">地形を問い合わせるボス</param>
    /// <returns>床の検査部品</returns>
    private GroundSupportQuery Support(BossController owner) => _support ??= new GroundSupportQuery(owner.Projectiles.ProbeGround);

}
