using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンの登場演出の部品。プレイヤーの登場の後に再生する演出（DragonIntroCinematic）が終わるまでボスを待たせ、終わったらボス名とHUDを出して戦闘を始める。
/// 再戦では再生せず、待機から始める。
/// </summary>
[SceneComponent("DragonIntro")]
public sealed class DragonIntro : BossSequence<DragonBossController>, IBossIntroSequence {

    /// <summary>
    /// 登場演出を再生するDragonIntroCinematicのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? cinematic = null;
    /// <summary>
    /// 称号と名前の画像を出す、演出の台本の時刻（咆哮の声）を保持する。
    /// </summary>
    [SerializeField]
    private float nameAt = 0.0f;

    /// <summary>
    /// 演出の終わりを待つ状態を保持する。最初に使う時に演出の部品と結び付けて作る。
    /// </summary>
    private DragonIntroState? _state;

    /// <summary>
    /// 最初の開始で登場演出を待つ。
    /// </summary>
    bool IBossIntroSequence.PlaysOnStart => true;
    /// <summary>
    /// 再戦では登場演出を再生しない。
    /// </summary>
    bool IBossIntroSequence.PlaysOnRestart => false;
    /// <summary>
    /// 共通のStateMachineへ渡す、演出の終わりを待つ状態を取得する。
    /// </summary>
    internal override IBossState State => _state ??= new DragonIntroState(cinematic.RequireComponent<DragonIntroCinematic>(
        "DragonIntro.cinematicにはDragonIntroCinematicが必要です。"), nameAt);

    /// <summary>
    /// 設定値を検証する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Require(cinematic is not null, "DragonIntro.cinematic", "登場演出のGameObjectを指定してください。");
        SettingsValidation.Number(nameAt, "DragonIntro.nameAt", 0.0f);

    }

}
