using Seisei3DActionGame.Data;
using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Timelineの判定を予告し、固定した向きを発生時の判定へ渡す。
/// 予兆の位置は、発生までの踏み込みで動く本体の位置を予測した場所に置く。突進のように大きく動く攻撃でも、終点の円が発生前から正しい場所に出る。
/// </summary>
internal sealed class BossAreaTracker {

    /// <summary>
    /// 判定と表示を所有するボスを保持する。
    /// </summary>
    private readonly BossController _owner;
    /// <summary>
    /// 再生中のTimelineの予兆と固定方向を保持する。
    /// </summary>
    private readonly List<AreaEntry> _entries = [];
    /// <summary>
    /// 再生中のTimelineを保持する。踏み込みの時間窓から本体の位置を予測するために使う。
    /// </summary>
    private ActionTimeline? _timeline;
    /// <summary>
    /// 既定の表示で予兆を出す攻撃のTimelineを保持する。Profileのareas.defaultAttacksで指定した攻撃のTimelineをすべて含む。
    /// </summary>
    private readonly HashSet<ActionTimeline> _defaultTimelines = [];

    /// <summary>
    /// 地面の予兆の表示範囲を取得する。切り替えは次の予兆から反映され、非表示になる予兆はSetModeで消える。
    /// </summary>
    internal BossAreaMode Mode { get; private set; } = BossAreaMode.Default;
    /// <summary>
    /// 所有者を受け取る。
    /// </summary>
    /// <param name="owner">判定と表示の所有者</param>
    internal BossAreaTracker(BossController owner) {

        _owner = owner;
        // 既定の表示で予兆を出す攻撃が読み込むTimelineを、参照で照合できるよう集めておく。
        foreach (BossAttackSettings attack in owner.Profile.Attacks.Where(attack => owner.Profile.Areas.DefaultAttacks.Contains(attack.Id))) {

            foreach (string path in attack.TimelinePaths()) {

                _defaultTimelines.Add(ActionTimeline.Load(owner.AssetManager, path));

            }

        }

    }
    /// <summary>
    /// 予兆の表示範囲を切り替える。非表示になる予兆は、表示中のものをすぐ消す。
    /// </summary>
    /// <param name="mode">新しい表示範囲</param>
    internal void SetMode(BossAreaMode mode) {

        Mode = mode;
        // 新しい表示範囲で見えなくなる判定の予兆だけを消す。
        foreach (AreaEntry entry in _entries) {

            if (!IsVisible(_timeline, entry.Definition)) {

                entry.Visual?.Dispose();
                entry.Visual = null;

            }

        }

    }
    /// <summary>
    /// 現在の表示範囲で、Timelineの予兆を表示するかを返す。
    /// </summary>
    /// <param name="timeline">予兆を持つTimeline。再生中でなければnull</param>
    /// <returns>表示するならtrue</returns>
    internal bool IsVisible(ActionTimeline? timeline) => Mode switch {

        BossAreaMode.All => _owner.AttackState.ShowAreaIndicators != false,
        BossAreaMode.Hidden => false,
        _ => _owner.AttackState.ShowAreaIndicators ?? (timeline is not null && _defaultTimelines.Contains(timeline))

    };
    /// <summary>
    /// 現在の表示範囲で、Timeline内の1つの判定の予兆を表示するかを返す。既定の表示では、攻撃全体が既定の表示対象か、判定自身がShowAreaByDefaultを持つ時に表示する。
    /// </summary>
    /// <param name="timeline">予兆を持つTimeline。再生中でなければnull</param>
    /// <param name="strike">表示を判断する判定</param>
    /// <returns>表示するならtrue</returns>
    internal bool IsVisible(ActionTimeline? timeline, StrikeTimelineEvent strike) => Mode switch {

        BossAreaMode.All => _owner.AttackState.AreaIndicatorsFor(strike) != false,
        BossAreaMode.Hidden => false,
        _ => _owner.AttackState.AreaIndicatorsFor(strike) ?? (strike.ShowAreaByDefault || IsVisible(timeline))

    };
    /// <summary>
    /// 前の表示を解放してTimelineの判定を登録する。
    /// </summary>
    /// <param name="timeline">再生するTimeline</param>
    internal void Begin(ActionTimeline timeline) {

        Clear();
        _timeline = timeline;
        foreach (StrikeTimelineEvent strike in timeline.Events.OfType<StrikeTimelineEvent>()) {

            _entries.Add(new AreaEntry(strike, _owner.Forward, HitShapeRegistry.Create(strike)));

        }

    }
    /// <summary>
    /// ボスの移動と旋回の後に予兆の位置を更新する。
    /// </summary>
    /// <param name="time">Timelineの現在時刻</param>
    /// <param name="drawTelegraphs">位置の確定と一緒に予兆を描画するか</param>
    internal void Tick(float time, bool drawTelegraphs = true) {

        foreach (AreaEntry entry in _entries) {

            StrikeTimelineEvent strike = entry.Definition;
            if (!entry.Locked) {

                entry.Forward = _owner.Forward;
                entry.Locked = time >= (strike.LockDirectionAt ?? strike.Time);

            }

            // 表示モードと無関係に予告開始時の狙いを記録し、発生まで同じ場所を使う。
            if (strike.AtTarget && entry.TargetFoot is null && time >= strike.Time - strike.TelegraphSeconds) {

                Character target = _owner.Target;
                Vector3 foot = target.Position;
                if (strike.OnFloor) {

                    foot.Y = _owner.StrikeFloorHeight
                        ?? throw new InvalidOperationException("onFloorの判定には、ボスが戦う床の高さが必要です。");

                }
                else {

                    float searchDistance = Math.Max(0.0f, foot.Y - _owner.Position.Y) + target.Settings.GroundSnapDistance;
                    foot.Y = target.Motor.ProbeGroundHeight(searchDistance) ?? _owner.Position.Y;

                }

                entry.TargetFoot = foot;

            }

            if (!drawTelegraphs || time >= strike.Time) {

                entry.Visual?.Dispose();
                entry.Visual = null;
                continue;

            }

            float start = strike.Time - strike.TelegraphSeconds;
            if (strike.TelegraphSeconds > 0.0f && time >= start) {

                entry.Visual ??= CreateVisual(strike);
                entry.Visual?.Update(ResolvePredicted(entry, time), Math.Clamp((time - start) / strike.TelegraphSeconds, 0.0f, 1.0f));

            }

        }

    }
    /// <summary>
    /// 固定方向と、記録した相手の足元または現在の本体位置を組み合わせた判定の姿勢を返す。
    /// </summary>
    /// <param name="strike">発生する判定</param>
    /// <returns>予兆と共通の位置と向き</returns>
    internal StrikeVolume Resolve(StrikeTimelineEvent strike) {

        AreaEntry? entry = _entries.FirstOrDefault(entry => ReferenceEquals(entry.Definition, strike));
        return Resolve(strike, entry?.Forward ?? _owner.Forward, entry?.TargetFoot ?? _owner.Position);

    }
    /// <summary>
    /// 判定が出る時刻の予測位置と、移動で広がる場合の最大範囲を返す。
    /// </summary>
    /// <param name="strike">範囲を求める判定</param>
    /// <param name="time">Timelineの現在時刻</param>
    /// <returns>予兆と同じ位置・向き・進行度</returns>
    internal StrikeVolume PredictStrike(StrikeTimelineEvent strike, float time) =>
        ResolvePredicted(_entries.First(entry => ReferenceEquals(entry.Definition, strike)), time);
    /// <summary>
    /// 種類の登録から判定形に対応する表示を生成する。
    /// </summary>
    /// <param name="strike">表示する判定</param>
    /// <param name="source">判定を持つTimeline。予兆の表示可否の判定に使い、省略すると再生中のTimeline</param>
    /// <param name="duringStrike">予兆ではなく判定中の強い表示を使うか</param>
    /// <returns>表示の所有物。予兆の表示が無効な時は、予兆に対してnull</returns>
    internal BossAreaVisual? CreateVisual(StrikeTimelineEvent strike, ActionTimeline? source = null, bool duringStrike = false) {

        BossAreaStyle style = Style(strike);
        if (_owner.AttackState.AreaIndicatorsFor(strike) == false && (!duringStrike || !style.StrikeIsAttackEffect)) {

            return null;

        }
        if (duringStrike) {

            return BossAreaRegistry.Create(_owner, strike, style with { FillMaterial = style.ImpactMaterial });

        }

        // 予兆は設定で消せる。判定そのものの見た目（波の壁など）は攻撃側の表示設定でも消さない。
        if (!IsVisible(source ?? _timeline, strike)) {

            return null;

        }

        // 予兆だけ別の表示にする判定形（広がる輪の最大範囲を薄い円で示すなど）は、予兆用の表示担当とEffectへ差し替える。
        return BossAreaRegistry.Create(_owner, strike,
            style.PreviewType.Length > 0 ? style with { Type = style.PreviewType, OutlineEffect = style.PreviewEffect,
            OutlineMaterial = style.PreviewMaterial } : style);

    }
    /// <summary>
    /// 判定形に対応する表示設定を取得する。
    /// </summary>
    /// <param name="strike">判定の設定</param>
    /// <returns>対応する表示設定</returns>
    internal BossAreaStyle Style(StrikeTimelineEvent strike) => DataValidation.Required(_owner.Profile.Areas.Styles.FirstOrDefault(style => style.Id.Equals(strike.Shape,
        StringComparison.OrdinalIgnoreCase)), $"攻撃形状'{strike.Shape}'の範囲表示がありません。");
    /// <summary>
    /// 状態中断・再戦・破棄時に表示と固定方向を解放する。
    /// </summary>
    internal void Clear() {

        foreach (AreaEntry entry in _entries) {

            entry.Visual?.Dispose();

        }

        _entries.Clear();
        _timeline = null;

    }

    /// <summary>
    /// 判定のOffsetを確定方向でWorld座標へ変換する。
    /// </summary>
    /// <param name="strike">判定の設定</param>
    /// <param name="forward">予兆と共通の方向</param>
    /// <param name="foot">判定の基準にする本体の足元</param>
    /// <returns>判定の位置と向き</returns>
    private static StrikeVolume Resolve(StrikeTimelineEvent strike, Vector3 forward, Vector3 foot) {

        Vector3 right = GameMath.RightOf(forward);
        Vector3 origin = foot + right * strike.Offset[0] + Vector3.UnitY * strike.Offset[1] + forward * strike.Offset[2];
        Vector3 facing = strike.Yaw == 0.0f ? forward
            : Vector3.Normalize(Vector3.Transform(forward, Quaternion.CreateFromAxisAngle(Vector3.UnitY, GameMath.DegreesToRadians(strike.Yaw))));
        return new StrikeVolume(origin, facing, 0.0f);

    }
    /// <summary>
    /// 予兆の姿勢を求める。判定が出る時刻の本体の位置を踏み込みから予測し、判定と同じ基準で位置と、伸びる帯の長さを決める。
    /// </summary>
    /// <param name="entry">予兆を出す判定</param>
    /// <param name="time">Timelineの現在時刻</param>
    /// <returns>予兆に渡す位置・向き・進行度</returns>
    private StrikeVolume ResolvePredicted(AreaEntry entry, float time) {

        StrikeTimelineEvent strike = entry.Definition;
        if (entry.TargetFoot is Vector3 targetFoot) {

            return Resolve(strike, entry.Forward, targetFoot) with { Progress = 1.0f };

        }

        Vector3 atStrike = PredictPosition(entry.Forward, time, strike.Time);
        StrikeVolume volume = Resolve(strike, entry.Forward, atStrike);
        // 実際に進む距離で伸びる形（突進の帯）は、判定の持続の間に進む距離から進行度を求める。
        Vector3 atEnd = PredictPosition(entry.Forward, strike.Time, strike.Time + strike.Duration, atStrike);
        return volume with { Progress = entry.Shape.GetProgress(1.0f, atEnd - atStrike, entry.Forward) };

    }
    /// <summary>
    /// 指定した時間の間にTimelineの踏み込みで進む分を足して、本体の足元を予測する。
    /// 相手へ向かう踏み込みは、実際の移動と同じく相手の手前で止まる。相手の現在位置で計算するため、相手が動けば予測も動く。
    /// </summary>
    /// <param name="heading">踏み込みの向き</param>
    /// <param name="from">予測の開始時刻</param>
    /// <param name="to">予測の終了時刻</param>
    /// <param name="start">開始時刻の足元。省略すると現在の足元</param>
    /// <returns>終了時刻の足元の予測位置</returns>
    private Vector3 PredictPosition(Vector3 heading, float from, float to, Vector3? start = null) {

        Vector3 position = start ?? _owner.Position;
        if (_timeline is null) {

            return position;

        }

        foreach (TimelineWindow window in _timeline.Windows) {

            if (window.Type != TimelineWindowType.Move || window.End <= from || window.Start >= to) {

                continue;

            }

            float distance = window.DistanceBetween(from, to);
            if (window.TowardTarget) {

                Vector3 toTarget = GameMath.Flat(_owner.Target.Position - position);
                distance = MathF.Min(distance, MathF.Max(0.0f, toTarget.Length() - window.StopDistance));

            }

            position += heading * distance;

        }

        return position;

    }
    /// <summary>
    /// 判定1つ分の予兆と方向の固定状態を保持する。
    /// </summary>
    /// <param name="definition">判定の設定</param>
    /// <param name="forward">開始時の方向</param>
    /// <param name="shape">進行度の求め方に使う判定形</param>
    private sealed class AreaEntry(StrikeTimelineEvent definition, Vector3 forward, HitShape shape) {

        /// <summary>
        /// 判定の設定を取得する。
        /// </summary>
        internal StrikeTimelineEvent Definition { get; } = definition;
        /// <summary>
        /// 進行度の求め方に使う判定形を取得する。
        /// </summary>
        internal HitShape Shape { get; } = shape;
        /// <summary>
        /// 追従または固定した方向を取得または設定する。
        /// </summary>
        internal Vector3 Forward { get; set; } = forward;
        /// <summary>
        /// 方向の固定が終わったかを取得または設定する。
        /// </summary>
        internal bool Locked { get; set; }
        /// <summary>
        /// 予告開始時に地面へ投影して固定した、相手の足元を取得または設定する。
        /// </summary>
        internal Vector3? TargetFoot { get; set; }
        /// <summary>
        /// 表示中の予兆を取得または設定する。
        /// </summary>
        internal BossAreaVisual? Visual { get; set; }

    }

}
