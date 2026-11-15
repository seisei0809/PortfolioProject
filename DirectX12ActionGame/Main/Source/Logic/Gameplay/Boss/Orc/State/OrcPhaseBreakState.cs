namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// HPの区切りからアッパーまでを段階の列で進め、次の形態へ接続する。
/// </summary>
internal sealed class OrcPhaseBreakState : IOrcBossState {

    /// <summary>
    /// のけぞり後に入る、次の形態の覚醒状態。
    /// </summary>
    private readonly OrcEmpowerState _empower;
    /// <summary>
    /// 現在の区切りが借りている操作・表示・構図。
    /// </summary>
    private OrcPhaseBreakContext? _context;
    /// <summary>
    /// 膝つき・入力待ち・構え・アッパー・のけぞりの順序。
    /// </summary>
    private StepSequence<OrcPhaseBreakStep>? _steps;

    /// <summary>
    /// 表示用の状態名を取得する。
    /// </summary>
    public string DisplayName => "PhaseBreak";
    /// <summary>
    /// 溜めの構図の間だけ、ボスのオーラを出さない。それ以外は通常どおり追従させる。
    /// </summary>
    public BossAuraMode AuraMode => _context?.AuraMode ?? BossAuraMode.Follow;
    /// <summary>
    /// 膝をついている間も演出の間も、被弾の反応を受けない。HPは区切りのまま止める。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 崩れからのBreakへは移らない。
    /// </summary>
    public bool AcceptsBreak => false;

    /// <summary>
    /// 次の形態へ進む時の覚醒状態を受け取る。
    /// </summary>
    /// <param name="empower">次の形態の覚醒状態</param>
    internal OrcPhaseBreakState(OrcEmpowerState empower) {

        ArgumentValidation.NotNull(empower);
        _empower = empower;

    }
    /// <summary>
    /// Actorの接続を作り、膝つきの段階から始める。
    /// </summary>
    /// <param name="owner">演出を所有するオーク</param>
    public void Enter(OrcBossController owner) {

        _context = new OrcPhaseBreakContext(owner);
        _steps = new StepSequence<OrcPhaseBreakStep>([new OrcKneelStep(_context), new OrcUppercutPromptStep(_context),
            new OrcUppercutReadyStep(_context), new OrcUppercutStrikeStep(_context), new OrcUppercutRecoilStep(_context)]);
        _steps.Begin();

    }
    /// <summary>
    /// 現在の段階を進め、命中前の死亡なら中断し、終了なら次の形態へ渡す。
    /// </summary>
    /// <param name="owner">演出を所有するオーク</param>
    /// <param name="deltaSeconds">ヒットストップを除いた行動秒数</param>
    public void Tick(OrcBossController owner, float deltaSeconds) {

        if (!owner.Target.IsAlive && _steps?.Current?.ContinuesAfterPlayerDeath != true) {

            owner.NextRecovery = owner.Phase.RecoverySeconds;
            owner.ChangeState(owner.IdleState);
            return;

        }
        if (_steps?.Tick(deltaSeconds) == true) {

            Finish(owner);

        }

    }
    /// <summary>
    /// 入力待ちとアッパーの演出を戦闘時間へ含めない。
    /// </summary>
    /// <param name="owner">演出を所有するボス</param>
    /// <returns>常にfalse</returns>
    public bool CountsBattleTime(OrcBossController owner) => false;
    /// <summary>
    /// Nativeの現在の骨が確定した後、実行中の段階へ通知する。
    /// </summary>
    /// <param name="owner">演出を所有するオーク</param>
    public void LateSync(OrcBossController owner) => _steps?.Sync();
    /// <summary>
    /// 中断と完了の両方で、操作と表示を元へ戻す。
    /// </summary>
    /// <param name="owner">演出を所有するオーク</param>
    public void Exit(OrcBossController owner) {

        _steps?.Stop();
        _context?.Restore();
        _steps = null;
        _context = null;

    }
    /// <summary>
    /// 区切りを1つ進め、次の初手を跳躍に固定してから、覚醒の演出（強化のある形態）か待機へ移る。
    /// </summary>
    /// <param name="owner">ボス</param>
    private void Finish(OrcBossController owner) {

        owner.StageIndex++;
        owner.Player.SetExpressionOverride(null);
        // 両ボーダーとも次の初手だけは跳躍に固定し、速い段階で突進を突然引かないようにする。
        owner.IdleState.PrepareOpening(owner.Profile.GetAttack(owner.Profile.Selection.LeapAttack));
        if (owner.Phase.Empower is not null) {

            owner.ChangeState(_empower);
            return;

        }

        owner.NextRecovery = owner.Phase.RecoverySeconds;
        owner.ChangeState(owner.IdleState);

    }

}
