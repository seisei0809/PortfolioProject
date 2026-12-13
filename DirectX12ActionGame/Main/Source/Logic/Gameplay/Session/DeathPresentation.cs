namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// プレイヤーが倒れてからDiedの結果へ進むまでの画面の移り変わり。画面効果の前半（0〜0.5の進捗）・保持・後半（0.5〜1）の秒数と、
/// その間に戦闘を動かし続けるか止めるかを持つ。既定はモノクロ化→暗転で戦闘を動かしたまま。倒し方ごとに別の移り変わりを渡せる。
/// </summary>
public sealed class DeathPresentation {

    /// <summary>
    /// 進捗で再生する画面効果のPack内Pathを取得または設定する。前半と後半の2段の変化を持つ画面効果を使う。
    /// </summary>
    public string ScreenEffect { get; set; } = "ScreenEffects/Death.screen.json";
    /// <summary>
    /// 前半（モノクロ化・白くなるなど）の実時間の秒数を取得または設定する。
    /// </summary>
    public float FirstSeconds { get; set; } = 1.5f;
    /// <summary>
    /// 前半の終わりの画面を保持する実時間の秒数を取得または設定する。
    /// </summary>
    public float HoldSeconds { get; set; } = 1.0f;
    /// <summary>
    /// 後半（暗転）の実時間の秒数を取得または設定する。
    /// </summary>
    public float SecondSeconds { get; set; } = 1.5f;
    /// <summary>
    /// 画面が移り変わる間、戦闘を止めるかを取得または設定する。falseなら倒れた後も戦闘は動き続ける。
    /// </summary>
    public bool FreezeBattle { get; set; }
    /// <summary>
    /// 既定の移り変わり（モノクロ化→暗転、戦闘は動かしたまま）を取得する。
    /// </summary>
    public static DeathPresentation Default { get; } = new();
    /// <summary>
    /// 前半・保持・後半を合わせた秒数を取得する。
    /// </summary>
    public float TotalSeconds => FirstSeconds + HoldSeconds + SecondSeconds;

    /// <summary>
    /// 倒れてからの実時間を、画面効果の進捗（前半0〜0.5、保持の間0.5、後半0.5〜1）へ変える。
    /// </summary>
    /// <param name="elapsed">倒れてからの実時間の秒数</param>
    /// <returns>画面効果の進捗</returns>
    public float Progress(float elapsed) => elapsed < FirstSeconds
        ? 0.5f * elapsed / FirstSeconds
        : 0.5f + 0.5f * Math.Clamp((elapsed - FirstSeconds - HoldSeconds) / SecondSeconds, 0.0f, 1.0f);
    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">エラーに出す設定の場所</param>
    public void Validate(string path) {

        SettingsValidation.Text(ScreenEffect, path + ".screenEffect");
        SettingsValidation.Number(FirstSeconds, path + ".firstSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(HoldSeconds, path + ".holdSeconds", 0.0f);
        SettingsValidation.Number(SecondSeconds, path + ".secondSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);

    }

}
