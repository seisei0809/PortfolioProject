using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 戦闘の決着と再戦を管理する。Playerか敵が全滅したら結果を出し、Restart入力で全員を初期状態へ戻す。
/// </summary>
[SceneComponent("CombatSession")]
public sealed class CombatSession : Component {

    /// <summary>
    /// PlayerのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? player = null;
    /// <summary>
    /// 再戦時に視点を戻すCamera RigのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? cameraRig = null;
    /// <summary>
    /// Restart Actionを含むAction Map名を保持する。
    /// </summary>
    [SerializeField]
    private string actionMap = "System";
    /// <summary>
    /// 再戦のAction名を保持する。
    /// </summary>
    [SerializeField]
    private string restartAction = "Restart";
    /// <summary>
    /// 敵の無敵（HPが減らない）を切り替えるAction名を保持する。
    /// </summary>
    [SerializeField]
    private string enemyInvincibleAction = "EnemyInvincible";

    /// <summary>
    /// Playerを保持する。
    /// </summary>
    private ICombatant? _player;
    /// <summary>
    /// 解決済みRestart Actionを保持する。
    /// </summary>
    private InputAction? _restart;
    /// <summary>
    /// 解決済みの敵無敵切り替えActionを保持する。
    /// </summary>
    private InputAction? _enemyInvincible;

    /// <summary>
    /// 現在の戦闘結果を取得する。
    /// </summary>
    public CombatResult Result { get; private set; }
    /// <summary>
    /// 敵が無敵（HPが減らない）かを取得する。
    /// </summary>
    public bool EnemyInvincible { get; private set; }

    /// <summary>
    /// 参照と入力を解決する。
    /// </summary>
    public override void Start() {

        _player = player?.GetComponents<Component>().OfType<ICombatant>().SingleOrDefault() ?? throw new InvalidDataException("CombatSession.player must implement ICombatant.");
        InputActionMap map = Input.GetActionMap(actionMap);
        _restart = map.GetAction(restartAction);
        _enemyInvincible = map.GetAction(enemyInvincibleAction);

    }
    /// <summary>
    /// 決着を判定し、Restart入力で再戦する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Update(float deltaSeconds) {

        if (_restart!.WasPressedThisFrame()) {

            Restart();
            return;

        }

        // 練習用に、敵のHPが減らない状態を切り替える。命中や怯み、スキルの溜まり方はそのまま。
        if (_enemyInvincible!.WasPressedThisFrame()) {

            EnemyInvincible = !EnemyInvincible;
            foreach (Character character in CombatRegistry.For(Scene).Characters) {

                if (character.Team != _player!.Team) {

                    character.KeepHealth = EnemyInvincible;

                }

            }

        }

        if (Result != CombatResult.Fighting || !_player!.IsRuntimeReady) {

            return;

        }

        // Playerの撃破を先に見て、同じFrameに相打ちになった場合は敗北にする。
        if (!_player.IsAlive) {

            Result = CombatResult.Defeat;
            return;

        }

        bool anyEnemy = false;
        foreach (Character character in CombatRegistry.For(Scene).Characters) {

            if (character.Team != _player.Team && character.IsRuntimeReady) {

                anyEnemy = true;
                if (character.IsAlive) {

                    return;

                }

            }

        }

        if (anyEnemy) {

            Result = CombatResult.Victory;

        }

    }
    /// <summary>
    /// 全Character、Camera、妖精を初期状態へ戻す。
    /// </summary>
    public void Restart() {

        foreach (Character character in CombatRegistry.For(Scene).Characters) {

            if (character.IsRuntimeReady) {

                character.ResetCharacter();

            }

        }

        cameraRig?.GetComponent<PlayerCameraRig>()?.ResetView();
        foreach (FairyCompanion fairy in Scene.GetComponents<FairyCompanion>()) {

            fairy.ResetPosition();

        }

        Result = CombatResult.Fighting;

    }

}
