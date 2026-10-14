using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の発射と掃引の固定値をまとめた変更不能な値。
/// </summary>
public readonly record struct FairyStrike {

    /// <summary>
    /// 今回の攻撃またはスキルの相手を取得する。
    /// </summary>
    public required Character? Target { get; init; }
    /// <summary>
    /// 飛行開始時に固定した命中位置を取得する。
    /// </summary>
    public required Vector3 FixedPoint { get; init; }
    /// <summary>
    /// 飛行を始めるWorld位置を取得する。
    /// </summary>
    public required Vector3 Launch { get; init; }
    /// <summary>
    /// 妖精の飛行経路の開始設定を取得する。
    /// </summary>
    public required Vector3 Approach { get; init; }
    /// <summary>
    /// 扇状発射で各妖精の水平方向へ加える角度を取得する。
    /// </summary>
    public required float FanDegrees { get; init; }
    /// <summary>
    /// 発生を遅らせる実時間の秒数を取得する。
    /// </summary>
    public required float DelaySeconds { get; init; }
    /// <summary>
    /// 経路の中央通過までの秒数を取得する。
    /// </summary>
    public required float ArriveSeconds { get; init; }
    /// <summary>
    /// 到着時にDamageと演出を受け付ける通知先を取得する。
    /// </summary>
    public required Action<FairyCompanion>? OnArrive { get; init; }
    /// <summary>
    /// 爪の水平払いの形と接触半径を取得する。
    /// </summary>
    public FairySweepSettings? Sweep { get; init; } = null;
    /// <summary>
    /// 6体の妖精が担当する爪の高さIndexを取得する。
    /// </summary>
    public float SweepLane { get; init; } = 0.0f;
    /// <summary>
    /// 前回と今回の爪位置で連続接触を判定する関数を取得する。
    /// </summary>
    public Action<Vector3, Vector3>? OnSweepMove { get; init; } = null;

    /// <summary>
    /// 任意の再生・合成値を従来の既定値で初期化する。
    /// </summary>
    public FairyStrike() {

    }

}

/// <summary>
/// 妖精の到着時に適用する命中情報をまとめた変更不能な値。
/// </summary>
internal readonly record struct FairyHit {

    /// <summary>
    /// 実行する時刻付きイベント定義を取得する。
    /// </summary>
    public required FairyTimelineEvent TimelineEvent { get; init; }
    /// <summary>
    /// 今回の攻撃またはスキルの相手を取得する。
    /// </summary>
    public required Character? Target { get; init; }
    /// <summary>
    /// World空間の発生位置を取得する。
    /// </summary>
    public required Vector3 Position { get; init; }
    /// <summary>
    /// 今回の発射予定の最後の妖精かを取得する。
    /// </summary>
    public required bool IsLast { get; init; }
    /// <summary>
    /// 妖精のDamage受付結果を返す通知先を取得する。
    /// </summary>
    public required Func<Character, Vector3, bool>? OnFairyHit { get; init; }
    /// <summary>
    /// 今回の妖精1体へ配分する基準Damageを取得する。
    /// </summary>
    public required float BaseDamage { get; init; }
    /// <summary>
    /// 今回のParticleの拡大倍率を取得する。
    /// </summary>
    public required float EffectScale { get; init; }
    /// <summary>
    /// Damage・Hit Stop・怯みの倍率を取得する。
    /// </summary>
    public required ImpactScale Impact { get; init; }
    /// <summary>
    /// 発射時に固定したWorld空間の攻撃方向を取得する。
    /// </summary>
    public required Vector3 AttackDirection { get; init; }
    /// <summary>
    /// 発射元の属性とスキルの追加倍率を固定した攻撃情報を取得する。
    /// </summary>
    public AttackSession? Session { get; init; } = null;

    /// <summary>
    /// 命中情報を受け取る前の標的と通知先をnull、数値を0で初期化する。
    /// </summary>
    public FairyHit() {

    }

}

/// <summary>
/// Timelineイベントの実行時情報をまとめた変更不能な値。
/// </summary>
internal readonly record struct TimelineDispatch {

    /// <summary>
    /// 実行する時刻付きイベント定義を取得する。
    /// </summary>
    public required TimelineEvent TimelineEvent { get; init; }
    /// <summary>
    /// 今回の攻撃またはスキルの相手を取得する。
    /// </summary>
    public required Character? Target { get; init; }
    /// <summary>
    /// 妖精のDamage受付結果を返す通知先を取得する。
    /// </summary>
    public Func<Character, Vector3, bool>? OnFairyHit { get; init; } = null;
    /// <summary>
    /// 今回のParticleの拡大倍率を取得する。
    /// </summary>
    public float EffectScale { get; init; } = 1.0f;
    /// <summary>
    /// Damage・Hit Stop・怯みの倍率を取得する。
    /// </summary>
    public ImpactScale? Impact { get; init; } = null;
    /// <summary>
    /// 発射時に固定したWorld空間の攻撃方向を取得する。
    /// </summary>
    public Vector3? AttackDirection { get; init; } = null;
    /// <summary>
    /// 発射時に固定した属性・Damage・溜め条件を取得する。
    /// </summary>
    public AttackSession? Session { get; init; } = null;

    /// <summary>
    /// 任意の再生・合成値を従来の既定値で初期化する。
    /// </summary>
    public TimelineDispatch() {

    }

}


