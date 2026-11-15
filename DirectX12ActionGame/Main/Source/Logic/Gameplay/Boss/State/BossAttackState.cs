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
    /// 移動の制限で攻撃の進行を止めている間かを保持する。制限が解けた最初のFrameで再開を通知する。
    /// </summary>
    private bool _pausedByHold;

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
    /// 現在実行している攻撃の予告・範囲補助表示の指定を取得する。
    /// </summary>
    internal bool? ShowAreaIndicators => _current?.Settings.ShowAreaIndicators;

    /// <summary>
    /// 全体の表示指定と、判定IDに対応する個別指定を解決する。
    /// </summary>
    /// <param name="strike">表示する判定</param>
    /// <returns>表示指定。指定がなければnull。</returns>
    internal bool? AreaIndicatorsFor(StrikeTimelineEvent strike) {

        BossAttackSettings? settings = _current?.Settings;
        if (settings?.ShowAreaIndicators == false) {

            return false;

        }
        if (settings is not null && settings.AreaIndicators.TryGetValue(strike.AreaIndicatorId, out bool visible)) {

            return visible;

        }
        return settings?.ShowAreaIndicators;

    }
    /// <summary>
    /// 準備した攻撃を開始する。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        _owner = owner;
        _completed = false;
        _pausedByHold = false;
        _current = _next ?? throw new InvalidOperationException("状態へ入る前にBossAttackState.Prepareを呼び出してください。");
        _next = null;
        owner.Selector.NotifyStarted(_current.Settings);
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
        // 決まった位置へ着いてから進む攻撃は、拘束の間は進行を止める。時間だけ進めると、着く前に次の段階へ移ってしまう。
        if (_current.PausesWhenRestricted && owner.IsMovementRestricted) {

            _pausedByHold = true;
            return;

        }
        if (_pausedByHold) {

            _pausedByHold = false;
            _current.ResumeAfterHold();

        }
        if (!_current.Tick(deltaSeconds)) {

            return;

        }

        _completed = true;
        BossAttackSettings settings = _current.Settings;
        owner.Selector.NotifyCompleted(owner.StageIndex, settings.Id);
        BossAttackSettings? followUp = owner.Selector.RequiredAttack(owner.StageIndex) ?? (_current.ChainsToFollowUp ? owner.Selector.ChooseAfterLeap(owner.StageIndex,
            owner.DistanceToTarget, owner.IsMovementRestricted) : null);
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
        owner.GameObject.GetComponent<CharacterAudio>()?.Clear();
        _current = null;
        owner.SuspendGravity = false;
        owner.Timeline.Stop();
        if (!_completed) {

            owner.Strikes.Clear();
            owner.Projectiles.CancelPending();

        }

    }

    /// <summary>
    /// 次に実行する攻撃を設定から作る。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">実行する攻撃の設定</param>
    internal void Prepare(BossController owner, BossAttackSettings settings) => _next = BossAttackRegistry.Create(owner, settings);

}
