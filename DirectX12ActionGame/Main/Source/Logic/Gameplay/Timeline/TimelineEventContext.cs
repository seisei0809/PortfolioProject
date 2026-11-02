using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 変更不能な発火情報と、所有者・演出サービスを保持する。
/// </summary>
internal sealed class TimelineEventContext {

    /// <summary>
    /// 呼び出し時に固定された実行情報を保持する。
    /// </summary>
    private readonly TimelineDispatch _request;

    /// <summary>
    /// イベントの所有者を取得する。
    /// </summary>
    internal Character Owner { get; }
    /// <summary>
    /// 発火時に指定された対象を取得する。
    /// </summary>
    internal Character? Target => _request.Target;
    /// <summary>
    /// Handlerが使うサービス取得口を取得する。
    /// </summary>
    internal TimelineEventServices Services { get; }
    /// <summary>
    /// 命中結果の通知先を取得する。
    /// </summary>
    internal Func<Character, Vector3, bool>? OnFairyHit => _request.OnFairyHit;
    /// <summary>
    /// 演出に適用する拡大倍率を取得する。
    /// </summary>
    internal float EffectScale => _request.EffectScale;
    /// <summary>
    /// 発火時に固定された演出中心を取得する。
    /// </summary>
    internal Vector3? EffectOrigin => _request.EffectOrigin;
    /// <summary>
    /// Timelineと演出で共有する再生速度の倍率を取得する。
    /// </summary>
    internal float PlaybackSpeed => _request.PlaybackSpeed;
    /// <summary>
    /// 指定された攻撃補正、または補正なしの倍率を取得する。
    /// </summary>
    internal ImpactScale Impact => _request.Impact ?? new ImpactScale(1.0f, 1.0f, 1.0f);
    /// <summary>
    /// 発射時に固定された攻撃方向を取得する。
    /// </summary>
    internal Vector3? AttackDirection => _request.AttackDirection;
    /// <summary>
    /// 攻撃1回分の固定情報を取得する。
    /// </summary>
    internal AttackSession? Session => _request.Session;
    /// <summary>
    /// 必須の参照を検証し、発火情報を項目ごとに作り直さず保持する。
    /// </summary>
    /// <param name = "owner">イベントの所有者</param>
    /// <param name = "services">登録済み演出サービスの取得口</param>
    /// <param name = "dispatch">呼び出し時に固定した実行情報</param>
    internal TimelineEventContext(Character owner, TimelineEventServices services, TimelineDispatch dispatch) {

        // 所有者とサービスだけを検証し、任意値は既存の実行情報から読む。
        ArgumentValidation.NotNull(owner);
        ArgumentValidation.NotNull(services);
        if (!float.IsFinite(dispatch.PlaybackSpeed) || dispatch.PlaybackSpeed <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(dispatch), "PlaybackSpeedには正の有限値を指定してください。");

        }

        Owner = owner;
        Services = services;
        _request = dispatch;

    }

}
