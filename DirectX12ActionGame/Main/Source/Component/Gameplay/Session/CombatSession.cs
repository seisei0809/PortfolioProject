using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 戦闘の勝敗と時間を記録する。再戦の操作と画面遷移はアウトゲーム側が扱う。
/// </summary>
[SceneComponent("CombatSession")]
public sealed class CombatSession : Component {

    /// <summary>
    /// PlayerのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? player = null;

    /// <summary>
    /// Start時に解決した戦闘者を保持する。
    /// </summary>
    private CombatSessionBindings? _bound;

    /// <summary>
    /// 現在の戦闘結果を取得する。
    /// </summary>
    public CombatResult Result { get; private set; }
    /// <summary>
    /// 通常戦闘とQTE入力中の時間を取得する。演出の入力待ち・鑑賞区間とポーズは含めない。
    /// </summary>
    public float ElapsedSeconds { get; private set; }
    /// <summary>
    /// 勝敗の判定対象を解決する。
    /// </summary>
    public override void Start() {

        ICombatant combatant = DataValidation.Required(player?.GetComponents<Component>().OfType<ICombatant>().SingleOrDefault(),
            "CombatSession.playerはICombatantを実装している必要があります。");
        _bound = new CombatSessionBindings { Player = combatant, Bosses = Scene.GetComponents<BossController>().ToArray() };

    }
    /// <summary>
    /// 各状態の計測可否を読み、通常戦闘とQTE入力中の時間・勝敗を確定する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Update(float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }


        if (Result != CombatResult.Fighting || !bound.Player.IsRuntimeReady) {

            return;

        }

        // 演出中の計測可否は各状態が答える。操作できる入力待ちも除き、QTEの入力時間は含める。
        if (bound.Player.IsAlive && (bound.Bosses.Length > 0
            ? bound.Bosses.Where(boss => boss.GameObject.ActiveInHierarchy).All(boss => boss.CountsBattleTime)
            : bound.Player is not PlayerController { ControlLocked: true })) {

            ElapsedSeconds += deltaSeconds;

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
        ElapsedSeconds = 0;

    }

}
