using System.Collections.Immutable;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃・回避・被弾などの1行動を、Animation、時間窓、イベントで記述したJSON Asset。
/// </summary>
public sealed class ActionTimeline {

    /// <summary>
    /// 診断用の行動名を取得する。
    /// </summary>
    public string Name { get; init; } = string.Empty;
    /// <summary>
    /// 再生するAnimationの論理名を取得する。空なら所有者の待機Animationで代用する。
    /// </summary>
    public string Animation { get; init; } = string.Empty;
    /// <summary>
    /// Animationの再生倍率を取得する。
    /// </summary>
    public float AnimationSpeed { get; init; } = 1.0f;
    /// <summary>
    /// Animationを再生し始めるClip内の秒数を取得する。0ならClipの先頭から。既存のClipの後半だけを使う技に使う（ボスのTimelineのみ）。
    /// </summary>
    public float AnimationStart { get; init; }
    /// <summary>
    /// ボスの再生開始時に、画面に見えている向きを基準にして前の旋回を止めるかを取得する。
    /// </summary>
    public bool KeepFacingOnStart { get; init; }
    /// <summary>
    /// 地上で始めた行動の水平移動を崖の手前へ収める余白（m）を取得する。0なら床を制限しない。
    /// </summary>
    public float GroundEdgeMargin { get; init; }
    /// <summary>
    /// Animationを繰り返し再生するかを取得する。1周が短いClipを行動の長さだけ繰り返す時に使う。
    /// </summary>
    public bool AnimationLoop { get; init; }
    /// <summary>
    /// 行動の途中から繰り返し再生するAnimationの論理名を取得する。空なら最初のAnimationのまま続ける。
    /// 最初のAnimationが行動より先に終わる時、最後の姿勢で止めず、待機などのループへつなぐのに使う。
    /// </summary>
    public string ThenAnimation { get; init; } = string.Empty;
    /// <summary>
    /// ThenAnimationへ切り替える、行動の開始からの秒数を取得する。
    /// </summary>
    public float ThenAnimationTime { get; init; }
    /// <summary>
    /// 行動全体の秒数を取得する。
    /// </summary>
    public float Duration { get; init; }
    /// <summary>
    /// 時間窓の一覧を取得する。
    /// </summary>
    public ImmutableList<TimelineWindow> Windows { get; init; } = [];
    /// <summary>
    /// 指定秒に発火するイベントの一覧を取得する。
    /// </summary>
    public ImmutableList<TimelineEvent> Events { get; init; } = [];
    /// <summary>
    /// 攻撃が命中した瞬間に発火するイベントの一覧を取得する。
    /// </summary>
    public ImmutableList<TimelineEvent> HitEvents { get; init; } = [];
    /// <summary>
    /// Pack内PathのTimelineを読み込み、検証してCacheする。
    /// </summary>
    /// <param name="assets">Pack内のAssetと描画Resourceの取得口</param>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    /// <returns>検証済みのTimeline</returns>
    public static ActionTimeline Load(AssetManager assets, string logicalPath) {

        ArgumentValidation.NotNull(assets);
        if (string.IsNullOrWhiteSpace(logicalPath)) {

            throw new InvalidDataException("タイムラインのパスは空にできません。");

        }

        return assets.GetOrLoadData(logicalPath, path => {

            ActionTimeline timeline = DataSerializer.Load<ActionTimeline>(assets, path);
            timeline.Validate(path);
            return timeline;

        });

    }
    /// <summary>
    /// 指定種類の時間窓のうち、指定秒を含む最初のものを取得する。
    /// </summary>
    /// <param name="type">検索するTimelineウィンドウの種類</param>
    /// <param name="time">イベントが発生するTimeline上の秒数</param>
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
    /// <param name="action">Timelineまたは入力に登録した行動名</param>
    /// <param name="time">イベントが発生するTimeline上の秒数</param>
    /// <returns>許可されている場合はtrue</returns>
    public bool CanCancelInto(string action, float time) {

        foreach (TimelineWindow window in Windows) {

            if (window.Type == TimelineWindowType.Cancel && window.Contains(time) && window.Into.Contains(action,
                StringComparer.OrdinalIgnoreCase)) {

                return true;

            }

        }

        return false;

    }

    /// <summary>
    /// イベント一覧の値を検証する。
    /// </summary>
    /// <param name="events">検証するTimelineイベントの一覧</param>
    /// <param name="duration">行動または演出が継続する秒数</param>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    internal static void ValidateEvents(IReadOnlyList<TimelineEvent> events, float? duration, string logicalPath) {

        foreach (TimelineEvent timelineEvent in events) {

            if (timelineEvent is null) {

                throw new InvalidDataException($"タイムラインのイベントがnullです: {logicalPath}");

            }

            TimelineEventRegistry.Get(timelineEvent.Type).Validate(timelineEvent, duration, logicalPath);
            ValidateEvents(timelineEvent.FinalEvents, null, logicalPath);

        }

    }

    /// <summary>
    /// 秒数、時間窓、イベントの値が範囲内かを検証する。
    /// </summary>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    internal void Validate(string logicalPath) {

        // JSONの書き間違いは実行中の不自然な挙動として現れて気付きにくいため、読み込み時に止める。
        SettingsValidation.NotNull(Animation, $"{logicalPath}.{nameof(Animation)}", "アニメーションを指定してください。");
        SettingsValidation.Number(Duration, $"{logicalPath}.{nameof(Duration)}", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Number(AnimationSpeed, $"{logicalPath}.{nameof(AnimationSpeed)}");
        SettingsValidation.Number(AnimationStart, $"{logicalPath}.{nameof(AnimationStart)}", 0.0f);
        SettingsValidation.NotNull(ThenAnimation, $"{logicalPath}.{nameof(ThenAnimation)}", "続けるアニメーションを指定してください。");
        if (ThenAnimation.Length > 0) {

            SettingsValidation.Number(ThenAnimationTime, $"{logicalPath}.{nameof(ThenAnimationTime)}", 0.0f, Duration, false);

        }

        SettingsValidation.NotNull(Windows, $"{logicalPath}.{nameof(Windows)}", "区間を指定してください。");
        SettingsValidation.NotNull(Events, $"{logicalPath}.{nameof(Events)}", "イベントを指定してください。");
        SettingsValidation.Number(GroundEdgeMargin, logicalPath + ".groundEdgeMargin");
        SettingsValidation.NotNull(HitEvents, $"{logicalPath}.{nameof(HitEvents)}", "命中時のイベントを指定してください。");

        foreach (TimelineWindow window in Windows) {

            string windowPath = $"{logicalPath}.{nameof(Windows)}";
            SettingsValidation.NotNull(window, windowPath, "区間を指定してください。");
            SettingsValidation.Number(window.Start, $"{windowPath}.{nameof(window.Start)}");
            SettingsValidation.Finite(window.End, $"{windowPath}.{nameof(window.End)}");
            SettingsValidation.Require(window.Start < window.End, $"{windowPath}.{nameof(window.End)}", "開始時刻より大きい値を指定してください。");
            SettingsValidation.Require(window.End <= Duration + 0.001f, $"{windowPath}.{nameof(window.End)}", "継続時間以下を指定してください。");
            SettingsValidation.Number(window.Damage, $"{windowPath}.{nameof(window.Damage)}");
            SettingsValidation.NotNull(window.DamageKey, $"{windowPath}.{nameof(window.DamageKey)}", "ダメージキーを指定してください。");
            SettingsValidation.Require(!(window.DamageKey.Length > 0 && (string.IsNullOrWhiteSpace(window.DamageKey) || window.Damage != 0.0f || window.Type != TimelineWindowType.Hit)),
                $"{windowPath}.{nameof(window.DamageKey)}", "ダメージキーを使う場合、攻撃区間に直接ダメージを指定しないでください。");
            SettingsValidation.Number(window.Stagger, $"{windowPath}.{nameof(window.Stagger)}");
            SettingsValidation.Finite(window.Knockback, $"{windowPath}.{nameof(window.Knockback)}");
            SettingsValidation.Number(window.HitStop, $"{windowPath}.{nameof(window.HitStop)}");
            SettingsValidation.Finite(window.Distance, $"{windowPath}.{nameof(window.Distance)}");
            SettingsValidation.Number(window.StopDistance, $"{windowPath}.{nameof(window.StopDistance)}");
            SettingsValidation.Number(window.TurnSpeed, $"{windowPath}.{nameof(window.TurnSpeed)}", 0.0f, float.PositiveInfinity, false);
            SettingsValidation.NotNull(window.Into, $"{windowPath}.{nameof(window.Into)}", "intoの一覧を指定してください。");

            if (window.Type == TimelineWindowType.Cancel && window.Into.Count == 0) {

                throw new InvalidDataException($"キャンセル区間のintoには少なくとも一つのアクションが必要です: {logicalPath}");

            }

        }

        ValidateEvents(Events, Duration, logicalPath);
        ValidateEvents(HitEvents, null, logicalPath);

    }

}
