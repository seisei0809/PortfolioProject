using System.Collections.Immutable;
namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// EffectTimelineEventの型付きデータ。
/// </summary>
public class EffectTimelineEvent : TimelineEvent {

    /// <summary>
    /// Effect / Fairy：再生するEffect JSONのPack内Pathを取得する。Fairyでは各妖精の到達位置で再生する。
    /// </summary>
    public string Effect { get; init; } = string.Empty;
    /// <summary>
    /// Effect：再生位置のOffset（右・上・前）を取得する。
    /// </summary>
    public ImmutableList<float> Offset { get; init; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// Effect：被弾したCharacterの位置で再生するかを取得する。HitEventsでだけ使う。
    /// </summary>
    public bool AtTarget { get; init; }
    /// <summary>
    /// Effect / Fairy：再生する粒の向きを攻撃時の水平な向きに合わせるかを取得する。
    /// </summary>
    public bool FaceAttack { get; init; }
    /// <summary>
    /// Effect / Fairy：粒本体とTrailへ掛けるEuler角の補正（X・Y・Z、度）を取得する。
    /// </summary>
    public ImmutableList<float> Rotation { get; init; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// イベントの種類を初期化する。
    /// </summary>
    public EffectTimelineEvent() {

        Type = "effect";

    }

}
