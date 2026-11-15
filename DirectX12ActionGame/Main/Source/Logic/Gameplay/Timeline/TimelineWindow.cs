using System.Collections.Immutable;
namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 開始・終了秒で区切ったTimeline上の時間窓。種類ごとに使う値だけを設定する。
/// </summary>
public sealed class TimelineWindow {

    /// <summary>
    /// 時間窓の種類を取得する。
    /// </summary>
    public TimelineWindowType Type { get; init; }
    /// <summary>
    /// 時間窓の開始秒を取得する。
    /// </summary>
    public float Start { get; init; }
    /// <summary>
    /// 時間窓の終了秒を取得する。
    /// </summary>
    public float End { get; init; }
    /// <summary>
    /// Hit：Profile参照を使わないCharacterの命中Damageを取得する。Playerでは使わない。
    /// </summary>
    public float Damage { get; init; }
    /// <summary>
    /// Hit：所有者のProfileから参照する攻撃Damageの名前を取得する。
    /// </summary>
    public string DamageKey { get; init; } = string.Empty;
    /// <summary>
    /// Hit：被弾側を押し出す距離を取得する。
    /// </summary>
    public float Knockback { get; init; }
    /// <summary>
    /// Hit：Super Armor中でも怯ませる最小秒数を取得する。0なら通常の怯み。
    /// </summary>
    public float Stagger { get; init; }
    /// <summary>
    /// Hit：命中時に攻撃側と被弾側を止める秒数を取得する。
    /// </summary>
    public float HitStop { get; init; }
    /// <summary>
    /// Move：時間窓の間に進む距離を取得する。負の値は後退。
    /// </summary>
    public float Distance { get; init; }
    /// <summary>
    /// Move：時間窓の中での速さの変化を取得する。既定は一定の速さ。
    /// </summary>
    public CinematicEase Ease { get; init; } = CinematicEase.Linear;
    /// <summary>
    /// Move：Targetがいる場合はTargetへ向けて進み、手前で止まるかを取得する。
    /// </summary>
    public bool TowardTarget { get; init; }
    /// <summary>
    /// Move：Targetへ向けて進む時に残す距離を取得する。
    /// </summary>
    public float StopDistance { get; init; } = 1.0f;
    /// <summary>
    /// FaceTarget：1秒あたりの最大旋回角度を取得する。
    /// </summary>
    public float TurnSpeed { get; init; } = 720.0f;
    /// <summary>
    /// Cancel：割り込みを許可する行動名（attack / dodge / move）を取得する。
    /// </summary>
    public ImmutableList<string> Into { get; init; } = [];
    /// <summary>
    /// 指定秒がこの時間窓に含まれるかを判定する。
    /// </summary>
    /// <param name = "time">イベントが発生するTimeline上の秒数</param>
    /// <returns>開始以上・終了未満ならtrue</returns>
    public bool Contains(float time) => time >= Start && time < End;
    /// <summary>
    /// Move：指定した2つの時刻の間に進む距離を求める。時間窓の外の時間は進まない。
    /// </summary>
    /// <param name="from">区間の始まりの秒</param>
    /// <param name="to">区間の終わりの秒</param>
    /// <returns>進む距離。負の値は後退</returns>
    public float DistanceBetween(float from, float to) {

        float length = End - Start;
        float begin = Math.Clamp((from - Start) / length, 0.0f, 1.0f);
        float end = Math.Clamp((to - Start) / length, 0.0f, 1.0f);
        return Distance * (CinematicEasing.Apply(Ease, end) - CinematicEasing.Apply(Ease, begin));

    }

}
