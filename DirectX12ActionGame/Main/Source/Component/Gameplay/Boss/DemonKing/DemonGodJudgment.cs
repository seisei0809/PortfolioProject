using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 第2形態の1本目のHPの区切り（ピンチ）の演出部品。回復か裁きを溜める魔王を、覚醒したプレイヤーが弾き返す場面（DemonGodJudgmentState）へ進める。
/// </summary>
[SceneComponent("DemonGodJudgment")]
public sealed class DemonGodJudgment : BossSequence<DemonGodBossController>, IBossLastStandSequence {

    /// <summary>
    /// ピンチの場面の設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;

    /// <summary>
    /// ピンチの場面の状態を保持する。
    /// </summary>
    private DemonGodJudgmentState? _state;

    /// <summary>
    /// 共通のStateMachineへ渡すピンチの場面の状態を取得する。
    /// </summary>
    internal override IBossState State => _state ??= new DemonGodJudgmentState(Boss, DemonGodJudgmentSettings.Load(Boss.AssetManager, settings), Boss.AssetManager);
    /// <summary>
    /// 今のピンチの場面の状態を取得する。まだ使っていなければnull。
    /// </summary>
    internal DemonGodJudgmentState? Current => _state;
    /// <summary>
    /// プレイヤーがまだ覚醒していなければ、最後の区切りでQTEより先にこの場面を挟む。
    /// </summary>
    bool IBossLastStandSequence.Pending => !Boss.PlayerAwakened;

    /// <summary>
    /// 設定値を検証する。
    /// </summary>
    public override void Start() => SettingsValidation.Text(settings, "DemonGodJudgment.settings");

}
