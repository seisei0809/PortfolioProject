using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃判定から床の範囲表示を作るための、表示だけの共通設定を保持する。
/// </summary>
public sealed class BossAreaSettings : IValidatable {

    /// <summary>
    /// 既定の表示で地面の予兆（円・扇・帯・輪の範囲表示）を出す攻撃のidを取得または設定する。判定には影響しない。空なら既定では何も出さない。
    /// </summary>
    public List<string> DefaultAttacks { get; set; } = [];
    /// <summary>
    /// 立体の波の床Offsetと、床投影の下向き誤差許容量を取得または設定する。
    /// </summary>
    public float FloorOffset { get; set; }
    /// <summary>
    /// 床以外の急な面へ貼らないための法線の内積下限を取得または設定する。
    /// </summary>
    public float NormalThreshold { get; set; } = 0.5f;
    /// <summary>
    /// 溜まり始めの内側の表示倍率を取得または設定する。
    /// </summary>
    public float MinimumFill { get; set; }
    /// <summary>
    /// 移動する輪の周囲を構成する表示片の個数を取得または設定する。
    /// </summary>
    public int RingSegments { get; set; }
    /// <summary>
    /// 判定形のidと表示担当のtypeを対応させる一覧を取得または設定する。
    /// </summary>
    public List<BossAreaStyle> Styles { get; set; } = [];
    /// <summary>
    /// 表示係数・登録の種類・重複idを検証する。
    /// </summary>
    /// <param name="path">設定元の位置</param>
    public void Validate(string path) {

        SettingsValidation.Require(DefaultAttacks is not null && DefaultAttacks.All(id => !string.IsNullOrWhiteSpace(id)) && DefaultAttacks.Distinct().Count() == DefaultAttacks.Count,
            path + ".defaultAttacks", "defaultAttacksの攻撃IDは空にせず、重複させないでください。");
        SettingsValidation.Number(FloorOffset, path + ".floorOffset", 0.0f);
        SettingsValidation.Number(NormalThreshold, path + ".normalThreshold", 0, 1, inclusiveMaximum: false);
        SettingsValidation.Number(MinimumFill, path + ".minimumFill", 0.0f, 1.0f, inclusiveMinimum: false, inclusiveMaximum: false);
        SettingsValidation.Require(RingSegments >= 16 && RingSegments <= 128, path + ".ringSegments",
            "ringSegmentsは16から128の範囲で指定してください。");
        SettingsValidation.Require(Styles is { Count: > 0 } && Styles.All(style => style is not null) && Styles.Select(style => style.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Styles.Count,
            path + ".styles", "stylesのIDを重複させないでください。");
        foreach (BossAreaStyle style in Styles) {

            style.Validate(path + ".styles[" + style.Id + "]");

        }

    }
    /// <summary>
    /// 既定の表示で予兆を出す攻撃idが、攻撃の一覧に存在することを検証する。
    /// </summary>
    /// <param name="path">設定元の位置</param>
    /// <param name="attacks">Profileの攻撃一覧</param>
    public void ValidateDefaultAttacks(string path, IEnumerable<BossAttackSettings> attacks) {

        foreach (string id in DefaultAttacks) {

            SettingsValidation.Require(attacks.Any(attack => attack.Id == id), path + ".defaultAttacks", $"未定義の攻撃idです: {id}");

        }

    }

}
