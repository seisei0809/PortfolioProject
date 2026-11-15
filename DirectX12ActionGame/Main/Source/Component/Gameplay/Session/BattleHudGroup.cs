using Seisei3DActionGame.Framework;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 画面遷移でまとめて切り替える戦闘HUDのGameObject群を表す。
/// </summary>
[SceneComponent("BattleHudGroup")]
public sealed class BattleHudGroup : GameObjectGroup {

    /// <summary>
    /// このInstanceだけが表示する戦闘側の参照を保持する。
    /// </summary>
    private BattleHudSources? sources;
    /// <summary>
    /// 一つの表示状態を受け取る敵HUDの部品を保持する。
    /// </summary>
    private BossHudPart[] enemyParts = [];

    /// <summary>
    /// 開始前に接続された表示元を取得する。
    /// </summary>
    internal BattleHudSources Sources => sources ?? throw new InvalidOperationException("戦闘HUDの参照元が接続されていません。");
    /// <summary>
    /// 同じ敵を表示する部品を一度集め、表示状態の重複取得を避ける。
    /// </summary>
    public override void Start() {

        base.Start();
        enemyParts = Scene.GetComponents<BossHudPart>().ToArray();

        // 敵のいないステージでは、敵の表示部品を隠す。
        if (Sources.Enemy is null) {

            foreach (BossHudPart part in enemyParts) {

                part.GameObject.Active = false;

            }

        }

    }
    /// <summary>
    /// 敵の更新後の表示状態を一度取得し、有効なHUD部品へ渡す。
    /// </summary>
    /// <param name="deltaSeconds">このUI Sceneの経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        IEnemyHudSource? enemy = Sources.Enemy;
        if (enemy is null || !enemy.IsHudReady) {

            return;

        }
        BossStatusSnapshot snapshot = enemy.GetHudStatus();
        foreach (BossHudPart part in enemyParts) {

            if (part.Enabled && part.GameObject.ActiveInHierarchy) {

                part.Refresh(snapshot, deltaSeconds);

            }

        }

    }
    /// <summary>
    /// UIを開始する前に表示元を一度だけ接続する。
    /// </summary>
    /// <param name="value">戦闘側の読み取り先</param>
    internal void Bind(BattleHudSources value) {

        if (sources is not null || IsRuntimeStarted) {

            throw new InvalidOperationException("戦闘HUDの参照元はStartより前に一度だけ接続してください。");

        }
        sources = value;

    }

}
