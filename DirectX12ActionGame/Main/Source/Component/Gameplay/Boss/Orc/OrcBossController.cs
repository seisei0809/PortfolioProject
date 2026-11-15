using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// オーク戦の演出設定とQTEの状態を所有し、専用の状態を共通のボス戦闘へ接続する。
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
    /// Profileの登場演出の設定を取得する。オークでは必須。
    /// </summary>
    internal BossIntroSettings Intro { get; private set; } = new();
    /// <summary>
    /// Profileの強化カットインの設定を取得する。オークでは必須。
    /// </summary>
    internal BossEmpowerSettings Empower { get; private set; } = new();
    /// <summary>
    /// Profileの登場と咆哮の演出カメラの設定を取得する。オークでは必須。
    /// </summary>
    internal BossCameraSettings CinematicCamera { get; private set; } = new();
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
    /// オークの部品が使うProfileの項目を必須として確かめ、Sceneで指定したオーク戦の演出設定を読む。
    /// </summary>
    /// <param name="profile">読み込んだProfile</param>
    protected override void LoadBossSettings(BossProfile profile) {

        const string path = "OrcBossController.profile";
        Intro = DataValidation.Required(profile.Intro, $"{path}.intro: オークの登場演出の設定を指定してください。");
        Empower = DataValidation.Required(profile.Empower, $"{path}.empower: オークの強化カットインの設定を指定してください。");
        CinematicCamera = DataValidation.Required(profile.Camera, $"{path}.camera: オークの演出カメラの設定を指定してください。");
        // 斧・顔の骨、せめぎあい・跳躍のClip、咆哮とせめぎあいのTimelineはオークの部品が使う。
        foreach ((string name, string value) in new[] { ("model.axeBone", profile.Model.AxeBone), ("model.faceBone", profile.Model.FaceBone),
            ("model.clashLoopClip", profile.Model.ClashLoopClip), ("model.leapAirClip", profile.Model.LeapAirClip),
            ("timelines.roar", profile.Timelines.Roar), ("timelines.clashStart", profile.Timelines.ClashStart),
            ("timelines.clashWin", profile.Timelines.ClashWin), ("timelines.clashLose", profile.Timelines.ClashLose) }) {

            SettingsValidation.Text(value, $"{path}.{name}");

        }
        Encounter = OrcBattleSettings.Load(Assets, encounter, profile);

    }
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

            adapter = new OrcBossStateAdapter(this, state);
            _adapters.Add(state, adapter);

        }

        return adapter;

    }

}
