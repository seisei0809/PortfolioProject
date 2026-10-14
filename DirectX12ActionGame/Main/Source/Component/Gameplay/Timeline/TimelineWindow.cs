namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 開始・終了秒で区切ったTimeline上の時間窓。種類ごとに使う値だけを設定する。
/// </summary>
public sealed class TimelineWindow {

    /// <summary>
    /// 時間窓の種類を取得または設定する。
    /// </summary>
    public TimelineWindowType Type { get; set; }
    /// <summary>
    /// 時間窓の開始秒を取得または設定する。
    /// </summary>
    public float Start { get; set; }
    /// <summary>
    /// 時間窓の終了秒を取得または設定する。
    /// </summary>
    public float End { get; set; }
    /// <summary>
    /// Hit：Profile参照を使わないCharacterの命中Damageを取得または設定する。Playerでは使わない。
    /// </summary>
    public float Damage { get; set; }
    /// <summary>
    /// Hit：所有者のProfileから参照する攻撃Damageの名前を取得または設定する。
    /// </summary>
    public string DamageKey { get; set; } = string.Empty;
    /// <summary>
    /// Hit：被弾側を押し出す距離を取得または設定する。
    /// </summary>
    public float Knockback { get; set; }
    /// <summary>
    /// Hit：Super Armor中でも怯ませる最小秒数を取得または設定する。0なら通常の怯み。
    /// </summary>
    public float Stagger { get; set; }
    /// <summary>
    /// Hit：命中時に攻撃側と被弾側を止める秒数を取得または設定する。
    /// </summary>
    public float HitStop { get; set; }
    /// <summary>
    /// Move：時間窓の間に進む距離を取得または設定する。負の値は後退。
    /// </summary>
    public float Distance { get; set; }
    /// <summary>
    /// Move：Targetがいる場合はTargetへ向けて進み、手前で止まるかを取得または設定する。
    /// </summary>
    public bool TowardTarget { get; set; }
    /// <summary>
    /// Move：Targetへ向けて進む時に残す距離を取得または設定する。
    /// </summary>
    public float StopDistance { get; set; } = 1.0f;
    /// <summary>
    /// FaceTarget：1秒あたりの最大旋回角度を取得または設定する。
    /// </summary>
    public float TurnSpeed { get; set; } = 720.0f;
    /// <summary>
    /// Cancel：割り込みを許可する行動名（attack / dodge / move）を取得または設定する。
    /// </summary>
    public List<string> Into { get; set; } = [];

    /// <summary>
    /// 指定秒がこの時間窓に含まれるかを判定する。
    /// </summary>
    /// <param name = "time">イベントが発生するTimeline上の秒数</param>
    /// <returns>開始以上・終了未満ならtrue</returns>
    public bool Contains(float time) => time >= Start && time < End;

}
