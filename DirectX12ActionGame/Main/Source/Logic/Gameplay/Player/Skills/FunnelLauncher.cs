using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキルから委譲される独立したFunnelLauncherの状態と見た目。
/// </summary>
internal sealed class FunnelLauncher {

    /// <summary>
    /// この部品の型付き設定を保持する。
    /// </summary>
    private readonly RideSkillSettings _settings;
    /// <summary>
    /// スキルを使うPlayerを保持する。
    /// </summary>
    private readonly PlayerSkillContext _owner;
    /// <summary>
    /// 閃光で撃ち出す妖精の見た目を保持する。
    /// </summary>
    private readonly IReadOnlyList<SkillVisual> _funnelVisuals;
    /// <summary>
    /// 撃ち出した妖精の飛行状態を、見た目と同じ順で保持する。
    /// </summary>
    private readonly FunnelShot[] _funnels;
    /// <summary>
    /// 各見た目に対応する再利用可能な飛行部品を保持する。
    /// </summary>
    private readonly BezierFlight[] _flights;
    /// <summary>
    /// これまでに撃ち出した妖精の数を保持する。撃ち出す位置の角度と、曲線を振る左右に使う。
    /// </summary>
    private int _launchCount;

    /// <summary>
    /// 所有者・設定・解決済みの見た目へ接続する。
    /// </summary>
    /// <param name = "owner">スキルが使う実行文脈</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    /// <param name = "visuals">配置または解除するVisualの一覧</param>
    internal FunnelLauncher(PlayerSkillContext owner, RideSkillSettings settings, IReadOnlyList<SkillVisual> visuals) {

        _owner = owner;
        _settings = settings;
        _funnelVisuals = visuals;
        _funnels = new FunnelShot[visuals.Count];
        _flights = Enumerable.Range(0, visuals.Count).Select(_ => new BezierFlight()).ToArray();

    }
    /// <summary>
    /// 新しい妖精を1体撃ち出す。Playerのまわりの、撃つたびに角度を変えた位置から、相手の方向に対して左右交互へ大きく振れる曲線で相手へ飛び、届いたら消える。 空いている見た目がなければ撃たない。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <param name = "fixedPoint">飛行開始時に固定した命中位置</param>
    internal void LaunchFunnel(Character? target, Vector3 fixedPoint) {

        int index = Array.FindIndex(_funnels, funnel => !funnel.Active);
        if (index < 0) {

            return;

        }

        // 黄金角ずつ回して、撃ち出す位置がPlayerのまわりに散らばるようにする。高さは sin の -1〜1 を 0〜1 へ直す 0.5 + 0.5 sin の波で上下させる。
        RideSkillSettings ride = _settings;
        _launchCount++;
        float angle = _launchCount * ride.FunnelLaunchAngleStep;
        Vector3 around = new(MathF.Cos(angle), 0.0f, MathF.Sin(angle));
        float height = ride.FunnelStartHeight + ride.FunnelStartHeightRange * (0.5f + 0.5f * MathF.Sin(angle * ride.FunnelHeightWaveFrequency));
        Vector3 start = _owner.Motion.Position + around * ride.FunnelStartRadius + Vector3.UnitY * height;
        // 制御点は、相手へ向かう向きに垂直な横へ左右交互に大きく離し、上へも持ち上げる。画面の外まで膨らんでから戻って当たる。
        Vector3 toEnd = GameMath.Flat((target?.AimPoint ?? fixedPoint) - start);
        Vector3 side = toEnd.LengthSquared() > PlayerThresholds.DegenerateDirectionSquared ? Vector3.Normalize(GameMath.RightOf(toEnd)) : GameMath.RightOf(_owner.Motion.Forward);
        float sign = _launchCount % 2 == 0 ? 1.0f : -1.0f;
        Vector3 control = start + side * (sign * ride.FunnelArcSide) + Vector3.UnitY * ride.FunnelArcUp;
        BeginShot(index, new FunnelShot {

            Target = target,
            FixedPoint = fixedPoint,
            From = start,
            Control = control,
            DamageKey = RideDamageKeys.Shot,
            ArrivalEffect = ride.ShotEffect

        }, ride.ShotSeconds);

    }
    /// <summary>
    /// 後方の同一点から後ろ斜め上へ膨らみ、前方へ連続した弧で反撃させる。
    /// </summary>
    /// <param name="attacker">回避した攻撃者</param>
    internal void LaunchCounter(Character attacker) {

        Reset();
        FunnelCounterSettings counter = _settings.JustDodgeCounter;
        if (_funnels.Length < counter.Count) {

            throw new InvalidOperationException("反撃用の表示数がjustDodgeCounter.countより少なくなっています。");

        }

        // 回避のStateが旋回する前に通知されるため、攻撃者への方向をここで固定する。
        Vector3 direction = GameMath.Flat(attacker.Position - _owner.Motion.Position);
        Vector3 forward = direction.LengthSquared() > float.Epsilon ? Vector3.Normalize(direction) : _owner.Motion.Forward;
        Vector3 side = GameMath.RightOf(forward);
        Character? target = attacker.IsCombatActive && attacker.Team != _owner.Combat.Team && direction.LengthSquared() <= counter.Range * counter.Range ? attacker : null;
        Vector3 end = target?.AimPoint ?? _owner.Motion.AimPoint + forward * _settings.AimFallbackDistance;
        Vector3 gather = _owner.Motion.Position - forward * counter.BackDistance + Vector3.UnitY * counter.StartHeight;
        for (int index = 0; index < counter.Count; ++index) {

            float fan = 2.0f * index / (counter.Count - 1) - 1.0f;
            // 接線を後ろ斜め上へ向け、前方の制御点へつなぐ三次曲線で自然に分離する。
            Vector3 control = gather - forward * counter.RearArcDistance + side * (fan * counter.ArcSide * 0.5f) + Vector3.UnitY * (counter.ArcUp * counter.RearArcHeightRatio);
            Vector3 exitControl = Vector3.Lerp(gather, end,
                counter.ForwardControlRatio) + side * (fan * counter.ArcSide) + Vector3.UnitY * counter.ArcUp;
            BeginShot(index, new FunnelShot {

                Target = target,
                FixedPoint = end,
                From = gather,
                Control = control,
                ExitControl = exitControl,
                DamageKey = RideDamageKeys.Counter,
                ArrivalEffect = index == counter.Count - 1 ? counter.HitEffect : string.Empty

            }, counter.FlightSeconds);

        }

    }
    /// <summary>
    /// 経過時間を部品の状態へ反映する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Tick(float deltaSeconds) {

        UpdateFunnels(deltaSeconds);

    }
    /// <summary>
    /// 状態と見た目を初期化する。
    /// </summary>
    internal void Reset() {

        foreach (SkillVisual visual in _funnelVisuals) {

            visual.Hide();

        }

        Array.Clear(_funnels);
        foreach (BezierFlight flight in _flights) {

            flight.Cancel();

        }

    }

    /// <summary>
    /// 飛行条件とダメージ種別を各弾に固定し、再利用する飛行を開始する。
    /// </summary>
    /// <param name="index">表示プールの番号</param>
    /// <param name="shot">発射位置・制御点・対象・ダメージ種別</param>
    /// <param name="seconds">飛行秒数</param>
    private void BeginShot(int index, FunnelShot shot, float seconds) {

        _owner.Combat.Source.Sounds?.Play("skill_light_shot", shot.From);
        shot.Active = true;
        _funnels[index] = shot;
        _funnelVisuals[index].Show(shot.From);
        _flights[index].Begin(seconds, k => {

            FunnelShot current = _funnels[index];
            return SampleFlight(current, k);

        }, position => CompleteFunnel(index, position));

    }
    /// <summary>
    /// 通常の二次曲線と、反撃の後方へ膨らむ三次曲線の位置を求める。
    /// </summary>
    /// <param name="shot">発射時に固定した飛行条件</param>
    /// <param name="progress">全飛行の進行率</param>
    /// <returns>現在の飛行位置</returns>
    private static Vector3 SampleFlight(FunnelShot shot, float progress) {

        Vector3 end = shot.Target?.AimPoint ?? shot.FixedPoint;
        if (shot.ExitControl is Vector3 exitControl) {

            return ProjectileFlight.Cubic(shot.From, shot.Control, exitControl, end, progress);

        }

        return ProjectileFlight.Quadratic(shot.From, shot.Control, end, progress * progress);

    }
    /// <summary>
    /// 撃ち出した妖精を進め、届いたらDamageとEffectを出して消す。相手を追い続けるので、動いても当たる。相手がいなければ指定位置で消える。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    private void UpdateFunnels(float deltaSeconds) {

        for (int index = 0; index < _funnels.Length; ++index) {

            ref FunnelShot funnel = ref _funnels[index];
            if (!funnel.Active) {

                continue;

            }

            // 相手が倒れたら、その時点の狙い位置で止めずに最後の位置へ向かわせる。
            Character? target = funnel.Target;
            if (target is not null && !target.IsCombatActive) {

                funnel.Target = null;
                target = null;

            }

            Vector3 end = target?.AimPoint ?? funnel.FixedPoint;
            if (target is not null) {

                funnel.FixedPoint = end;

            }

            funnel.Elapsed += deltaSeconds;
            _funnelVisuals[index].MoveTo(_flights[index].Sample(funnel.Elapsed));

        }

    }
    /// <summary>
    /// 到着した妖精を消し、元のDamageとEffectを適用する。
    /// </summary>
    /// <param name = "index">妖精の見た目の番号</param>
    /// <param name = "position">到着位置</param>
    private void CompleteFunnel(int index, Vector3 position) {

        ref FunnelShot funnel = ref _funnels[index];
        Character? target = funnel.Target;
        _funnelVisuals[index].MoveTo(position);
        funnel.Active = false;
        _funnelVisuals[index].Hide();
        if (target is not null && target.CanReceiveDamage) {

            DamageApplicator.Apply(source: _owner.Combat.Source, target: target,
                damage: _settings.DamageFor(funnel.DamageKey), knockback: Vector3.Zero, hitStop: 0.0f);

        }

        if (!string.IsNullOrWhiteSpace(funnel.ArrivalEffect)) {

            _owner.Presentation.SpawnEffect(funnel.ArrivalEffect, position);

        }

    }
    /// <summary>
    /// 撃ち出した妖精1体の飛行状態。
    /// </summary>
    private struct FunnelShot {

        /// <summary>
        /// 飛んでいるかを保持する。
        /// </summary>
        public bool Active;
        /// <summary>
        /// 狙う相手を保持する。
        /// </summary>
        public Character? Target;
        /// <summary>
        /// 相手がいない、または倒れた時に向かう位置を保持する。
        /// </summary>
        public Vector3 FixedPoint;
        /// <summary>
        /// 撃ち出した位置を保持する。
        /// </summary>
        public Vector3 From;
        /// <summary>
        /// 曲線の制御点を保持する。
        /// </summary>
        public Vector3 Control;
        /// <summary>
        /// 三次曲線の前方の制御点を保持する。通常射撃はnull。
        /// </summary>
        public Vector3? ExitControl;
        /// <summary>
        /// 発射時に決まったダメージ種別を保持する。
        /// </summary>
        public string DamageKey;
        /// <summary>
        /// 到着時に再生する演出を保持する。反撃の締め以外は空。
        /// </summary>
        public string ArrivalEffect;
        /// <summary>
        /// 撃ち出してからの秒数を保持する。
        /// </summary>
        public float Elapsed;

    }

}
