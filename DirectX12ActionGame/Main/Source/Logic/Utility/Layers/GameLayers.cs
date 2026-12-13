namespace Seisei3DActionGame.Framework;

/// <summary>
/// ゲームのレイヤーの表。物理の当たり判定（Collision Layer / Mask）と描画（Modelの属するレイヤー）で同じビットを使う。
/// 設定では名前で書ける（LayerMask）。新しいレイヤーは、この表へ定数と名前を1行ずつ足すだけで両方から使える。
/// </summary>
public static class GameLayers {

    /// <summary>
    /// 床・壁・階段・足場。地形の当たり判定とデカールを受ける面。
    /// </summary>
    public const uint Environment = 1u << 0;
    /// <summary>
    /// プレイヤーの被弾判定。
    /// </summary>
    public const uint PlayerHurtbox = 1u << 1;
    /// <summary>
    /// プレイヤーの攻撃判定。
    /// </summary>
    public const uint PlayerAttack = 1u << 2;
    /// <summary>
    /// 敵の攻撃判定。
    /// </summary>
    public const uint EnemyAttack = 1u << 3;
    /// <summary>
    /// 敵の被弾判定。
    /// </summary>
    public const uint EnemyHurtbox = 1u << 4;
    /// <summary>
    /// 柱・手すり・玉座・木など視界を遮る小物。カメラの壁よけの対象外で、遮られた人物のシルエットの基準になる。
    /// </summary>
    public const uint Prop = 1u << 5;
    /// <summary>
    /// 人物（プレイヤー・ボス・練習相手など）の見た目。
    /// </summary>
    public const uint Character = 1u << 6;
    /// <summary>
    /// 空と雲。
    /// </summary>
    public const uint Sky = 1u << 7;
    /// <summary>
    /// 演出の物（飛んだ剣など、背景に含めない物）。
    /// </summary>
    public const uint Effect = 1u << 8;
    /// <summary>
    /// 画面全体の効果の後に重ねて描く物（ジャスト回避の残像・時間停止中の人物・遮られた人物のシルエットなど）。描画だけで使う。
    /// </summary>
    public const uint Overlay = 1u << 9;
    /// <summary>
    /// 物理で使える全てのビット。
    /// </summary>
    public const uint PhysicsAll = Physics.PhysicsCollisionLayers.All;

    /// <summary>
    /// レイヤーの名前とビットの対応を保持する。
    /// </summary>
    private static readonly Dictionary<string, uint> Names = new(StringComparer.Ordinal) {
        ["Environment"] = Environment,
        ["PlayerHurtbox"] = PlayerHurtbox,
        ["PlayerAttack"] = PlayerAttack,
        ["EnemyAttack"] = EnemyAttack,
        ["EnemyHurtbox"] = EnemyHurtbox,
        ["Prop"] = Prop,
        ["Character"] = Character,
        ["Sky"] = Sky,
        ["Effect"] = Effect,
        ["Overlay"] = Overlay
    };

    /// <summary>
    /// 名前からビットを返す。知らない名前は誤りにする。
    /// </summary>
    /// <param name="name">レイヤーの名前</param>
    /// <returns>ビット</returns>
    public static uint FromName(string name) => Names.TryGetValue(name, out uint bit) ? bit
        : throw new InvalidDataException($"レイヤー「{name}」はありません（{string.Join("、", Names.Keys)}）。");

}
