using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 撃破の冒頭で、中央への跳躍・斬撃の溜めと放出・追従に使う時間と距離を保持する。
/// </summary>
public sealed class BossFinishOpeningSettings : IValidatable {

    /// <summary>
    /// 溜めと放出に使う飛ぶ斬撃の攻撃IDを取得または設定する。
    /// </summary>
    public string SlashAttack { get; set; } = string.Empty;
    /// <summary>
    /// ボスが闘技場の中央へ跳ぶ秒数を取得または設定する。
    /// </summary>
    public float LeapSeconds { get; set; }
    /// <summary>
    /// 中央への跳躍の頂点の高さ（m）を取得または設定する。
    /// </summary>
    public float LeapApexHeight { get; set; }
    /// <summary>
    /// 中央からPlayerを瞬間移動させる距離（m）を取得または設定する。
    /// </summary>
    public float SlashDistance { get; set; }
    /// <summary>
    /// 足元と顔がカメラの視野の外だと判定する余白（度）を取得または設定する。
    /// </summary>
    public float HiddenMargin { get; set; }
    /// <summary>
    /// 放出の直後に斬撃の全体を見せてから、斬撃を追うまでの秒数を取得または設定する。
    /// </summary>
    public float ReleaseHoldSeconds { get; set; }
    /// <summary>
    /// 斬撃を追うカメラの注視点を、斬撃の進行方向へ先に置く距離（m）を取得または設定する。
    /// </summary>
    public float FollowLookAhead { get; set; }
    /// <summary>
    /// 斬撃の先端がPlayerへ届く判定を、Playerの手前何m前で行うかを取得または設定する。
    /// </summary>
    public float DodgeLead { get; set; }
    /// <summary>
    /// 最後の演出で斬撃が進む速さの倍率を取得または設定する。1で通常の速さ、1未満で遅くする。通常戦闘の斬撃には掛けない。
    /// </summary>
    public float WaveSpeedScale { get; set; }
    /// <summary>
    /// 値の範囲と斬撃攻撃IDの空でないことを検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(SlashAttack, path + ".slashAttack");
        SettingsValidation.Number(LeapSeconds, path + ".leapSeconds", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(LeapApexHeight, path + ".leapApexHeight", 0);
        SettingsValidation.Number(SlashDistance, path + ".slashDistance", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(HiddenMargin, path + ".hiddenMargin", 0);
        SettingsValidation.Number(ReleaseHoldSeconds, path + ".releaseHoldSeconds", 0);
        SettingsValidation.Number(FollowLookAhead, path + ".followLookAhead", 0);
        SettingsValidation.Number(DodgeLead, path + ".dodgeLead", 0);
        SettingsValidation.Number(WaveSpeedScale, path + ".waveSpeedScale", 0, float.PositiveInfinity, inclusiveMinimum: false);

    }

}
