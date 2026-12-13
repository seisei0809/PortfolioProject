using System.Collections.Immutable;
namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスの攻撃判定の形・位置・寿命・威力と、命中した相手へ実行するイベントを定義する。
/// </summary>
public sealed class StrikeTimelineEvent : TimelineEvent {

    /// <summary>
    /// 判定範囲の形（circle / fan / line / ring）を取得する。HitShapeRegistryに登録された名前。
    /// </summary>
    public string Shape { get; init; } = string.Empty;
    /// <summary>
    /// 攻撃内で予告・範囲表示を個別に切り替えるIDを取得する。空なら攻撃全体の指定を使う。
    /// </summary>
    public string AreaIndicatorId { get; init; } = string.Empty;
    /// <summary>
    /// 判定の中心のOffset（右・上・前、m）を取得する。ボスの足元と正面が基準。
    /// </summary>
    public ImmutableList<float> Offset { get; init; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// 判定の向きを、ボスの正面から水平に回す角度（度、正で右回り）を取得する。位置のOffsetは回す前の正面で決める。
    /// 格子のように向きの違う線を並べる攻撃で使う。既定は0（ボスの正面）。
    /// </summary>
    public float Yaw { get; init; }
    /// <summary>
    /// circle / fan：半径、ring：広がり切った時の半径（m）を取得する。
    /// </summary>
    public float Radius { get; init; }
    /// <summary>
    /// fan：扇の全体の開き角（度）を取得する。
    /// </summary>
    public float Angle { get; init; }
    /// <summary>
    /// line：正面へ伸びる長さ（m）を取得する。
    /// </summary>
    public float Length { get; init; }
    /// <summary>
    /// line：帯の幅（m）を取得する。
    /// </summary>
    public float Width { get; init; }
    /// <summary>
    /// ring：広がり始めの半径（m）を取得する。
    /// </summary>
    public float StartRadius { get; init; }
    /// <summary>
    /// ring：輪の太さ（m）を取得する。
    /// </summary>
    public float Thickness { get; init; }
    /// <summary>
    /// 判定が有効な秒数を取得する。ringは広がる時間にもなる。
    /// </summary>
    public float Duration { get; init; } = 0.1f;
    /// <summary>
    /// ボスのProfileのDamage表のキーを取得する。
    /// </summary>
    public string DamageKey { get; init; } = string.Empty;
    /// <summary>
    /// 相手を押し出す距離（m）を取得する。
    /// </summary>
    public float Knockback { get; init; }
    /// <summary>
    /// 命中時に相手を止める秒数を取得する。
    /// </summary>
    public float HitStop { get; init; }
    /// <summary>
    /// 命中時に相手を強制的に怯ませる秒数を取得する。
    /// </summary>
    public float Stagger { get; init; }
    /// <summary>
    /// 命中時に通常の被弾モーションへ切り替えるかを取得する。残留する床のDamageなどではfalseにする。
    /// </summary>
    public bool Flinch { get; init; } = true;
    /// <summary>
    /// 相手の足元が判定の中心の高さからこの値を超えて高い時は当たらない（m）。ジャンプで越えられる範囲にする。
    /// </summary>
    public float MaxHeight { get; init; } = 100.0f;
    /// <summary>
    /// 判定を中心の高さからこの値だけ下へ伸ばす（m）。段差の下にいる相手にも当て、予兆も下の段へ映す。
    /// </summary>
    public float DepthBelow { get; init; }
    /// <summary>
    /// 持続中、判定の中心をボスの位置と向きへ追従させるかを取得する。
    /// </summary>
    public bool Follow { get; init; }
    /// <summary>
    /// 予告開始時の相手の足元を地面へ投影して記録し、その場を判定の基準にするかを取得する。
    /// </summary>
    public bool AtTarget { get; init; }
    /// <summary>
    /// atTargetの高さを、相手の足元の地面ではなくボスが戦う床の高さにするかを取得する。相手が浮石の上や空中にいても、XとZだけを使い床に置く。
    /// </summary>
    public bool OnFloor { get; init; }
    /// <summary>
    /// 判定開始時に、予告と同じ位置へ出すEffekseerのPathを取得する。空なら再生しない。
    /// </summary>
    public string StartEffect { get; init; } = string.Empty;
    /// <summary>
    /// 判定開始時のEffekseerの拡大率を取得する。
    /// </summary>
    public float StartEffectScale { get; init; } = 1.0f;
    /// <summary>
    /// 判定開始時に確定した中心で鳴らす音の登録名。空なら鳴らさない。
    /// </summary>
    public string StartSound { get; init; } = string.Empty;
    /// <summary>
    /// 発生時刻から遡って床の予兆を出す秒数を取得する。0では予兆を出さない。
    /// </summary>
    public float TelegraphSeconds { get; init; }
    /// <summary>
    /// 向きを固定するTimeline時刻を取得する。未指定では命中まで追従する。
    /// </summary>
    public float? LockDirectionAt { get; init; }
    /// <summary>
    /// line：判定と表示の長さを、持続の進行度に合わせて0からLengthまで伸ばすかを取得する。突進が通った跡だけを判定する。
    /// </summary>
    public bool Grow { get; init; }
    /// <summary>
    /// 空中でこの範囲の上を越えた相手に、着地した後もこの判定を当てないかを取得する。MaxHeightを超えて跳んでいる相手が対象で、ダメージを避けるだけ（ジャスト回避は成立しない）。
    /// </summary>
    public bool JumpDodge { get; init; }
    /// <summary>
    /// 判定の外へ離れた相手へ、再び入った時に同じ攻撃を当て直すかを取得する。接触中の連続命中はさせない。
    /// </summary>
    public bool RepeatOnReentry { get; init; }
    /// <summary>
    /// 跳躍のように、Timelineの開始前から範囲を先に表示する攻撃が、この判定の範囲を予兆として使うかを取得する。
    /// </summary>
    public bool Preview { get; init; }
    /// <summary>
    /// 既定の表示でも、この判定の予兆を出すかを取得する。攻撃全体を既定表示にしない技の、一部の判定だけを出す時に使う。
    /// </summary>
    public bool ShowAreaByDefault { get; init; }
    /// <summary>
    /// 円の予兆で、内側の塗りを重ねる枚数を取得する。重ねるほど濃く見え、特に危険な範囲を強調する。1が標準。
    /// </summary>
    public int FillLayers { get; init; } = 1;
    /// <summary>
    /// イベントの種類を初期化する。
    /// </summary>
    public StrikeTimelineEvent() {

        Type = "strike";

    }

}
