using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Sceneから渡された着地可能な床を、共通の物理的な着地点検索へ接続する。
/// </summary>
[SceneComponent("BossLandingChecker")]
public sealed class BossLandingChecker : Component {

    /// <summary>
    /// 着地可能な床の実参照を保持する。順序は利用側が指定する。
    /// </summary>
    [SerializeField]
    private GameObject[] surfaces = [];
    /// <summary>
    /// 近くに床がない場合の探索半径を保持する。
    /// </summary>
    [SerializeField]
    private float searchRadius = 16;
    /// <summary>
    /// 開始時に作る検索部品を保持する。
    /// </summary>
    private LandingSurfaceSearch? search;
    /// <summary>
    /// 同じFrame内で同じ位置を調べた結果を共有する。
    /// </summary>
    private readonly Dictionary<Vector3, LandingSurfacePoint?> samples = [];
    /// <summary>
    /// 開始済みの検索を取得する。接続漏れを黙って代用しない。
    /// </summary>
    private LandingSurfaceSearch Search => search ?? throw new InvalidOperationException("着地点チェッカーが開始されていません。");

    /// <summary>
    /// 床とRaycastの参照を検証し、検索を一度だけ構築する。
    /// </summary>
    public override void Start() {

        SettingsValidation.NotNull(surfaces, "BossLandingChecker.surfaces", "着地可能な床の配列を指定してください。");
        SettingsValidation.Require(surfaces.Length > 0 && surfaces.All(surface => surface is not null) && surfaces.Distinct().Count() == surfaces.Length, "BossLandingChecker.surfaces", "着地可能な床の参照を、重複せずに指定してください。");
        SettingsValidation.Number(searchRadius, "BossLandingChecker.searchRadius", 0, inclusiveMinimum: false);
        search = new LandingSurfaceSearch(surfaces, GameObject.RequireComponent<Raycast>("着地点チェッカーにはRaycastを付けてください。"));

    }

    /// <summary>
    /// 新しい移動Frameで、前Frameの照合結果を解除する。
    /// </summary>
    /// <param name="deltaSeconds">今回のFrameで経過した秒数</param>
    public override void Update(float deltaSeconds) => samples.Clear();
    /// <summary>
    /// 物理更新後の位置で再び調べられるようにする。
    /// </summary>
    /// <param name="deltaSeconds">今回のFrameで経過した秒数</param>
    public override void LateUpdate(float deltaSeconds) => samples.Clear();
    /// <summary>
    /// 渡された床の実参照を返す。
    /// </summary>
    /// <param name="index">渡された床の一覧での番号</param>
    /// <returns>配置済みの床。番号が無効ならnull</returns>
    internal GameObject? Surface(int index) => Search.Surface(index);
    /// <summary>
    /// 真下の床と実際の接地点を返す。
    /// </summary>
    /// <param name="desired">希望するWorld位置</param>
    /// <returns>実際の接地点と床。床がなければnull</returns>
    internal LandingSurfacePoint? At(Vector3 desired) {

        if (!samples.TryGetValue(desired, out LandingSurfacePoint? point)) {

            point = Search.At(desired);
            samples.Add(desired, point);

        }

        return point;

    }

    /// <summary>
    /// 指定した余白を確保できる近い着地点を返す。
    /// </summary>
    /// <param name="desired">希望するWorld位置</param>
    /// <param name="margin">床の縁と身体の間に確保する余白</param>
    /// <returns>身体の余白を確保できる接地点。なければnull</returns>
    internal LandingSurfacePoint? Find(Vector3 desired, float margin) => Search.Find(desired, margin, searchRadius);
    /// <summary>
    /// 足元と身体の周囲が床に支えられるかを返す。
    /// </summary>
    /// <param name="point">調べる足元のWorld位置</param>
    /// <param name="margin">床の縁と身体の間に確保する余白</param>
    /// <returns>足元と周囲を床が支えるならtrue</returns>
    internal bool Supports(Vector3 point, float margin) => Search.Supports(point, margin);
    /// <summary>
    /// 接続中の床を越えない移動先を返す。
    /// </summary>
    /// <param name="from">移動元の位置</param>
    /// <param name="to">希望する移動先の位置</param>
    /// <param name="surfaceIndex">接続している床の一覧での番号</param>
    /// <param name="margin">床の縁と身体の間に確保する余白</param>
    /// <returns>同じ床の縁を越えない位置</returns>
    internal Vector3 Limit(Vector3 from, Vector3 to, int surfaceIndex, float margin) => Search.Limit(from, to, surfaceIndex, margin);

}
