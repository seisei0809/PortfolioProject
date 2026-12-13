using System.Numerics;

namespace Seisei3DActionGame.Gameplay;
/// <summary>
/// 汎用の着地点チェッカーの結果を、ドラゴンの中央・周辺の床と足場追従へ接続する。
/// </summary>
internal sealed class DragonFloorResolver {

    /// <summary>
    /// 身体の余白と中央の着地半径を保持する。
    /// </summary>
    private readonly DragonFlightSettings settings;
    /// <summary>
    /// Sceneから渡された床の検索担当を保持する。
    /// </summary>
    private readonly BossLandingChecker checker;
    /// <summary>
    /// 移動設定と独立した着地点チェッカーを受け取る。
    /// </summary>
    /// <param name="settings">ドラゴンの移動設定</param>
    /// <param name="checker">Sceneから床を渡された検索担当</param>
    internal DragonFloorResolver(DragonFlightSettings settings, BossLandingChecker checker) {

        this.settings = settings;
        this.checker = checker;

    }

    /// <summary>
    /// 着地点を支える床の実参照から、存在する場合だけ回転部品を取得する。
    /// </summary>
    /// <param name="owner">移動するボス</param>
    /// <param name="lane">最初の床は-1、それ以外は0からの番号</param>
    /// <returns>床に付いた回転部品。固定床ならnull</returns>
    internal RotatingPlatform? Platform(BossController owner, int lane) => checker.Surface(lane + 1)?.GetComponent<RotatingPlatform>();
    /// <summary>
    /// 指定位置を支えている実際の床を、ドラゴンの床番号へ変換する。
    /// </summary>
    /// <param name="position">調べるWorld位置</param>
    /// <returns>最初の床は-1、床がない場合はint.MinValue</returns>
    internal int RegionAt(Vector3 position) => checker.At(position)is { } point ? point.SurfaceIndex - 1 : int.MinValue;
    /// <summary>
    /// チェッカーが返した接地点・実際の高さ・動く床の参照を、一つの着地点にまとめる。
    /// </summary>
    /// <param name="owner">移動するボス</param>
    /// <param name="desired">希望の着地点</param>
    /// <param name="centerRadius">最初の床へ着地する場合の中央からの半径</param>
    /// <returns>床に結び付いた着地点。安全な位置がなければnull</returns>
    internal DragonFloorPoint? Resolve(BossController owner, Vector3 desired, float centerRadius) {

        LandingSurfacePoint? point = checker.Find(desired, settings.Landing.EdgeMargin);
        if (point is { SurfaceIndex: 0 } central) {

            // 中央へ降りる距離は攻撃の設定を使う。床の可否と高さは物理検索へ任せる。
            Vector3 center = new(settings.Lanes.Center[0], central.Position.Y, settings.Lanes.Center[1]);
            Vector3 offset = GameMath.Flat(central.Position - center);
            if (offset.Length() > centerRadius) {

                point = checker.Find(center + Vector3.Normalize(offset) * centerRadius, settings.Landing.EdgeMargin);

            }

        }

        return point is { } found ? new DragonFloorPoint(found.Position, found.SurfaceIndex - 1, found.Position.Y, found.Surface.GetComponent<RotatingPlatform>()) : null;

    }

    /// <summary>
    /// 接続している実際の床の縁を越えない移動先を返す。
    /// </summary>
    /// <param name="owner">移動するボス</param>
    /// <param name="from">移動元</param>
    /// <param name="to">希望する移動先</param>
    /// <param name="lane">接続している床番号</param>
    /// <returns>縁の手前に制限した移動先</returns>
    internal Vector3 Limit(BossController owner, Vector3 from, Vector3 to, int lane) {

        float height = checker.At(from)?.Position.Y ?? from.Y;
        Vector3 point = checker.Limit(new Vector3(from.X, height, from.Z), new Vector3(to.X, height, to.Z), lane + 1, settings.Landing.EdgeMargin);
        return new Vector3(point.X, to.Y, point.Z);

    }

    /// <summary>
    /// チェッカーが許可した床で、足元と身体の余白を確認する。
    /// </summary>
    /// <param name="owner">接地するボス</param>
    /// <param name="point">足元の位置</param>
    /// <returns>床に安全に支えられるか</returns>
    internal bool Supports(BossController owner, Vector3 point) => checker.Supports(point, settings.Landing.EdgeMargin);

}
