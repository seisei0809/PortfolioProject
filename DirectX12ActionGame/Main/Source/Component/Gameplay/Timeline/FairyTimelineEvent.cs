namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// FairyTimelineEventの型付きデータ。
/// </summary>
public sealed class FairyTimelineEvent : EffectTimelineEvent, ICameraEventData, IDamageReferencingEvent {

    /// <summary>
    /// Camera：効果を戻すまでの秒数を取得または設定する。
    /// </summary>
    public float Duration { get; set; } = 0.3f;
    /// <summary>
    /// Camera：Cameraの距離へ加える値を取得または設定する。負の値で寄る。
    /// </summary>
    public float Distance { get; set; }
    /// <summary>
    /// Camera：Cameraの高さへ加える値を取得または設定する。
    /// </summary>
    public float Height { get; set; }
    /// <summary>
    /// Camera：Cameraの横位置へ加える値を取得または設定する。
    /// </summary>
    public float Side { get; set; }
    /// <summary>
    /// Camera：縦画角へ加える度数を取得または設定する。
    /// </summary>
    public float Fov { get; set; }
    /// <summary>
    /// Camera / Fairy：揺れの振幅をメートルで取得または設定する。Fairyでは各妖精の到達時に揺らす。
    /// </summary>
    public float Shake { get; set; }
    /// <summary>
    /// Fairy：妖精への指示（strike：突撃、sweep：横薙ぎ）を取得または設定する。
    /// </summary>
    public string Action { get; set; } = string.Empty;
    /// <summary>
    /// Fairy：飛ばす妖精の番号の一覧を取得または設定する。この順に飛び立つ。空ならすべての妖精を番号順に飛ばす。
    /// </summary>
    public int[] Fairies { get; set; } = [];
    /// <summary>
    /// Fairy：飛び始めてから対象へ到達するまでの秒数を取得または設定する。
    /// </summary>
    public float Arrive { get; set; } = 0.25f;
    /// <summary>
    /// Fairy：妖精ごとに飛び立ちを遅らせる秒数を取得または設定する。到達も同じだけずれる。
    /// </summary>
    public float Interval { get; set; }
    /// <summary>
    /// Fairy：飛び出す向き（Playerから見た右・上・前）を取得または設定する。始点側の制御点になる。
    /// </summary>
    public float[] Launch { get; set; } = [0.0f, 1.0f, 0.0f];
    /// <summary>
    /// Fairy：対象へ入ってくる向き（Playerから見た右・上・前）を取得または設定する。終点側の制御点になる。
    /// </summary>
    public float[] Approach { get; set; } = [0.0f, 1.0f, 0.0f];
    /// <summary>
    /// Fairy：隣り合う妖精の曲線を、Playerから対象への軸まわりにずらす角度（度）を取得または設定する。
    /// </summary>
    public float Fan { get; set; }
    /// <summary>
    /// Fairy：Profile参照を使わないCharacterの妖精1体のDamageを取得または設定する。Playerでは使わない。
    /// </summary>
    public float Damage { get; set; }
    /// <summary>
    /// Fairy：所有者のProfileから参照する攻撃Damageの名前を取得または設定する。
    /// </summary>
    public string DamageKey { get; set; } = string.Empty;
    /// <summary>
    /// Fairy：各妖精の命中で相手に与えるHit Stop秒数を取得または設定する。
    /// </summary>
    public float HitStop { get; set; }
    /// <summary>
    /// Fairy：飛ばす妖精の最大数を取得または設定する。0なら候補すべて。
    /// </summary>
    public int Count { get; set; }
    /// <summary>
    /// Fairy：このイベントで妖精が届く水平距離（m）を取得または設定する。0なら、射撃属性は elements.<属性>.aimRange、それ以外は Profile の fairy.reach を使う（優先順位: イベントの reach、属性の aimRange、fairy.reach）。
    /// </summary>
    public float Reach { get; set; }
    /// <summary>
    /// Fairy：Super Armor中でも怯ませる最小秒数を取得または設定する。
    /// </summary>
    public float Stagger { get; set; }
    /// <summary>
    /// Fairy：横薙ぎの半径・角度・爪の間隔を取得または設定する。sweepでのみ使う。
    /// </summary>
    public FairySweepSettings? Sweep { get; set; }

    /// <summary>
    /// イベントの種類を初期化する。
    /// </summary>
    public FairyTimelineEvent() {

        Type = "fairy";

    }

}
