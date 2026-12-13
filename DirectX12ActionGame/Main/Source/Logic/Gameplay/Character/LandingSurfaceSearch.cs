using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 渡された床だけを対象に、実際のRaycastと共通の接地検査から安全な着地点を求める。
/// </summary>
internal sealed class LandingSurfaceSearch {

    /// <summary>
    /// 着地を許可する床を、呼出し側が指定した順で保持する。
    /// </summary>
    private readonly GameObject[] surfaces;
    /// <summary>
    /// 実際の地形を調べるRaycastを保持する。
    /// </summary>
    private readonly Raycast raycast;
    /// <summary>
    /// すべての許可された床を対象にする支持検査を保持する。
    /// </summary>
    private readonly GroundSupportQuery anySupport;
    /// <summary>
    /// 床ごとの支持検査を一度だけ作って保持する。
    /// </summary>
    private readonly GroundSupportQuery[] supports;
    /// <summary>
    /// 着地対象の実参照と物理検索を受け取る。
    /// </summary>
    /// <param name="surfaces">着地を許可する床</param>
    /// <param name="raycast">地形レイヤーを調べるRaycast</param>
    internal LandingSurfaceSearch(GameObject[] surfaces, Raycast raycast) {

        this.surfaces = surfaces;
        this.raycast = raycast;
        anySupport = new GroundSupportQuery((point, length) => Height(point, length, -1));
        supports = surfaces.Select((_, index) => new GroundSupportQuery((point, length) => Height(point, length, index))).ToArray();

    }

    /// <summary>
    /// 渡された床の部品を取得する。負数や範囲外ならnullを返す。
    /// </summary>
    /// <param name="index">床の番号</param>
    /// <returns>配置済みの床の実参照</returns>
    internal GameObject? Surface(int index) => index >= 0 && index < surfaces.Length ? surfaces[index] : null;
    /// <summary>
    /// 希望位置の真下で、実際に支えている許可済みの床を求める。
    /// </summary>
    /// <param name="desired">調べたいWorld位置</param>
    /// <returns>接地点と床。床がなければnull</returns>
    internal LandingSurfacePoint? At(Vector3 desired) => Probe(desired + Vector3.UnitY * 64, 128, -1);
    /// <summary>
    /// 共通の周辺探索を使い、身体の余白を確保できる近い着地点を求める。
    /// </summary>
    /// <param name="desired">希望するWorld位置</param>
    /// <param name="margin">身体の周囲に確保する余白</param>
    /// <param name="maximumRadius">近くに床がない場合の探索半径</param>
    /// <returns>安全な接地点。見つからなければnull</returns>
    internal LandingSurfacePoint? Find(Vector3 desired, float margin, float maximumRadius) {

        GroundLandingSettings settings = new(desired.Y + 64, 128, 1, maximumRadius, margin, 0.2f);
        Vector3? point = GroundLandingSearch.Find((origin, length) => Height(origin, length, -1), desired, settings);
        return point is Vector3 found ? At(found) : null;

    }

    /// <summary>
    /// 足元と身体の周囲を、既存の接地検査で確認する。
    /// </summary>
    /// <param name="point">接地する足元</param>
    /// <param name="margin">周囲の余白</param>
    /// <returns>許可された床に支えられるか</returns>
    internal bool Supports(Vector3 point, float margin) => anySupport.Supports(point, margin, 0.2f);
    /// <summary>
    /// 同じ床の縁を越えない水平移動先を返す。
    /// </summary>
    /// <param name="from">移動元の足元</param>
    /// <param name="to">希望する移動先の足元</param>
    /// <param name="index">接続している床の番号</param>
    /// <param name="margin">縁に残す余白</param>
    /// <returns>同じ床の内側に制限した位置</returns>
    internal Vector3 Limit(Vector3 from, Vector3 to, int index, float margin) => index >= 0 && index < supports.Length ? supports[index].Limit(from, to, margin, 0.2f) : from;
    /// <summary>
    /// 共通の床検査へ、許可された床の実際の高さを返す。
    /// </summary>
    /// <param name="point">調べる足元のWorld位置</param>
    /// <param name="length">下向きRayの検索距離</param>
    /// <param name="index">渡された床の一覧での番号</param>
    /// <returns>許可された床の高さ。該当しなければnull</returns>
    private float? Height(Vector3 point, float length, int index) => Probe(point, length, index)?.Position.Y;
    /// <summary>
    /// 歩ける面に当たったかと、命中したObjectが指定の床に属するかを確認する。
    /// </summary>
    /// <param name="origin">Rayの始点</param>
    /// <param name="length">下向きRayの検索距離</param>
    /// <param name="requiredIndex">対象を限定する床の番号。負数なら一覧全体</param>
    /// <returns>許可された床の実接地点。該当しなければnull</returns>
    private LandingSurfacePoint? Probe(Vector3 origin, float length, int requiredIndex) {

        if (!raycast.Cast(origin + Vector3.UnitY * 0.1f, -Vector3.UnitY, length + 0.2f, out RaycastHit hit) || hit.Normal.Y < 0.5f || hit.GameObject is not { } owner) {

            return null;

        }

        for (GameObject? current = owner; current is not null; current = current.Parent) {

            int index = Array.IndexOf(surfaces, current);
            if (index >= 0 && (requiredIndex < 0 || requiredIndex == index)) {

                return new LandingSurfacePoint(hit.Position, surfaces[index], index);

            }

        }

        return null;

    }

}
