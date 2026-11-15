using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 戦闘相手とカメラを共通UI Sceneへ接続し、その戦闘と同じ寿命で所有する。
/// </summary>
[SceneComponent("BattleHudScene")]
public sealed class BattleHudScene : Component, IScenePreparation {

    /// <summary>
    /// 共通UI SceneのAsset Pathを保持する。
    /// </summary>
    [SerializeField]
    private string sceneAsset = string.Empty;
    /// <summary>
    /// 表示元のプレイヤーを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? player = null;
    /// <summary>
    /// 表示元の敵を保持する。敵のいないステージでは指定しない。
    /// </summary>
    [SerializeField]
    private GameObject? enemy = null;
    /// <summary>
    /// 照準を投影するカメラを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? camera = null;

    /// <summary>
    /// 所有しているUI Sceneを保持する。
    /// </summary>
    private Scene? view;
    /// <summary>
    /// 一括表示を切り替えるUIの親グループを保持する。
    /// </summary>
    private BattleHudGroup? group;
    /// <summary>
    /// 画面側が要求した表示状態を保持する。
    /// </summary>
    private bool visible = true;

    /// <summary>
    /// UI描画用のResource準備が完了したかを取得する。
    /// </summary>
    public bool IsPrepared => view?.IsPrepared == true;

    /// <summary>
    /// 配置済みのUIを読み、開始前に型付きの表示元を接続する。
    /// </summary>
    public override void Start() {

        ArgumentException.ThrowIfNullOrWhiteSpace(sceneAsset);
        PlayerController actor = player.RequireComponent<PlayerController>("BattleHudScene.playerにはPlayerControllerが必要です。");
        IEnemyHudSource? opponent = enemy is null ? null : enemy.Components.OfType<IEnemyHudSource>().SingleOrDefault()
            ?? throw new InvalidDataException("BattleHudScene.enemyには敵HUDの参照元を指定してください。");
        Camera projection = camera.RequireComponent<Camera>("BattleHudScene.cameraにはCameraが必要です。");
        Scene candidate = Assets.LoadScene(sceneAsset);
        BattleHudGroup root = candidate.GetComponents<BattleHudGroup>().Single();
        root.Bind(new BattleHudSources(actor, opponent, projection));
        view = SceneManager.Load(candidate);
        group = root;
        Synchronize();

    }
    /// <summary>
    /// 表示と更新時計を所有元の戦闘に合わせる。
    /// </summary>
    /// <param name="deltaSeconds">戦闘Sceneの経過秒数</param>
    public override void LateUpdate(float deltaSeconds) => Synchronize();
    /// <summary>
    /// 戦闘を離れるときに共有UIの今回のInstanceも解放する。
    /// </summary>
    public override void OnDestroy() {

        if (view is not null) {

            try {

                SceneManager.Unload(view);

            }
            finally {

                view = null;
                group = null;

            }

        }

    }
    /// <summary>
    /// 所有元が非表示になった場合にUIも即時に切り替える。
    /// </summary>
    /// <param name="active">所有元が実効有効か</param>
    protected override void OnActiveStateChanged(bool active) => Synchronize();

    /// <summary>
    /// 通常画面と結果画面の表示要求を親へ反映する。
    /// </summary>
    /// <param name="value">表示するか</param>
    internal void SetVisible(bool value) {

        visible = value;
        Synchronize();

    }
    /// <summary>
    /// 親グループの有効状態と、戦闘の停止・時間倍率をUIへ反映する。
    /// </summary>
    private void Synchronize() {

        if (group is not null && view is not null) {

            group.GameObject.Active = visible && GameObject.ActiveInHierarchy && Enabled;
            view.TimeScale = Scene.TimeScale;
            view.TimePause.Set(this, Scene.TimePause.IsPaused);

        }

    }

}
