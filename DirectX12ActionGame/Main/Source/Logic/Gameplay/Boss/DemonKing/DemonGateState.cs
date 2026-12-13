namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 合図があるまで、姿を消して何もせずに待つ状態。合図の後に本来の状態へ切り替える。
/// 第2形態を最初から置いてモデルを準備させ、第1形態の覚醒の場面の終わりに途切れなく登場を始めるために使う。待つ間は狙われず、押し合いも飾りも出さない。
/// </summary>
internal sealed class DemonGateState : IBossState {

    /// <summary>
    /// 合図の後に切り替える状態を保持する。
    /// </summary>
    private readonly IBossState _next;
    /// <summary>
    /// 合図が出たかを返す関数を保持する。
    /// </summary>
    private readonly Func<bool> _released;

    /// <summary>
    /// 状態の表示名を取得する。
    /// </summary>
    public string DisplayName => "Dormant";
    /// <summary>
    /// 待つ間は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 待つ間はBreakを受け付けない。
    /// </summary>
    public bool AcceptsBreak => false;
    /// <summary>
    /// 待つ間は段階の気を消す。
    /// </summary>
    public BossAuraMode AuraMode => BossAuraMode.Hidden;
    /// <summary>
    /// 待つ間は戦闘時間へ含めない。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>常にfalse</returns>
    public bool CountsBattleTime(BossController owner) => false;

    /// <summary>
    /// 合図の後に切り替える状態と、合図を返す関数を受け取る。
    /// </summary>
    /// <param name="next">合図の後の状態</param>
    /// <param name="released">合図が出たかを返す関数</param>
    internal DemonGateState(IBossState next, Func<bool> released) {

        _next = next;
        _released = released;

    }

    /// <summary>
    /// 姿を消し、被弾を受けないようにする。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        owner.SetBodyRendering(false);
        owner.ScriptedInvulnerable = true;
        owner.BodySeparationEnabled = false;
        SetPresence(owner, false);

    }
    /// <summary>
    /// 合図を待ち、出たら本来の状態へ切り替える。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">経過秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        if (_released()) {

            owner.ChangeState(_next);

        }

    }
    /// <summary>
    /// 姿を戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        owner.SetBodyRendering(true);
        owner.ScriptedInvulnerable = false;
        owner.BodySeparationEnabled = true;
        SetPresence(owner, true);

    }
    /// <summary>
    /// 待つ間は狙われず、飾りも出さない。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="present">姿を見せるならtrue</param>
    private static void SetPresence(BossController owner, bool present) {

        if (owner.GameObject.GetComponent<LockOnTarget>() is { } target) {

            target.Suspended = !present;

        }

        if (owner.GameObject.GetComponent<CharacterAdornments>() is { } adornments) {

            adornments.Enabled = present;

        }

    }

}
