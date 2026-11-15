using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 敵の演出状態と、戦闘Sceneのシネマティック要求に合わせ、通常HUDと黒帯のGameObject群を切り替える。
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
    /// 解決済みのボスを保持する。敵のいないステージではnull。
    /// </summary>
    private IEnemyHudSource? actor;
    /// <summary>
    /// 戦闘Sceneのシネマティック要求を保持する。
    /// </summary>
    private CinematicRequests? requests;

    /// <summary>
    /// グループ参照を検証し、登場演出の初期状態へ合わせる。
    /// </summary>
    public override void Start() {

        BattleHudSources sources = BattleHudSources.For(Scene);
        actor = sources.Enemy;
        requests = CinematicRequests.For(sources.Player.Scene);
        combatHud.RequireComponent<Seisei3DActionGame.UI.GameObjectGroup>("BossCinematicHud.combatHudにはGameObjectGroupが必要です。");
        letterbox.RequireComponent<Seisei3DActionGame.UI.GameObjectGroup>("BossCinematicHud.letterboxにはGameObjectGroupが必要です。");
        Apply(Cinematic);

    }
    /// <summary>
    /// 状態遷移後の演出状態をHUDへ反映する。
    /// </summary>
    /// <param name="deltaSeconds">このSceneの経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        Apply(Cinematic);

    }
    /// <summary>
    /// 敵の演出中か、戦闘Sceneでシネマティックが要求されているかを取得する。
    /// </summary>
    private bool Cinematic => actor?.Cinematic == true || requests?.Active == true;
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
