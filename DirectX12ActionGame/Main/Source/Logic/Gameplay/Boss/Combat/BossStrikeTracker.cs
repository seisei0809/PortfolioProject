using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 判定の現在範囲を相手へ照合し、重複命中と再進入を管理してダメージまたは回避通知を渡す。
/// </summary>
internal sealed class BossStrikeTracker {

    /// <summary>
    /// 攻撃判定を出すボスを保持する。
    /// </summary>
    private readonly BossController _owner;
    /// <summary>
    /// 有効な攻撃判定を保持する。
    /// </summary>
    private readonly List<ActiveStrike> _active = [];

    /// <summary>
    /// ボスに紐づく攻撃判定の管理を作る。
    /// </summary>
    /// <param name="owner">攻撃判定を出すボス</param>
    internal BossStrikeTracker(BossController owner) {

        _owner = owner;

    }
    /// <summary>
    /// 演出中などにtrueにすると、Timelineのstrikeで新しい判定を開始しない。
    /// </summary>
    internal bool Suppressed { get; set; }
    /// <summary>
    /// strikeイベントの判定を、今のボスの位置と向きを基準に開始する。
    /// </summary>
    /// <param name="value">開始するstrikeイベント</param>
    internal void Begin(StrikeTimelineEvent value) {

        // 演出中は判定を作らず、表示の時刻だけを既存のTimelineに任せる。
        if (Suppressed) {

            return;

        }
        StrikeVolume volume = _owner.Areas.Resolve(value) with { SourceOrigin = ResolveOrigin(value) };
        // 音も予告開始時に固定した地点を使い、移動後の相手やボスの位置へずらさない。
        if (value.StartSound.Length > 0) {

            _owner.Sounds?.Play(value.StartSound, volume.Origin);

        }
        // 判定の確定位置をそのまま使い、予告と炎の位置を別々に計算しない。
        if (value.StartEffect.Length > 0) {

            // 向きのある判定（直線・扇）に合わせ、効果も判定の向きへ回す。
            _owner.Effects.Spawn(value.StartEffect, volume.Origin, new Vector3(0.0f, GameMath.YawDegreesOf(volume.Forward), 0.0f),
                value.StartEffectScale, speed: _owner.Timeline.Speed);

        }

        BossAreaVisual? visual = _owner.Areas.Style(value).ShowDuringStrike ? _owner.Areas.CreateVisual(value, duringStrike: true) : null;
        HitShape shape = HitShapeRegistry.Create(value);
        BossAttackCollider collider = new(_owner.CombatColliders, shape);
        // 最初の移動も掃引できるよう、発火した位置を先に記録する。
        collider.Update(shape, volume, value.MaxHeight, value.DepthBelow);
        _active.Add(new ActiveStrike(value, shape, volume.Origin, volume.Forward, visual, collider));

    }
    /// <summary>
    /// 決めたWorld位置と向きで判定を開始する。飛び道具の爆発のように、ボスの位置と関係なく置く判定に使う。
    /// </summary>
    /// <param name="value">開始するstrikeイベント</param>
    /// <param name="origin">判定の中心の足元のWorld位置</param>
    /// <param name="forward">判定の正面の水平な単位ベクトル</param>
    internal void BeginAt(StrikeTimelineEvent value, Vector3 origin, Vector3 forward) {

        if (Suppressed) {

            return;

        }

        StrikeVolume volume = new(origin, forward, 0.0f, SourceOrigin: origin);
        HitShape shape = HitShapeRegistry.Create(value);
        BossAttackCollider collider = new(_owner.CombatColliders, shape);
        collider.Update(shape, volume, value.MaxHeight, value.DepthBelow);
        ActiveStrike strike = new(value, shape, origin, forward, null, collider) { Fixed = true };
        if (value.Duration == 0.0f) {

            // 瞬間の爆発は現在の重なりだけを調べ、次のFrameへ判定を持ち越さない。
            try {

                Resolve(strike, volume with { Progress = 1.0f });

            }
            finally {

                collider.Dispose();

            }
            return;

        }
        _active.Add(strike);

    }
    /// <summary>
    /// 有効な判定を進め、範囲内の相手へDamageまたは回避の成立を伝える。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    internal void Tick(float deltaSeconds) {

        for (int index = _active.Count - 1; index >= 0; --index) {

            ActiveStrike strike = _active[index];
            if (strike.Event.Follow) {

                strike.Origin = ResolveOrigin(strike.Event);
                strike.Forward = _owner.Forward;

            }

            float previous = Math.Clamp(strike.Elapsed / strike.Event.Duration, 0.0f, 1.0f);
            float progress = strike.Shape.GetProgress(strike.Shape.EndProgress(previous,
                deltaSeconds / strike.Event.Duration), _owner.Position - strike.Origin, strike.Forward);
            StrikeVolume volume = new(strike.Origin, strike.Forward, progress, previous, strike.Fixed ? strike.Origin : ResolveOrigin(strike.Event));
            strike.Visual?.Update(volume, 1.0f);
            strike.Collider.Update(strike.Shape, volume, strike.Event.MaxHeight, strike.Event.DepthBelow);
            Resolve(strike, volume);
            strike.Elapsed += deltaSeconds;
            if (strike.Elapsed > strike.Event.Duration) {

                strike.Visual?.Dispose();
                strike.Collider.Dispose();
                _active.RemoveAt(index);

            }

        }

    }
    /// <summary>
    /// すべての判定を取り消す。状態の切り替えや再戦で使う。
    /// </summary>
    internal void Clear() {

        foreach (ActiveStrike strike in _active) {

            strike.Visual?.Dispose();
            strike.Collider.Dispose();

        }

        _active.Clear();

    }

    /// <summary>
    /// イベントのOffsetをボスの足元と正面を基準にしたWorld位置へ変換する。
    /// </summary>
    /// <param name="value">strikeイベント</param>
    /// <returns>判定の中心の足元のWorld位置</returns>
    internal Vector3 ResolveOrigin(StrikeTimelineEvent value) {

        Vector3 forward = _owner.Forward;
        Vector3 right = GameMath.RightOf(forward);
        return _owner.Position + right * value.Offset[0] + Vector3.UnitY * value.Offset[1] + forward * value.Offset[2];

    }
    /// <summary>
    /// 1つの判定を相手へ照合し、接触中の重複を防ぎながら、設定に応じて離脱後の命中記録を解除する。
    /// </summary>
    /// <param name="strike">判定する攻撃</param>
    /// <param name="volume">表示と共有する現在の判定範囲</param>
    private void Resolve(ActiveStrike strike, in StrikeVolume volume) {

        foreach (Character target in CombatRegistry.For(_owner.Scene).Characters) {

            if (ReferenceEquals(target,
                _owner) || target.Team == _owner.Team || !target.IsCombatActive || (!strike.Event.RepeatOnReentry && strike.Hit.Contains(target))) {

                continue;

            }

            Vector3 feet = target.Position;
            Vector3 offset = feet - strike.Origin;
            bool overhead = offset.Y > strike.Event.MaxHeight;
            offset = GameMath.Flat(offset);
            if (overhead) {

                if (strike.Event.RepeatOnReentry) {

                    strike.Hit.Remove(target);

                }

                // 範囲の真上を跳び越えた相手は、着地した後にも同じ判定に当たらないようにする。ダメージを避けるだけで、ジャスト回避は成立させない。
                if (strike.Event.JumpDodge && strike.Shape.Contains(volume, offset, target.Settings.BodyRadius)) {

                    strike.Hit.Add(target);

                }

                continue;

            }

            // 上下の接触もPhysXの実体で検査し、扇の角度や輪の内側だけを追加で絞る。
            if (!strike.Collider.Touches(target) || !strike.Shape.Accepts(volume, offset, target.Settings.BodyRadius)) {

                // 波などの再接触判定は、帯の内外や上へ抜けた時点で次の接触を受け付ける。
                if (strike.Event.RepeatOnReentry) {

                    strike.Hit.Remove(target);

                }

                continue;

            }

            if (!strike.Hit.Add(target)) {

                continue;

            }
            // 無敵で受けなかった相手には、回避が成立したことだけを伝える。
            if (!target.CanReceiveDamage) {

                target.NotifyAttackEvaded(_owner);
                continue;

            }

            Vector3 away = offset.LengthSquared() > 1.0e-4f ? Vector3.Normalize(offset) : strike.Forward;
            DamageInfo damage = new() {

                Source = _owner,
                Damage = _owner.ResolveStrikeDamage(strike.Event.DamageKey),
                Knockback = away * strike.Event.Knockback,
                HitStop = strike.Event.HitStop,
                Stagger = strike.Event.Stagger,
                Flinch = strike.Event.Flinch

            };
            if (target.ReceiveDamage(damage)) {

                _owner.OnStrikeLanded(target);
                foreach (TimelineEvent hitEvent in strike.Event.FinalEvents) {

                    _owner.Dispatcher.Dispatch(new TimelineDispatch() { TimelineEvent = hitEvent, Target = target,
                        AttackDirection = away });

                }

            }

        }

    }
    /// <summary>
    /// 有効な攻撃判定1つと、すでに判定した相手。
    /// </summary>
    private sealed class ActiveStrike {

        /// <summary>
        /// 判定を定義したイベントを取得する。
        /// </summary>
        internal StrikeTimelineEvent Event { get; }
        /// <summary>
        /// 判定範囲の形を取得する。
        /// </summary>
        internal HitShape Shape { get; }
        /// <summary>
        /// すでに判定を済ませた相手を取得する。
        /// </summary>
        internal HashSet<Character> Hit { get; } = [];
        /// <summary>
        /// 判定の中心の足元のWorld位置を取得または設定する。
        /// </summary>
        internal Vector3 Origin { get; set; }
        /// <summary>
        /// 判定の正面の水平な単位ベクトルを取得または設定する。
        /// </summary>
        internal Vector3 Forward { get; set; }
        /// <summary>
        /// ボスの位置と関係なく決めた位置に置いた判定かを取得または設定する。
        /// </summary>
        internal bool Fixed { get; init; }
        /// <summary>
        /// 開始からの秒数を取得または設定する。
        /// </summary>
        internal float Elapsed { get; set; }
        /// <summary>
        /// 持続判定へ追従させる表示を取得する。
        /// </summary>
        internal BossAreaVisual? Visual { get; }
        /// <summary>
        /// 実際に判定するTriggerを取得する。
        /// </summary>
        internal BossAttackCollider Collider { get; }

        /// <summary>
        /// 判定1つぶんの状態を作る。
        /// </summary>
        /// <param name="value">判定を定義したイベント</param>
        /// <param name="shape">判定範囲の形</param>
        /// <param name="origin">判定の中心の足元のWorld位置</param>
        /// <param name="forward">判定の正面</param>
        /// <param name="visual">判定と同じ位置を表示する部品</param>
        /// <param name="collider">判定用Trigger</param>
        internal ActiveStrike(StrikeTimelineEvent value, HitShape shape, Vector3 origin, Vector3 forward,
            BossAreaVisual? visual, BossAttackCollider collider) {

            Event = value;
            Shape = shape;
            Origin = origin;
            Forward = forward;
            Visual = visual;
            Collider = collider;

        }

    }

}
