using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// オークのボス。共通のBossControllerへ、オーク戦の演出設定（Encounter）と、せめぎあいの入力・負けた回数を加える。
/// 登場・区切り・せめぎあい・撃破の演出は、同じGameObjectへ付けたOrcIntro / OrcPhaseBreak / OrcClashQte / OrcFinisherが進める。
/// オーク専用の状態はOrcBossStateAdapterを通して共通のStateMachineへ渡す。
/// </summary>
[SceneComponent("OrcBossController")]
public sealed class OrcBossController : BossController {

    /// <summary>
    /// Sceneで選ぶ、両者が参加する戦闘演出のPathを保持する。
    /// </summary>
    [SerializeField]
    private string encounter = string.Empty;

    /// <summary>
    /// オーク専用の状態ごとに作った、共通のStateMachineへ渡す変換を保持する。
    /// </summary>
    private readonly Dictionary<IOrcBossState, OrcBossStateAdapter> _adapters = new(ReferenceEqualityComparer.Instance);
    /// <summary>
    /// 開始時に作る、せめぎあいのボタンの読み取りを保持する。
    /// </summary>
    private BossInputReader? _clashInputReader;

    /// <summary>
    /// キャラクター設定から独立して読み込んだオーク戦の演出設定を取得する。
    /// </summary>
    internal OrcBattleSettings Encounter { get; private set; } = new();
    /// <summary>
    /// 跳躍の着地点などに使う、演出設定が選んだステージの位置を取得する。
    /// </summary>
    internal override BossStageSettings Stage => Encounter.Stage;
    /// <summary>
    /// 連打のせめぎあいで負けた回数を取得する。再戦で0へ戻す。
    /// </summary>
    internal ClashFailureTally ClashFailures { get; } = new();
    /// <summary>
    /// せめぎあいのボタンを読む部品を取得する。
    /// </summary>
    internal BossInputReader ClashInputReader => _clashInputReader ?? throw new InvalidOperationException("OrcBossControllerは開始されていません。");

    /// <summary>
    /// せめぎあいで使う攻撃ボタンの読み取りを作る。
    /// </summary>
    protected override void OnBossStarted() {

        InputActionMap map = Input.GetActionMap("Player");
        _clashInputReader = new BossInputReader(map.GetAction("Attack"), map.GetAction("HeavyAttack"), Core, Input);

    }
    /// <summary>
    /// Sceneで指定したオーク戦の演出設定を読む。
    /// </summary>
    /// <param name="profile">読み込んだProfile</param>
    protected override void LoadBossSettings(BossProfile profile) => Encounter = OrcBattleSettings.Load(Assets, encounter, profile);
    /// <summary>
    /// 再戦でせめぎあいの負けた回数を0へ戻す。
    /// </summary>
    protected override void OnBossReset() => ClashFailures.Reset();

    /// <summary>
    /// オーク専用の状態へ切り替える。
    /// </summary>
    /// <param name="next">遷移先の状態</param>
    internal void ChangeState(IOrcBossState next) => ChangeState(Adapt(next));
    /// <summary>
    /// オーク専用の状態を、共通のStateMachineで扱える状態へ変換する。同じ状態には同じ変換を返す。
    /// </summary>
    /// <param name="state">オーク専用の状態</param>
    /// <returns>共通のStateMachineへ渡す状態</returns>
    internal IBossState Adapt(IOrcBossState state) {

        if (!_adapters.TryGetValue(state, out OrcBossStateAdapter? adapter)) {

            adapter = new OrcBossStateAdapter(state);
            _adapters.Add(state, adapter);

        }

        return adapter;

    }

}
