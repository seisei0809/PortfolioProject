using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 登場の咆哮から登場の終わりまで、ボスの称号と名前の画像を出す。出す・消すはボスの登場の状態が決め、この部品は表示へ写すだけにする。
/// 画像はボスごとに異なるため、ボスのSceneへSpriteRendererと一緒に最初から置いておく。
/// </summary>
[SceneComponent("BossTitleCard")]
public sealed class BossTitleCard : Component {

    /// <summary>
    /// 表示するかを持つボスのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? boss = null;

    /// <summary>
    /// Start時に解決したボスと画像を保持する。
    /// </summary>
    private (BossController Boss, SpriteRenderer Image)? _bound;

    /// <summary>
    /// ボスと、同じGameObjectの画像を解決する。
    /// </summary>
    public override void Start() {

        BossController controller = boss.RequireComponent<BossController>("BossTitleCard.bossにはBossControllerが必要です。");
        SpriteRenderer image = GameObject.RequireComponent<SpriteRenderer>("BossTitleCardと同じGameObjectへSpriteRendererを付けてください。");
        _bound = (controller, image);

    }
    /// <summary>
    /// ボスが称号と名前を出している間だけ画像を表示する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進めるゲーム時間の秒数</param>
    public override void Update(float deltaSeconds) {

        if (_bound is { } bound) {

            bound.Image.Visible = bound.Boss.TitleCardShown;

        }

    }

}
