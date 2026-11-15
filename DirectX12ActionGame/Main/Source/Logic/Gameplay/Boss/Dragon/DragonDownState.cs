namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 撃墜を5段階で進め、空中拘束の解除と床上の姿勢の引き渡しを調停する。
/// </summary>
internal sealed class DragonDownState : IBossState {

    /// <summary>
    /// 撃墜一回の所有者・設定・倒れる床。
    /// </summary>
    private readonly DragonDownContext _context;
    /// <summary>
    /// 被弾・落下・衝突・もがき・起き上がりの順序。
    /// </summary>
    private readonly StepSequence<DragonDownStep> _steps;
    /// <summary>
    /// 空中拘束の解除後に経路を取り直す段階。
    /// </summary>
    private readonly DragonDownFallStep _fall;
    /// <summary>
    /// 既に接地している時に開始する段階。
    /// </summary>
    private readonly DragonDownLoopStep _down;
    /// <summary>
    /// 拘束解除後に現在地からの落下を取り直す必要があるか。
    /// </summary>
    private bool _wasPositionHeld;

    /// <summary>
    /// 共通HUDへ渡す状態名を取得する。
    /// </summary>
    public string DisplayName => "Break";
    /// <summary>
    /// 撃墜中は小さな被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 撃墜中は重ねてBreakへ入らない。
    /// </summary>
    public bool AcceptsBreak => false;

    /// <summary>
    /// 撃墜の共有データと5段階を組み立てる。
    /// </summary>
    /// <param name="dragon">状態を所有するドラゴン</param>
    /// <param name="settings">読み込み済みの撃墜設定</param>
    internal DragonDownState(DragonBossController dragon, DragonDownSettings settings) {

        _context = new DragonDownContext(dragon, settings);
        _fall = new DragonDownFallStep(_context);
        _down = new DragonDownLoopStep(_context);
        _steps = new StepSequence<DragonDownStep>([new DragonDownHitStep(_context), _fall,
            new DragonDownCrashStep(_context), _down, new DragonDownRecoverStep(_context)]);

    }
    /// <summary>
    /// 判定を止めてBreakを開始し、接地中ならもがく姿勢、空中なら被弾反応から始める。
    /// </summary>
    /// <param name="owner">状態を始めるボス</param>
    public void Enter(BossController owner) {

        owner.Strikes.Clear();
        owner.Timeline.Stop();
        owner.Defense.BeginBreak();
        DragonFooting footing = _context.Owner.Footing;
        _wasPositionHeld = owner.Motor.IsMovementRestricted;
        if (footing.OnFloor && footing.HasGroundSupport(owner, footing.Floor)) {

            _context.Floor = (footing.Floor, footing.Perched);
            _steps.Begin(_down);
            return;

        }
        _steps.Begin();

    }
    /// <summary>
    /// 拘束中は時計を止め、解除後は現在地の床を調べて落下または現在の段階を続ける。
    /// </summary>
    /// <param name="owner">状態を進めるボス</param>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        if (owner.Motor.IsMovementRestricted) {

            _wasPositionHeld = true;
            return;

        }
        if (_wasPositionHeld) {

            _wasPositionHeld = false;
            if (_steps.Current?.FallsAfterHold == true || !_context.Owner.Footing.HasGroundSupport(owner, _context.Floor.Height)) {

                _steps.Jump(_fall);
                return;

            }

        }
        if (_steps.Tick(deltaSeconds)) {

            _context.Owner.Footing.SettleOnFloor(owner, _context.Floor.Height, _context.Floor.Perched);
            owner.NextRecovery = owner.Phase.RecoverySeconds;
            owner.ChangeState(owner.IdleState);

        }

    }
    /// <summary>
    /// 拘束されていない時だけ、現在の段階の接地表示をNativeの時刻へ合わせる。
    /// </summary>
    /// <param name="owner">同期するボス</param>
    public void LateSync(BossController owner) {

        if (!_wasPositionHeld && !owner.Motor.IsMovementRestricted) {

            _steps.Sync();

        }

    }
    /// <summary>
    /// 現在の段階とBreakの倍率を終了し、残っているTimelineを止める。
    /// </summary>
    /// <param name="owner">状態を終了するボス</param>
    public void Exit(BossController owner) {

        _steps.Stop();
        owner.Defense.EndBreak();
        owner.Timeline.Stop();

    }

}
