using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 第1形態の最後のHPの区切りの演出部品。HPを1だけ残して止め、倒れた王が勝利の構えの途中で覚醒し、第2形態へ交代する。
/// 王は撃破しないので勝利も記録も確定しない。王の勝敗は交代先の第2形態で決まる。
/// </summary>
[SceneComponent("DemonKingAwakening")]
public sealed class DemonKingAwakening : BossSequence<DemonKingBossController>, IBossQteSequence {

    /// <summary>
    /// 覚醒の設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;
    /// <summary>
    /// 差し替えで消す物（通常の天井と周り）を保持する。
    /// </summary>
    [SerializeField]
    private GameObject[] hide = [];
    /// <summary>
    /// 差し替えで出す物（破壊後の天井・浮石）を保持する。
    /// </summary>
    [SerializeField]
    private GameObject[] show = [];
    /// <summary>
    /// 交代する第2形態のGameObjectを保持する。最初は非表示で置く。
    /// </summary>
    [SerializeField]
    private GameObject? successor = null;
    /// <summary>
    /// 覚醒で床の紋章を光でなぞる演出のGameObjectを保持する。無ければなぞらない。
    /// </summary>
    [SerializeField]
    private GameObject? floorTrace = null;

    /// <summary>
    /// 覚醒の状態を保持する。
    /// </summary>
    private DemonKingAwakeningState? _state;
    /// <summary>
    /// 差し替えで出す物を、読み込み後に非表示へ戻したかを保持する。
    /// </summary>
    private bool _prepared;

    /// <summary>
    /// 最後の区切りで王のHPを1だけ残す。0にすると、交代先が出る前に勝利の判定へ進む。
    /// </summary>
    float IBossQteSequence.FinalHealth => 1.0f;

    /// <summary>
    /// 共通のStateMachineへ渡す覚醒の状態を取得する。
    /// </summary>
    internal override IBossState State => _state ??= new DemonKingAwakeningState(Boss, DemonKingAwakeningSettings.Load(Boss.AssetManager, settings),
        Boss.AssetManager, hide, show, successor.RequireComponent<BossController>("DemonKingAwakening.successorには第2形態のボスが必要です。").GameObject,
        floorTrace?.RequireComponent<FloorTrace>("DemonKingAwakening.floorTraceにはFloorTraceが必要です。"));

    /// <summary>
    /// 参照を検証する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(settings, "DemonKingAwakening.settings");
        SettingsValidation.Require(successor is not null, "DemonKingAwakening.successor", "第2形態のGameObjectを指定してください。");

    }
    /// <summary>
    /// 差し替えで出す物（破壊後の天井・浮石）は、表示したままロードの間に準備させ、読み込みが終わったら非表示にする。
    /// 形態移行では有効と無効を切り替えるだけにし、その場で読み込みを待たない。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_prepared || !Scene.IsPrepared) {

            return;

        }

        _prepared = true;
        foreach (GameObject item in show) {

            item.Active = false;

        }

    }

}
