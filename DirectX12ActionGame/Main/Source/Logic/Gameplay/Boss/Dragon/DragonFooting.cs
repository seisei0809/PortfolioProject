using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンが接続する床を所有し、安全な着地点・移動範囲・立ち位置を返す。
/// </summary>
internal sealed class DragonFooting {

    /// <summary>
    /// 中央と回廊の配置、接地の高さと許容誤差。
    /// </summary>
    private readonly DragonFlightSettings _settings;
    /// <summary>
    /// 床のRaycastと回廊の検索結果。攻撃と通常移動で共有する。
    /// </summary>
    private readonly DragonFloorResolver _floors;

    /// <summary>
    /// 接地時に動きの段階へ通知する。同じ所有者のLocomotionだけが購読する。
    /// </summary>
    internal event Action<BossController>? Settled;
    /// <summary>
    /// 足場の接続を解除する前に、動きの段階へ表示補正の終了を通知する。
    /// </summary>
    internal event Action<BossController>? Leaving;

    /// <summary>
    /// 床に留まる動きの間だけtrue。小跳びと足踏みも同じ床を使う。
    /// </summary>
    internal bool OnFloor { get; private set; }
    /// <summary>
    /// 回廊専用の姿勢を使うか。回廊上でも通常の地上姿勢ならfalse。
    /// </summary>
    internal bool Perched { get; private set; }
    /// <summary>
    /// 接地先の上面のWorld高さ（m）。降下や離陸の途中でも同じ基準を使う。
    /// </summary>
    internal float Floor { get; private set; }
    /// <summary>
    /// 接続中の回廊の番号。中央の床と未接続は-1。
    /// </summary>
    internal int Lane { get; private set; } = -1;
    /// <summary>
    /// 接続中の回転する足場。中央と未接続はnull。
    /// </summary>
    internal RotatingPlatform? Platform { get; private set; }
    /// <summary>
    /// Clip内の高さをWorldへ換算する倍率。開始・接地時に所有者から取得する。
    /// </summary>
    internal float ModelScale { get; private set; } = 1.0f;
    /// <summary>
    /// 中央の床の基準位置を取得する。
    /// </summary>
    internal Vector3 FloorCenter => new(_settings.Lanes.Center[0], _settings.Landing.FloorHeight, _settings.Lanes.Center[1]);
    /// <summary>
    /// 床上面から論理位置までの高さ（m）を取得する。
    /// </summary>
    internal float StandOffset => _settings.Landing.StandHeight * ModelScale;

    /// <summary>
    /// 配置と接地の定義から、床の検索窓口を作る。
    /// </summary>
    /// <param name="settings">配置と接地の設定</param>
    internal DragonFooting(DragonFlightSettings settings, BossLandingChecker checker) {

        _settings = settings;
        _floors = new DragonFloorResolver(settings, checker);
        Floor = settings.Landing.FloorHeight;

    }
    /// <summary>
    /// 再戦・離陸後の床接続を初期状態へ戻す。
    /// </summary>
    internal void Reset() {

        OnFloor = false;
        Perched = false;
        Floor = _settings.Landing.FloorHeight;
        Lane = -1;
        Platform = null;

    }
    /// <summary>
    /// 移動の段階が床に留まる間だけ、地上の制限を有効にする。
    /// </summary>
    /// <param name="grounded">床に留まる動きか</param>
    internal void SetGrounded(bool grounded) => OnFloor = grounded;
    /// <summary>
    /// 降下に使う基準の高さを設定する。回転する床への接続は着地開始時に行う。
    /// </summary>
    /// <param name="height">着地先の床上面のWorld高さ（m）</param>
    internal void SetLandingHeight(float height) => Floor = height;
    /// <summary>
    /// 着地後に回廊専用の構えを使うかを決める。
    /// </summary>
    /// <param name="perched">回廊専用の構えを使うか</param>
    internal void SelectLandingPose(bool perched) => Perched = perched;
    /// <summary>
    /// 所有者の拡大率を接地高さへ反映する。
    /// </summary>
    /// <param name="owner">高さの基準となるボス</param>
    internal void UpdateScale(BossController owner) => ModelScale = owner.GameObject.Transform.Scale[1];
    /// <summary>
    /// 接地先へ結び付け、床上の立ち位置へ置いて通常の地上動作へ通知する。
    /// </summary>
    /// <param name="owner">接地したボス</param>
    /// <param name="floor">床上面のWorld高さ（m）</param>
    /// <param name="perched">回廊専用の姿勢を使うか</param>
    internal void SettleOnFloor(BossController owner, float floor, bool perched) {

        UpdateScale(owner);
        Floor = floor;
        Lane = _floors.RegionAt(owner.Position);
        Platform = _floors.Platform(owner, Lane);
        Perched = perched;
        OnFloor = true;
        Settled?.Invoke(owner);
        Vector3 position = owner.Position;
        owner.Motor.Teleport(new Vector3(position.X, Floor + StandOffset + owner.FootOffset, position.Z));

    }
    /// <summary>
    /// 現在の高さと直下の実際の床から、地上姿勢を維持できるかを調べる。
    /// </summary>
    /// <param name="owner">足元を調べるボス</param>
    /// <param name="floor">支えとなる床の上面の高さ</param>
    /// <returns>床に立てる位置ならtrue</returns>
    internal bool HasGroundSupport(BossController owner, float floor) {

        Vector3 position = owner.Position;
        return MathF.Abs(position.Y - (floor + StandOffset)) <= _settings.ArriveTolerance
            && _floors.Supports(owner, new Vector3(position.X, floor, position.Z));

    }
    /// <summary>
    /// 表示補正の終了を通知して足場への接続を解除する。高さの基準は次の着地まで保持する。
    /// </summary>
    /// <param name="owner">床から離れるボス</param>
    internal void LeaveFloor(BossController owner) {

        Leaving?.Invoke(owner);
        Perched = false;
        Lane = -1;
        Platform = null;
        OnFloor = false;

    }
    /// <summary>
    /// 相手のいる床から欠け目を避けた着地点を求める。
    /// </summary>
    /// <param name="owner">移動するボス</param>
    /// <param name="desired">狙いたい位置</param>
    /// <param name="centerRadius">中央に降りる場合の半径の上限</param>
    /// <returns>足場に結び付いた着地点。見つからなければnull</returns>
    internal DragonFloorPoint? FindLanding(BossController owner, Vector3 desired, float centerRadius) => _floors.Resolve(owner, desired, centerRadius);
    /// <summary>
    /// 今いる床の縁や欠け目を越えない移動先を返す。
    /// </summary>
    /// <param name="owner">移動するボス</param>
    /// <param name="from">移動の開始位置</param>
    /// <param name="to">移動の希望位置</param>
    /// <returns>同じ床の範囲に収めた位置</returns>
    internal Vector3 LimitFloorMotion(BossController owner, Vector3 from, Vector3 to) => _floors.Limit(owner, from, to, Lane);
    /// <summary>
    /// 着地点の高さ・回廊・回転部品を同じ点の情報へ揃える。
    /// </summary>
    /// <param name="point">使う床の着地点</param>
    internal void BindFloor(DragonFloorPoint point) {

        Floor = point.Height;
        Lane = point.Lane;
        Platform = point.Platform;

    }
    /// <summary>
    /// 指定位置を支える床の番号を返す。床がなければint.MinValue。
    /// </summary>
    /// <param name="position">調べるWorld位置</param>
    /// <returns>中央は-1、それ以外は参照順に0からの番号</returns>
    internal int RegionAt(Vector3 position) => _floors.RegionAt(position);
    /// <summary>
    /// 回廊の上で必要になった時に、回転する部品を一度だけ取得する。
    /// </summary>
    /// <param name="owner">同じSceneのボス</param>
    internal void ResolvePlatform(BossController owner) => Platform ??= _floors.Platform(owner, Lane);

}
