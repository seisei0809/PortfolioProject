using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃・回避・被弾などの1行動を、Animation、時間窓、イベントで記述したJSON Asset。
/// </summary>
public sealed class ActionTimeline {

    /// <summary>
    /// 読み込み済みTimelineをPack内Pathごとに保持する。同じPathを何度も解析しない。
    /// </summary>
    private static readonly Dictionary<string, ActionTimeline> s_cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 診断用の行動名を取得または設定する。
    /// </summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>
    /// 再生するAnimationの論理名を取得または設定する。空なら所有者の待機Animationで代用する。
    /// </summary>
    public string Animation { get; set; } = string.Empty;
    /// <summary>
    /// Animationの再生倍率を取得または設定する。
    /// </summary>
    public float AnimationSpeed { get; set; } = 1.0f;
    /// <summary>
    /// 行動全体の秒数を取得または設定する。
    /// </summary>
    public float Duration { get; set; }
    /// <summary>
    /// 時間窓の一覧を取得または設定する。
    /// </summary>
    public List<TimelineWindow> Windows { get; set; } = [];
    /// <summary>
    /// 指定秒に発火するイベントの一覧を取得または設定する。
    /// </summary>
    public List<TimelineEvent> Events { get; set; } = [];
    /// <summary>
    /// 攻撃が命中した瞬間に発火するイベントの一覧を取得または設定する。
    /// </summary>
    public List<TimelineEvent> HitEvents { get; set; } = [];

    /// <summary>
    /// Pack内PathのTimelineを読み込み、検証してCacheする。
    /// </summary>
    /// <param name = "assets">Pack内のAssetと描画Resourceの取得口</param>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    /// <returns>検証済みのTimeline</returns>
    public static ActionTimeline Load(AssetManager assets, string logicalPath) {

        ArgumentNullException.ThrowIfNull(assets);
        if (string.IsNullOrWhiteSpace(logicalPath)) {

            throw new InvalidDataException("Timeline path must not be empty.");

        }

        if (s_cache.TryGetValue(logicalPath, out ActionTimeline? cached)) {

            return cached;

        }

        ActionTimeline timeline = DataSerializer.Load<ActionTimeline>(assets, logicalPath);
        timeline.Validate(logicalPath);
        s_cache.Add(logicalPath, timeline);
        return timeline;

    }
    /// <summary>
    /// 指定種類の時間窓のうち、指定秒を含む最初のものを取得する。
    /// </summary>
    /// <param name = "type">登録表で選択する実装の識別子</param>
    /// <param name = "time">イベントが発生するTimeline上の秒数</param>
    /// <returns>見つかった時間窓。なければnull</returns>
    public TimelineWindow? FindActive(TimelineWindowType type, float time) {

        foreach (TimelineWindow window in Windows) {

            if (window.Type == type && window.Contains(time)) {

                return window;

            }

        }

        return null;

    }
    /// <summary>
    /// 指定秒に指定行動への割り込みが許可されているかを判定する。
    /// </summary>
    /// <param name = "action">Timelineまたは入力に登録した行動名</param>
    /// <param name = "time">イベントが発生するTimeline上の秒数</param>
    /// <returns>許可されている場合はtrue</returns>
    public bool CanCancelInto(string action, float time) {

        foreach (TimelineWindow window in Windows) {

            if (window.Type == TimelineWindowType.Cancel && window.Contains(time) && window.Into.Contains(action, StringComparer.OrdinalIgnoreCase)) {

                return true;

            }

        }

        return false;

    }

    /// <summary>
    /// イベント一覧の値を検証する。
    /// </summary>
    /// <param name = "events">検証するTimelineイベントの一覧</param>
    /// <param name = "duration">行動または演出が継続する秒数</param>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    internal static void ValidateEvents(List<TimelineEvent> events, float? duration, string logicalPath) {

        foreach (TimelineEvent timelineEvent in events) {

            if (timelineEvent is null) {

                throw new InvalidDataException($"Null timeline event: {logicalPath}");

            }

            TimelineEventRegistry.Get(timelineEvent.Type).Validate(timelineEvent, duration, logicalPath);
            ValidateEvents(timelineEvent.FinalEvents, null, logicalPath);

        }

    }

    /// <summary>
    /// 秒数、時間窓、イベントの値が範囲内かを検証する。
    /// </summary>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    private void Validate(string logicalPath) {

        // JSONの書き間違いは実行中の不自然な挙動として現れて気付きにくいため、読み込み時に止める。
        if (Animation is null || !float.IsFinite(Duration) || Duration <= 0.0f || !float.IsFinite(AnimationSpeed) || AnimationSpeed < 0.0f || Windows is null || Events is null || HitEvents is null) {

            throw new InvalidDataException($"Timeline duration, animation speed, or lists are invalid: {logicalPath}");

        }

        foreach (TimelineWindow window in Windows) {

            if (window is null || !float.IsFinite(window.Start) || !float.IsFinite(window.End) || window.Start < 0.0f || window.Start >= window.End || window.End > Duration + 0.001f || !float.IsFinite(window.Damage) || window.Damage < 0.0f || window.DamageKey is null || (window.DamageKey.Length > 0 && (string.IsNullOrWhiteSpace(window.DamageKey) || window.Damage != 0.0f || window.Type != TimelineWindowType.Hit)) || !float.IsFinite(window.Stagger) || window.Stagger < 0.0f || !float.IsFinite(window.Knockback) || !float.IsFinite(window.HitStop) || window.HitStop < 0.0f || !float.IsFinite(window.Distance) || !float.IsFinite(window.StopDistance) || window.StopDistance < 0.0f || !float.IsFinite(window.TurnSpeed) || window.TurnSpeed <= 0.0f || window.Into is null) {

                throw new InvalidDataException($"Timeline window values are invalid: {logicalPath}");

            }

            if (window.Type == TimelineWindowType.Cancel && window.Into.Count == 0) {

                throw new InvalidDataException($"Cancel window needs at least one action in 'into': {logicalPath}");

            }

        }

        ValidateEvents(Events, Duration, logicalPath);
        ValidateEvents(HitEvents, null, logicalPath);

    }

}
