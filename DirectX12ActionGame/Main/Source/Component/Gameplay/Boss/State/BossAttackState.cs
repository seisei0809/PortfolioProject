namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃の実行。選ばれた攻撃（BossAttack）を開始から終了まで進め、終わったら硬直付きで待機へ戻る。
/// 跳躍のように続けて別の攻撃へ移る攻撃は、終了時に追撃の攻撃を選び直して同じ状態へ入り直す。
/// </summary>
internal sealed class BossAttackState : IBossState {

    /// <summary>
    /// 次の入場で実行する攻撃を保持する。
    /// </summary>
    private BossAttack? _next;
    /// <summary>
    /// 実行中の攻撃を保持する。
    /// </summary>
    private BossAttack? _current;
    /// <summary>
    /// ボスを保持する。
    /// </summary>
    private BossController? _owner;
    /// <summary>
    /// 攻撃が最後まで終わって抜けるかを保持する。中断で抜けた時だけ攻撃判定を取り消す。
    /// </summary>
    private bool _completed;

    /// <summary>
    /// 実行中の攻撃のIDを表示名にする。
    /// </summary>
    public string DisplayName => _current?.Settings.Id ?? "Attack";
    /// <summary>
    /// 被弾で中断しない状態かを取得する。空中、またはTimelineのスーパーアーマーの窓にいる間。
    /// </summary>
    public bool PreventsFlinch => IsUninterruptible || _owner?.Timeline.IsSuperArmor == true;
    /// <summary>
    /// 攻撃の判定が崩れない時間（攻撃の途中の空中など）はBreakへ移らない。
    /// </summary>
    public bool AcceptsBreak => !IsUninterruptible;

    /// <summary>
    /// 攻撃自身が中断を許さない状態かを取得する。
    /// </summary>
    internal bool IsUninterruptible => _current?.IsUninterruptible == true;

    /// <summary>
    /// 準備した攻撃を開始する。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        _owner = owner;
        _completed = false;
        _current = _next ?? throw new InvalidOperationException("BossAttackState.Prepare must be called before entering.");
        _next = null;
        _current.Enter();

    }
    /// <summary>
    /// 攻撃を進め、終わったら追撃か待機へ移る。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        if (deltaSeconds <= 0.0f || _current is null) {

            return;

        }

        // 移動が前提の攻撃は、準備や移動の途中で位置を拘束されたら中断する。Exitが判定・予兆・Effectを片付け、待機へ戻る。
        if (_current.CancelsWhenRestricted && owner.IsMovementRestricted) {

            owner.NextRecovery = owner.Phase.RecoverySeconds;
            owner.ChangeState(owner.IdleState);
            return;

        }

        owner.SuspendGravity = !_current.UsesGravity;
        if (!_current.Tick(deltaSeconds)) {

            return;

        }

        _completed = true;
        BossAttackSettings settings = _current.Settings;
        owner.Selector.NotifyCompleted(owner.StageIndex, settings.Id);
        BossAttackSettings? followUp = owner.Selector.RequiredAttack(owner.StageIndex) ?? (_current.ChainsToFollowUp ? owner.Selector.ChooseAfterLeap(owner.StageIndex, owner.DistanceToTarget, owner.IsMovementRestricted) : null);
        if (followUp is not null) {

            Prepare(owner, followUp);
            owner.ChangeState(this);
            return;

        }

        owner.NextRecovery = owner.Phase.RecoverySeconds * settings.RecoveryScale;
        owner.ChangeState(owner.IdleState);

    }
    /// <summary>
    /// 攻撃を終え、中断された場合は残っている攻撃判定を取り消す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        _current?.Exit();
        _current = null;
        owner.SuspendGravity = false;
        owner.Timeline.Stop();
        if (!_completed) {

            owner.Strikes.Clear();

        }

    }

    /// <summary>
    /// 次に実行する攻撃を設定から作る。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">実行する攻撃の設定</param>
    internal void Prepare(BossController owner, BossAttackSettings settings) => _next = BossAttackRegistry.Create(owner, settings);

}
