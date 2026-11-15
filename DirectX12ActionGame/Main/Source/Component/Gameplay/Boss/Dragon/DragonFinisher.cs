using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 空中の最後の溜めから、入力・妖精の連射・ドラゴンの墜落・プレイヤーの着地を経て、共通の勝利演出へつなぐ。
/// </summary>
[SceneComponent("DragonFinisher")]
public sealed class DragonFinisher : BossSequence<DragonBossController>, IBossFinisherSequence {

    /// <summary>
    /// 撃破の演出の設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;

    /// <summary>
    /// 撃破の状態を保持する。
    /// </summary>
    private DragonFinisherState? _state;

    /// <summary>
    /// 共通のStateMachineへ渡す撃破の状態を取得する。
    /// </summary>
    internal override IBossState State => _state ??= new DragonFinisherState(Boss, DragonFinisherSettings.Load(Boss.AssetManager, settings), Boss.AssetManager);
    /// <summary>
    /// 今の撃破の状態を取得する。まだ使っていなければnull。
    /// </summary>
    internal DragonFinisherState? Current => _state;

}
