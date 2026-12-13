using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 第2形態の最後のQTEの部品。人差し指に溜めた光を巨大にして突き出す魔王と、妖精の光で押し返すプレイヤーの押し合い（DemonGodClashState）へ進める。
/// 設定の形はドラゴンのせめぎあいと共通（BeamClashSettings）。設定はボスが開始時に最後の区切りのHPを読む時に読む。
/// </summary>
[SceneComponent("DemonGodClash")]
public sealed class DemonGodClash : BossSequence<DemonGodBossController>, IBossQteSequence {

    /// <summary>
    /// 押し合いの設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;

    /// <summary>
    /// 読み込んだ設定を保持する。
    /// </summary>
    private BeamClashSettings? _settings;
    /// <summary>
    /// QTEの状態を保持する。
    /// </summary>
    private DemonGodClashState? _state;

    /// <summary>
    /// 最後の区切りで残すHPを取得する。
    /// </summary>
    float IBossQteSequence.FinalHealth => Settings.FinalHealth;

    /// <summary>
    /// 共通のStateMachineへ渡すQTEの状態を取得する。
    /// </summary>
    internal override IBossState State => _state ??= new DemonGodClashState(Boss, Settings, BossCinematicScript.Load(Boss.AssetManager, Settings.Intro),
        BossCinematicScript.Load(Boss.AssetManager, Settings.Loop));
    /// <summary>
    /// 今のQTEの状態を取得する。まだ使っていなければnull。
    /// </summary>
    internal DemonGodClashState? Current => _state;

    /// <summary>
    /// 読み込んだ設定を取得する。最初に使う時に読む。
    /// </summary>
    private BeamClashSettings Settings => _settings ??= BeamClashSettings.Load(Boss.AssetManager, settings);

}
