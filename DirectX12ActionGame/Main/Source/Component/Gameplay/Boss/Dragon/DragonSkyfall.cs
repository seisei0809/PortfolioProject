using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンの1本目のゲージの区切り「天墜」の部品。HPが区切りに達するとQTEなしでシネマティックへ入り、
/// 空高くで溜めて爆発した後、隕石の雨を降らせ、下りてきた時に第2段階を始める（DragonSkyfallState）。
/// </summary>
[SceneComponent("DragonSkyfall")]
public sealed class DragonSkyfall : BossSequence<DragonBossController>, IBossPhaseBreakSequence {

    /// <summary>
    /// 天墜の設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;

    /// <summary>
    /// 区切りの状態を保持する。最初に使う時に設定を読んで作る。
    /// </summary>
    private DragonSkyfallState? _state;

    /// <summary>
    /// 共通のStateMachineへ渡す区切りの状態を取得する。
    /// </summary>
    internal override IBossState State => _state ??= CreateState();
    /// <summary>
    /// 今の区切りの状態を取得する。まだ使っていなければnull。
    /// </summary>
    internal DragonSkyfallState? Current => _state;

    /// <summary>
    /// 設定のPathを検証する。設定はボスが飛び方の設定を読んだ後（最初に区切りへ達した時）に読む。
    /// </summary>
    public override void Start() => SettingsValidation.Text(settings, "DragonSkyfall.settings");

    /// <summary>
    /// 設定を読み、台本と隕石の雨から区切りの状態を作る。
    /// </summary>
    /// <returns>区切りの状態</returns>
    private DragonSkyfallState CreateState() {

        DragonSkyfallSettings loaded = DragonSkyfallSettings.Load(Assets, settings);
        DragonCinematicScript script = DragonCinematicScript.Load(Assets, loaded.Cinematic);
        DragonMeteorShower shower = new(Boss, DragonMeteorSettings.Load(Assets, loaded.Meteors), Boss.Lanes, new Random());
        return new DragonSkyfallState(Boss, loaded, script, shower);

    }

}
