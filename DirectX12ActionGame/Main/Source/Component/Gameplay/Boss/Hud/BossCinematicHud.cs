using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出の操作停止状態に合わせ、通常HUDと黒帯のGameObject群を切り替える。
/// </summary>
[SceneComponent("BossCinematicHud")]
public sealed class BossCinematicHud : Component {

    /// <summary>
    /// 通常HUDのグループObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? combatHud = null;
    /// <summary>
    /// 黒帯のグループObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? letterbox = null;

    /// <summary>
    /// 解決済みのボスを保持する。
    /// </summary>
    private IEnemyHudSource? actor;

    /// <summary>
    /// グループ参照を検証し、登場演出の初期状態へ合わせる。
    /// </summary>
    public override void Start() {

        actor = BattleHudSources.For(Scene).Enemy;
        combatHud.RequireComponent<Seisei3DActionGame.UI.GameObjectGroup>("BossCinematicHud.combatHudにはGameObjectGroupが必要です。");
        letterbox.RequireComponent<Seisei3DActionGame.UI.GameObjectGroup>("BossCinematicHud.letterboxにはGameObjectGroupが必要です。");
        Apply(actor.Cinematic);

    }
    /// <summary>
    /// 状態遷移後の演出状態をHUDへ反映する。
    /// </summary>
    /// <param name="deltaSeconds">このSceneの経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (actor is not null) {

            Apply(actor.Cinematic);

        }

    }
    /// <summary>
    /// 描画設定を変更せず、通常HUDと黒帯のObjectを切り替える。
    /// </summary>
    /// <param name="cinematic">演出中ならtrue</param>
    private void Apply(bool cinematic) {

        if (combatHud is not null && letterbox is not null) {

            combatHud.Active = !cinematic;
            letterbox.Active = cinematic;

        }

    }

}
