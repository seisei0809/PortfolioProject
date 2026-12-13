using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 調整ワールドの一体を使い、攻撃タイムラインの任意の時刻へ移動して実際のキーを試す。
/// </summary>
internal sealed class EditorAttackTimelinePreview : IDisposable {

    /// <summary>
    /// 攻撃を試すボスを保持する。
    /// </summary>
    private readonly BossController boss;
    /// <summary>
    /// 指定時刻の骨の姿勢を確定するモデルを保持する。
    /// </summary>
    private readonly RiggedModelRenderer renderer;
    /// <summary>
    /// 巻き戻した時に戻す、攻撃開始前の足元と向きを保持する。
    /// </summary>
    private readonly (Vector3 Feet, Vector3 Forward) start;
    /// <summary>
    /// 判定の発生時に確定した範囲と、現在画面に出している表示を保持する。
    /// </summary>
    private readonly Dictionary<StrikeTimelineEvent, (StrikeVolume Volume, HitShape Shape)> strikes = [];
    /// <summary>
    /// 現在の再生位置で表示中の範囲を保持する。
    /// </summary>
    private readonly Dictionary<StrikeTimelineEvent, BossAreaVisual> visuals = [];
    /// <summary>
    /// このプレビューで開始した画面効果を保持する。
    /// </summary>
    private readonly HashSet<string> screenEffects = [];
    /// <summary>
    /// 編集中のタイムラインを保持する。
    /// </summary>
    private ActionTimeline timeline;
    /// <summary>
    /// 前後に移動する際、キーの位置で刻みを分けるための時刻を保持する。
    /// </summary>
    private float[] eventTimes;
    /// <summary>
    /// ボスが構えを保持してClipを進めない区間を、開始時刻順に保持する。
    /// </summary>
    private TimelineWindow[] holds;
    /// <summary>
    /// まだ発火していない次の時刻の位置を保持する。
    /// </summary>
    private int eventTimeIndex;
    /// <summary>
    /// 巻き戻しで姿勢を組み直す間は、一時的にキーの実行を止める。
    /// </summary>
    private bool dispatchEvents;
    /// <summary>
    /// モデルに最後に反映したタイムライン上の時刻を保持する。
    /// </summary>
    private float sampledTime = -1.0f;
    /// <summary>
    /// 数値を連続変更している間は待ち、最後に確認する演出を一度だけ実行する。
    /// </summary>
    private (TimelineEvent Event, float Remaining)? audition;

    /// <summary>
    /// 開いているJSONのパスを取得する。
    /// </summary>
    internal string Path { get; }
    /// <summary>
    /// タイムライン上の現在時刻を取得する。
    /// </summary>
    internal float Time => boss.Timeline.Time;
    /// <summary>
    /// 自動で再生位置を進めているかを取得する。
    /// </summary>
    internal bool IsPlaying { get; private set; }

    /// <summary>
    /// 待機状態で準備したボスをタイムラインへ接続する。
    /// </summary>
    /// <param name="path">開いたJSONのパス</param>
    /// <param name="boss">調整対象のボス</param>
    /// <param name="renderer">ボスのアニメーションを表示するモデル</param>
    /// <param name="timeline">プレビューする行動タイムライン</param>
    internal EditorAttackTimelinePreview(string path, BossController boss, RiggedModelRenderer renderer, ActionTimeline timeline) {

        Path = path;
        this.boss = boss;
        this.renderer = renderer;
        this.timeline = timeline;
        start = (boss.Motor.Position, boss.Forward);
        eventTimes = ReadEventTimes(timeline);
        holds = ReadHolds(timeline);

    }
    /// <summary>
    /// バーを止め、前へ横切ったキーを発火しながら指定時刻に合わせる。
    /// </summary>
    /// <param name="time">バーが指す時刻</param>
    internal void Seek(float time) {

        IsPlaying = false;
        audition = null;
        Advance(time, fire: time >= Time);

    }
    /// <summary>
    /// キーの姿勢へ移動し、そのキーのイベントだけを発火させる。
    /// </summary>
    /// <param name="time">選んだキーの時刻</param>
    /// <param name="eventIndex">イベント配列の番号。区間を選んだ時はnull</param>
    internal void Select(float time, int? eventIndex) {

        IsPlaying = false;
        audition = null;
        Restart(fire: false);
        Advance(time, fire: false);
        if (FindEvent(eventIndex) is { } selected) {

            Dispatch(selected);

        }

    }
    /// <summary>
    /// 未保存のタイムラインで現在時刻の姿勢と判定を更新する。
    /// </summary>
    /// <param name="updated">検証済みの新しい設定</param>
    /// <param name="time">変更後に表示する時刻</param>
    /// <param name="eventIndex">調整しているイベントの番号。未選択ならnull</param>
    /// <param name="movedKey">時間軸でイベント時刻を編集したか</param>
    internal void Refresh(ActionTimeline updated, float time, int? eventIndex, bool movedKey) {

        timeline = updated;
        eventTimes = ReadEventTimes(updated);
        holds = ReadHolds(updated);
        IsPlaying = false;
        Restart(fire: false);
        Advance(time, fire: false);
        TimelineEvent? selected = FindEvent(eventIndex);
        if (selected is not null && (movedKey || selected is EffectTimelineEvent or ProjectileTimelineEvent or StrikeTimelineEvent { StartEffect.Length: > 0 }) &&
            MathF.Abs(Time - selected.Time) < 0.001f) {

            audition = (selected, 0.15f);

        }

    }
    /// <summary>
    /// 現在位置から再生するか、今の姿勢で一時停止する。
    /// </summary>
    internal void TogglePlayback() {

        IsPlaying = !IsPlaying;
        audition = null;
        if (IsPlaying && (boss.Timeline.Current != timeline || Time >= timeline.Duration)) {

            Restart(fire: true);

        }

    }
    /// <summary>
    /// 通常再生と、数値変更後のエフェクトの試写を進める。
    /// </summary>
    /// <param name="deltaSeconds">このフレームの実時間</param>
    internal void Update(float deltaSeconds) {

        if (IsPlaying) {

            Advance(Time + deltaSeconds, fire: true);
            IsPlaying = Time < timeline.Duration;

        }
        else if (audition is { } next) {

            if (next.Remaining <= deltaSeconds) {

                audition = null;
                Dispatch(next.Event);

            }
            else {

                audition = (next.Event, next.Remaining - deltaSeconds);

            }

        }

    }
    /// <summary>
    /// 一時的な攻撃を解放し、ボスをプレビュー前の位置へ戻す。
    /// </summary>
    public void Dispose() {

        ClearPlayback();
        if (boss.IsRuntimeReady) {

            ResetPosition();

        }

    }

    /// <summary>
    /// 前回の再生を片付けて、先頭から同じ攻撃を開き直す。
    /// </summary>
    /// <param name="fire">0秒のキーも実行するか</param>
    private void Restart(bool fire) {

        ClearPlayback();
        ResetPosition();
        eventTimeIndex = 0;
        sampledTime = -1.0f;
        dispatchEvents = fire;
        boss.Timeline.Start(timeline, onEvent: RecordEvent, drawTelegraphs: false);

    }
    /// <summary>
    /// 移動と旋回を刻み、キーの時刻でアニメーションを合わせてからイベントを実行する。
    /// </summary>
    /// <param name="time">到達するタイムライン上の秒数</param>
    /// <param name="fire">通過したイベントを実行するか</param>
    private void Advance(float time, bool fire) {

        time = Math.Clamp(time, 0.0f, timeline.Duration);
        if (boss.Timeline.Current != timeline || time < Time) {

            Restart(fire);

        }

        dispatchEvents = fire;
        // 大きく移動しても1フレームで処理する回数を抑え、発生時刻の前後は必ず分ける。
        float step = Math.Max(1.0f / 30.0f, (time - Time) / 240.0f);
        while (Time < time) {

            while (eventTimeIndex < eventTimes.Length && eventTimes[eventTimeIndex] <= Time) {

                eventTimeIndex++;

            }
            float next = Math.Min(time, Time + step);
            if (eventTimeIndex < eventTimes.Length) {

                next = Math.Min(next, eventTimes[eventTimeIndex]);

            }
            float previous = Time;
            boss.Timeline.Tick(next - previous);
            if (Time <= previous) {

                break;

            }

        }

        SamplePose();
        UpdateAreas();

    }
    /// <summary>
    /// 実際の攻撃と同じ位置を記録し、発火する場合は指定時刻の骨から演出を出す。
    /// </summary>
    /// <param name="value">通過したキー</param>
    private void RecordEvent(TimelineEvent value) {

        if (value is StrikeTimelineEvent strike) {

            strikes[strike] = (boss.Areas.Resolve(strike), HitShapeRegistry.Create(strike));

        }
        if (dispatchEvents) {

            SamplePose();
            Dispatch(value);

        }

    }
    /// <summary>
    /// 後で止められるように画面効果を記録し、キーを本編と同じ処理へ渡す。
    /// </summary>
    /// <param name="value">試写するキー</param>
    private void Dispatch(TimelineEvent value) {

        if (value is ScreenEffectTimelineEvent screen) {

            screenEffects.Add(screen.Effect);

        }
        boss.Timeline.Dispatch(value);

    }
    /// <summary>
    /// 現在のClipを指定時刻の姿勢で止め、骨に付くエフェクトの起点も更新する。
    /// </summary>
    private void SamplePose() {

        float time = Time;
        if (sampledTime == time) {

            return;

        }
        bool continued = timeline.ThenAnimation.Length > 0 && time >= timeline.ThenAnimationTime;
        float clipStart = continued ? timeline.ThenAnimationTime : 0.0f;
        float elapsed = AnimationElapsed(clipStart, time) * (continued ? 1.0f : timeline.AnimationSpeed);
        if ((continued || timeline.AnimationLoop) && renderer.GetAnimationClock().DurationSeconds is > 0.0 and var duration) {

            elapsed = (float)(elapsed % duration);

        }
        boss.Animator.SetSpeed(0.0f);
        renderer.SetAnimationTime(elapsed);
        sampledTime = time;

    }
    /// <summary>
    /// 構えを保持する区間を除き、Clipの開始から実際に進む時間を求める。
    /// </summary>
    /// <param name="clipStart">タイムライン上でClipを開始した時刻</param>
    /// <param name="time">現在のタイムライン時刻</param>
    /// <returns>Clipが進んだ秒数</returns>
    private float AnimationElapsed(float clipStart, float time) {

        float elapsed = time - clipStart;
        float coveredUntil = clipStart;
        foreach (TimelineWindow hold in holds) {

            float start = Math.Max(coveredUntil, hold.Start);
            float end = Math.Min(time, hold.End);
            if (start < end) {

                elapsed -= end - start;
                coveredUntil = end;

            }

        }
        return Math.Max(0.0f, elapsed);

    }
    /// <summary>
    /// 予告中と判定が出ている間だけ、攻撃設定の表示モードに関係なく範囲を描く。
    /// </summary>
    private void UpdateAreas() {

        foreach (StrikeTimelineEvent strike in timeline.Events.OfType<StrikeTimelineEvent>()) {

            float elapsed = Time - strike.Time;
            if (Time < strike.Time - strike.TelegraphSeconds || Time > strike.Time + strike.Duration) {

                if (visuals.Remove(strike, out BossAreaVisual? expired)) {

                    expired.Dispose();

                }
                continue;

            }

            if (!visuals.TryGetValue(strike, out BossAreaVisual? visual)) {

                visual = BossAreaRegistry.Create(boss, strike, boss.Areas.Style(strike));
                visuals.Add(strike, visual);

            }

            if (elapsed < 0.0f || !strikes.TryGetValue(strike, out var active)) {

                float fill = strike.TelegraphSeconds > 0.0f ? Math.Clamp(1.0f + elapsed / strike.TelegraphSeconds, 0.0f, 1.0f) : 1.0f;
                visual.Update(boss.Areas.PredictStrike(strike, Time), fill);
                continue;

            }

            StrikeVolume volume = active.Volume;
            if (strike.Follow) {

                volume = volume with { Origin = boss.Strikes.ResolveOrigin(strike), Forward = boss.Forward };

            }

            float progress = strike.Duration > 0.0f ? Math.Clamp(elapsed / strike.Duration, 0.0f, 1.0f) : 1.0f;
            volume = volume with { Progress = active.Shape.GetProgress(progress, boss.Position - volume.Origin, volume.Forward) };
            if (active.Shape is WaveHitShape && visual is LineAreaVisual line) {

                ColliderPose pose = active.Shape.GetCollider(volume, 0.0f);
                line.UpdateRectangle(pose.Center, volume.Forward, pose.Size.X, pose.Size.Z, 1.0f);

            }
            else {

                visual.Update(volume, 1.0f);

            }

        }

    }
    /// <summary>
    /// プレビューの発射物・範囲・効果を持ち越さないよう、調整ワールドの再生を止める。
    /// </summary>
    private void ClearPlayback() {

        foreach (BossAreaVisual visual in visuals.Values) {

            visual.Dispose();

        }
        visuals.Clear();
        strikes.Clear();
        if (!boss.IsRuntimeReady || boss.Timeline.Current is null) {

            return;

        }
        boss.Timeline.Stop();
        boss.Strikes.Clear();
        boss.Projectiles.Clear();
        boss.Effects.StopAll();
        boss.GameObject.GetComponent<CharacterAudio>()?.Clear();
        foreach (string path in screenEffects) {

            boss.ScreenEffects?.Stop(path);

        }
        screenEffects.Clear();

    }
    /// <summary>
    /// 接地の高さと方向を攻撃開始時へ戻す。
    /// </summary>
    private void ResetPosition() {

        boss.Motor.Teleport(start.Feet);
        boss.Motor.FaceImmediately(start.Forward);

    }
    /// <summary>
    /// JSON配列内の番号で編集対象のイベントを取得する。
    /// </summary>
    /// <param name="index">イベントの番号。未選択ならnull</param>
    /// <returns>イベント。番号が無い場合はnull</returns>
    private TimelineEvent? FindEvent(int? index) => index is int value && value >= 0 && value < timeline.Events.Count
        ? timeline.Events[value] : null;
    /// <summary>
    /// 各プレビューの移動を区切るイベント時刻を、昇順で取り出す。
    /// </summary>
    /// <param name="source">対象のタイムライン</param>
    /// <returns>重複のないイベント時刻</returns>
    private static float[] ReadEventTimes(ActionTimeline source) => source.Events.Select(value => value.Time).Distinct().Order().ToArray();
    /// <summary>
    /// 重なった保持区間も一度だけ数えられるよう開始時刻順に取り出す。
    /// </summary>
    /// <param name="source">対象のタイムライン</param>
    /// <returns>開始時刻順の保持区間</returns>
    private static TimelineWindow[] ReadHolds(ActionTimeline source) => source.Windows
        .Where(window => window.Type == TimelineWindowType.Hold).OrderBy(window => window.Start).ToArray();

}
