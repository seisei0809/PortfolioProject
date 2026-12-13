using System.Numerics;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 魔王（神）の瞬間移動の設定。移動先は戦闘広場の中央からの水平のずれで並べる。
/// </summary>
internal sealed class DemonGodWarpSettings : IValidatable {

    /// <summary>
    /// 移動先の一覧を取得・設定する。戦闘広場の中央からのWorldの[X, Z]（m）。
    /// </summary>
    public List<float[]> Spots { get; set; } = [];
    /// <summary>
    /// 戦闘中の瞬間移動1回にかける秒数を取得・設定する。消えてから現れ、その場に立つ時間までを含む。偽の位置を挟む時は回数分かかる。
    /// </summary>
    public float Seconds { get; set; } = 1.0f;
    /// <summary>
    /// 演出の前に中央へ戻る時の秒数を取得・設定する。
    /// </summary>
    public float ReturnSeconds { get; set; } = 0.5f;
    /// <summary>
    /// 偽の位置へ2回現れてから目標へ移る割合を取得・設定する。残りは1回で移る。
    /// </summary>
    public float TripleChance { get; set; } = 0.5f;
    /// <summary>
    /// 1回ごとに姿を消す秒数を取得・設定する。
    /// </summary>
    public float HiddenSeconds { get; set; } = 0.1f;
    /// <summary>
    /// 移動先とプレイヤーの水平の距離の下限を取得・設定する。
    /// </summary>
    public float MinimumDistance { get; set; }
    /// <summary>
    /// 移動先とプレイヤーの水平の距離の上限を取得・設定する。
    /// </summary>
    public float MaximumDistance { get; set; }
    /// <summary>
    /// 張り付かれていると見なす距離を取得・設定する。
    /// </summary>
    public float CloseDistance { get; set; }
    /// <summary>
    /// 張り付かれている時に、攻撃の後で瞬間移動する確率を取得・設定する。
    /// </summary>
    public float CloseChance { get; set; }
    /// <summary>
    /// 離れている時に、攻撃の後で瞬間移動する確率を取得・設定する。
    /// </summary>
    public float FarChance { get; set; }
    /// <summary>
    /// 瞬間移動しないまま続ける攻撃の回数の上限を取得・設定する。
    /// </summary>
    public int MaximumAttacks { get; set; }
    /// <summary>
    /// 瞬間移動の抽選へ入るまでに必要な攻撃の回数の範囲[下限, 上限]を取得・設定する。開始時と瞬間移動のたびにこの範囲から引く。
    /// </summary>
    public int[] AttacksBeforeWarp { get; set; } = [1, 1];
    /// <summary>
    /// 消える瞬間に出すエフェクトを取得・設定する。
    /// </summary>
    public string VanishEffect { get; set; } = string.Empty;
    /// <summary>
    /// 現れる瞬間に出すエフェクトを取得・設定する。
    /// </summary>
    public string AppearEffect { get; set; } = string.Empty;
    /// <summary>
    /// エフェクトを出す足元からの高さを取得・設定する。
    /// </summary>
    public float EffectHeight { get; set; }
    /// <summary>
    /// エフェクトの大きさの倍率を取得・設定する。
    /// </summary>
    public float EffectScale { get; set; } = 1.0f;
    /// <summary>
    /// 消えるたびに鳴らす音を取得・設定する。空文字なら鳴らさない。
    /// </summary>
    public string Sound { get; set; } = string.Empty;

    /// <summary>
    /// 設定値を検証する。
    /// </summary>
    /// <param name="path">設定のPath</param>
    public void Validate(string path) {

        SettingsValidation.Require(Spots.Count >= 4 && Spots.All(spot => spot is { Length: 2 } && spot.All(float.IsFinite)),
            path + ".spots", "有限の[X, Z]を4か所以上指定してください。");
        SettingsValidation.Number(Seconds, path + ".seconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(ReturnSeconds, path + ".returnSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(TripleChance, path + ".tripleChance", 0.0f, 1.0f);
        SettingsValidation.Number(HiddenSeconds, path + ".hiddenSeconds", 0.0f, MathF.Min(Seconds, ReturnSeconds));
        SettingsValidation.Number(MinimumDistance, path + ".minimumDistance", 0.0f);
        SettingsValidation.Number(MaximumDistance, path + ".maximumDistance", MinimumDistance);
        SettingsValidation.Number(CloseDistance, path + ".closeDistance", 0.0f);
        SettingsValidation.Number(CloseChance, path + ".closeChance", 0.0f, 1.0f);
        SettingsValidation.Number(FarChance, path + ".farChance", 0.0f, 1.0f);
        SettingsValidation.Require(AttacksBeforeWarp is { Length: 2 } && AttacksBeforeWarp[0] >= 1 && AttacksBeforeWarp[1] >= AttacksBeforeWarp[0],
            path + ".attacksBeforeWarp", "1以上の[下限, 上限]を下限≦上限で指定してください。");
        SettingsValidation.Require(MaximumAttacks >= AttacksBeforeWarp[^1], path + ".maximumAttacks", "attacksBeforeWarpの上限以上を指定してください。");
        SettingsValidation.Text(VanishEffect, path + ".vanishEffect");
        SettingsValidation.Text(AppearEffect, path + ".appearEffect");
        SettingsValidation.Number(EffectScale, path + ".effectScale", 0.0f, inclusiveMinimum: false);

    }
    /// <summary>
    /// 瞬間移動の抽選へ入るまでに必要な攻撃の回数を範囲から引く。
    /// </summary>
    /// <returns>必要な攻撃の回数</returns>
    internal int RollAttacksBeforeWarp() => Random.Shared.Next(AttacksBeforeWarp[0], AttacksBeforeWarp[1] + 1);
    /// <summary>
    /// 移動先の足元のWorld位置を並べる。
    /// </summary>
    /// <param name="center">戦闘広場の中央</param>
    /// <returns>移動先</returns>
    internal IEnumerable<Vector3> Places(Vector3 center) => Spots.Select(spot => center + new Vector3(spot[0], 0.0f, spot[1]));

}
