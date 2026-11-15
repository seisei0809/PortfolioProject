using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンの最後のQTE「炎と光のせめぎあい」の部品。最後のゲージを削り切った時に、火の息と妖精の光線の押し合い（DragonBeamClashState）へ進める。
/// 設定は、ボスが開始時に最後の区切りのHPを読む時（この部品のStartより前）に、ボスのAssetの取得口から読む。
/// </summary>
[SceneComponent("DragonBeamClash")]
public sealed class DragonBeamClash : BossSequence<DragonBossController>, IBossQteSequence {

    /// <summary>
    /// せめぎあいの設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;

    /// <summary>
    /// 読み込んだ設定を保持する。
    /// </summary>
    private DragonClashSettings? _settings;
    /// <summary>
    /// QTEの状態を保持する。
    /// </summary>
    private DragonBeamClashState? _state;

    /// <summary>
    /// 最後の区切りで残すHPを取得する。
    /// </summary>
    float IBossQteSequence.FinalHealth => Settings.FinalHealth;
    /// <summary>
    /// 共通のStateMachineへ渡すQTEの状態を取得する。
    /// </summary>
    internal override IBossState State => _state ??= new DragonBeamClashState(Boss, Settings, DragonCinematicScript.Load(Boss.AssetManager, Settings.Intro),
        DragonCinematicScript.Load(Boss.AssetManager, Settings.Loop));
    /// <summary>
    /// 今のQTEの状態を取得する。まだ使っていなければnull。
    /// </summary>
    internal DragonBeamClashState? Current => _state;

    /// <summary>
    /// 読み込んだ設定を取得する。最初に使う時に読む。
    /// </summary>
    private DragonClashSettings Settings => _settings ??= DragonClashSettings.Load(Boss.AssetManager, settings);

}
