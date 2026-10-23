using Seisei3DActionGame.Data;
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
    /// Start時に解決した戦闘者と再戦の入力をまとめて保持する。
    /// </summary>
    private SessionBound? _bound;

    /// <summary>
    /// 現在の戦闘結果を取得する。
    /// </summary>
    public CombatResult Result { get; private set; }
    /// <summary>
    /// 参照と入力を解決する。
    /// </summary>
    public override void Start() {

        ICombatant combatant = DataValidation.Required(player?.GetComponents<Component>().OfType<ICombatant>().SingleOrDefault(), "CombatSession.player must implement ICombatant.");
        InputActionMap map = Input.GetActionMap(actionMap);
        _bound = new SessionBound { Player = combatant, Restart = map.GetAction(restartAction) };

    }
    /// <summary>
    /// 決着を判定し、Restart入力で再戦する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Update(float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        if (bound.Restart.WasPressedThisFrame()) {

            Restart();
            return;

        }

        if (Result != CombatResult.Fighting || !bound.Player.IsRuntimeReady) {

            return;

        }

        // Playerの撃破を先に見て、同じFrameに相打ちになった場合は敗北にする。
        if (!bound.Player.IsAlive) {

            Result = CombatResult.Defeat;
            return;

        }

        bool anyEnemy = false;
        foreach (Character character in CombatRegistry.For(Scene).Characters) {

            if (character.Team != bound.Player.Team && character.IsRuntimeReady) {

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
    /// 全Characterを初期状態へ戻し、その後に登録された部品（Camera・妖精など）を順序どおりに戻す。
    /// </summary>
    public void Restart() {

        CombatRegistry registry = CombatRegistry.For(Scene);
        foreach (Character character in registry.Characters) {

            if (character.IsRuntimeReady) {

                character.ResetCharacter();

            }

        }

        foreach (ICombatRestartable restartable in registry.Restartables) {

            restartable.RestartCombat();

        }

        Result = CombatResult.Fighting;

    }

    /// <summary>
    /// Start時に解決した戦闘者と再戦の入力をまとめる。
    /// </summary>
    private sealed class SessionBound {

        /// <summary>
        /// プレイヤーの戦闘者を取得する。
        /// </summary>
        internal required ICombatant Player { get; init; }
        /// <summary>
        /// 再戦の入力を取得する。
        /// </summary>
        internal required InputAction Restart { get; init; }

    }

}
