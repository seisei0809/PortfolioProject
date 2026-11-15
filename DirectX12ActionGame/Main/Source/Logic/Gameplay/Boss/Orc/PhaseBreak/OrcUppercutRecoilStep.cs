using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 命中の効果と実時間の押し戻しを始め、跳躍と後続の妖精を見届けて次へ渡す。
/// </summary>
internal sealed class OrcUppercutRecoilStep : OrcPhaseBreakStep {

    /// <summary>
    /// のけぞりの再生が終わったかを保持する。
    /// </summary>
    private bool _recoilPlayed;
    /// <summary>
    /// のけぞりの後の残り秒数を保持する。
    /// </summary>
    private float _recoilRemaining;
    /// <summary>
    /// 命中後の時間の遅れを、ヒットストップが終わってから始めたかを保持する。
    /// </summary>
    private bool _impactSlowStarted;
    /// <summary>
    /// 命中後にボスが離れ始めてからの実時間の秒数を保持する。
    /// </summary>
    private float _knockElapsed;
    /// <summary>
    /// 離れ始める時のボスの足元の位置を保持する。
    /// </summary>
    private Vector3 _knockStart;
    /// <summary>
    /// ボスがPlayerから離れる水平方向を保持する。
    /// </summary>
    private Vector3 _knockDirection;

    /// <summary>
    /// Playerが倒れていても、命中済みの演出を完了まで進める。
    /// </summary>
    internal override bool ContinuesAfterPlayerDeath => true;

    /// <summary>
    /// 同じ区切りの演出の状態を受け取る。
    /// </summary>
    /// <param name="context">演出全体が所有する接続先</param>
    internal OrcUppercutRecoilStep(OrcPhaseBreakContext context) : base(context) {

        _recoilRemaining = context.RecoilSeconds;

    }
    /// <summary>
    /// この段階の時計を戻して、姿勢と表示を準備する。
    /// </summary>
    public override void Enter() {

        base.Enter();
        OrcBossController owner = Owner;
        OrcPhaseBreakSettings settings = Settings;
        Vector3 chin = PhaseBreakPoints.Chin(owner, settings);
        owner.Player.Sounds?.Play("uppercut_hit", chin);
        owner.Sounds?.Play("damage", chin);
        _recoilPlayed = false;
        _impactSlowStarted = false;
        _knockElapsed = 0.0f;
        SpawnImpactEffects(owner, settings, chin);
        owner.ScreenEffects?.Play(settings.ImpactScreenEffect);
        owner.StartHitStop(settings.HitStopSeconds);
        owner.Player.StartHitStop(settings.HitStopSeconds);
        Context.ShowImpact();
        Context.Uppercut.EndGlowAfterHit();
        owner.ClearEncounterEffects();
        owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, owner.Profile.Timelines.ClashLose));

    }
    /// <summary>
    /// 現在の段階を進め、次へ移れるかを返す。
    /// </summary>
    /// <param name="deltaSeconds">ヒットストップを除いた行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        // 命中後も跳躍と妖精を同じ時計で進める。
        Context.Uppercut.AdvancePlayer(deltaSeconds);
        TickImpactSlow(Owner, Settings, deltaSeconds);
        Context.Uppercut.UpdateGlow(deltaSeconds);
        Context.Uppercut.AdvanceTail();
        if (!_recoilPlayed) {

            bool timelineFinished = Owner.Timeline.Tick(deltaSeconds);
            _recoilPlayed = timelineFinished || (Owner.Player.IsPoseFinished && Context.Uppercut.FlightFinished);
            return false;

        }
        _recoilRemaining -= deltaSeconds;
        return _recoilRemaining <= 0.0f;

    }
    /// <summary>
    /// 命中の瞬間に、あごへ共通のParticleと、Playerの属性色の命中Particleを出す。
    /// 区切りの演出の命中はすべてParticleで出し、Effekseerは使わない。枠と事前読込はEffectSpawnerに従う。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">区切りの演出の設定</param>
    /// <param name="chin">命中するあごの位置</param>
    private static void SpawnImpactEffects(OrcBossController owner, OrcPhaseBreakSettings settings, Vector3 chin) {

        EffectSpawner? spawner = owner.Scene.GetComponents<EffectSpawner>().FirstOrDefault();
        foreach (OrcPhaseBreakEffectSettings effect in settings.ImpactEffects) {

            spawner?.Spawn(effect.Effect, chin, scale: effect.Scale, owner: owner);

        }

        OrcPhaseBreakEffectSettings element = settings.ImpactElementEffectFor(owner.Player.Element);
        spawner?.Spawn(element.Effect, chin, scale: element.Scale, owner: owner);

    }
    /// <summary>
    /// ヒットストップが終わって最初に行動時間が進んだFrameで時間の遅れを始め、その実時間の間だけボスをPlayerから離れる向きへ滑らせる。
    /// 遅れの対象からPlayerは除き、離れる動きは遅れと同じ実時間で進める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">区切りの演出の設定</param>
    /// <param name="deltaSeconds">ヒットストップを除いた行動時間</param>
    private void TickImpactSlow(OrcBossController owner, OrcPhaseBreakSettings settings, float deltaSeconds) {

        if (!_impactSlowStarted) {

            // ヒットストップ中は行動時間が0なので、進み始めたFrameを遅れの開始とする。
            if (deltaSeconds <= 0.0f) {

                return;

            }

            _impactSlowStarted = true;
            owner.World?.Slow(layer: BossTimeLayers.PhaseBreakImpact, scale: settings.ImpactSlowScale,
                holdSeconds: settings.ImpactSlowSeconds, easeSeconds: 0.0f, exemptGroups: settings.ImpactSlowExemptGroups);
            _knockStart = owner.Position;
            _knockDirection = GameMath.FlatDirection(owner.Position - owner.Target.Position, 1.0e-4f, Vector3.UnitZ);

        }

        if (_knockElapsed >= settings.ImpactSlowSeconds) {

            return;

        }

        // 離れる動きは、時間の遅れと同じ実時間で進める。
        _knockElapsed = MathF.Min(_knockElapsed + owner.RealDelta, settings.ImpactSlowSeconds);
        float eased = GameMath.SmoothStep(_knockElapsed / settings.ImpactSlowSeconds);
        Vector3 foot = ClashGeometry.ClampToArena(owner, _knockStart + _knockDirection * settings.KnockbackDistance * eased);
        owner.Motor.Teleport(foot + Vector3.UnitY * owner.FootOffset);

    }

}
