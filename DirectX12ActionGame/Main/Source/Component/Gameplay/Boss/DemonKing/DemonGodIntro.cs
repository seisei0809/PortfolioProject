using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 第2形態（God）の登場の演出部品。覚醒の光の中から浮き上がって腕を開き、名乗ってから戦闘を始める。
/// 第1形態の覚醒の場面が始まる時に非表示で出され、姿を消して待ちながらモデルを準備する。場面の終わりの合図で登場を始める。
/// 台本の座標系は戦闘広場の中央で、正面は大扉の方。
/// </summary>
[SceneComponent("DemonGodIntro")]
public sealed class DemonGodIntro : BossSequence<DemonGodBossController>, IBossIntroSequence {

    /// <summary>
    /// 登場の台本のPathを保持する。
    /// </summary>
    [SerializeField]
    private string script = string.Empty;
    /// <summary>
    /// ボス名を出す合図の名前を保持する。
    /// </summary>
    [SerializeField]
    private string nameMarker = "name";

    /// <summary>
    /// 登場の状態を保持する。
    /// </summary>
    private DemonScriptState? _state;
    /// <summary>
    /// 第1形態の覚醒の場面が終わるまで待つ状態を保持する。
    /// </summary>
    private DemonGateState? _gate;
    /// <summary>
    /// 第1形態から登場の合図が出たかを保持する。
    /// </summary>
    private bool _released;

    /// <summary>
    /// 最初の開始で登場を再生する。
    /// </summary>
    bool IBossIntroSequence.PlaysOnStart => true;
    /// <summary>
    /// 再戦では登場を再生しない。
    /// </summary>
    bool IBossIntroSequence.PlaysOnRestart => false;

    /// <summary>
    /// 共通のStateMachineへ渡す登場の状態を取得する。
    /// </summary>
    internal override IBossState State => _gate ??= new DemonGateState(Appear, () => _released);

    /// <summary>
    /// 第1形態の覚醒の場面の終わりに、登場を始める合図を出す。
    /// </summary>
    internal void Release() => _released = true;

    /// <summary>
    /// 登場の台本を再生する状態を取得する。
    /// </summary>
    private DemonScriptState Appear => _state ??= new DemonScriptState("Appear",
        _ => BossCinematicScript.Load(Boss.AssetManager, script),
        owner => (Boss.ArenaCenter, Boss.ArenaForward),
        (owner, cinematic) => {

            if (cinematic.Passed(nameMarker)) {

                owner.TitleCardShown = true;

            }

        },
        owner => {

            owner.TitleCardShown = false;
            owner.StatusPresenter.ShowHud();
            owner.NextRecovery = owner.Phase.RecoverySeconds;
            owner.ChangeState(owner.IdleState);

        });

    /// <summary>
    /// 設定値を検証する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(script, "DemonGodIntro.script");
        SettingsValidation.Text(nameMarker, "DemonGodIntro.nameMarker");

    }

}
