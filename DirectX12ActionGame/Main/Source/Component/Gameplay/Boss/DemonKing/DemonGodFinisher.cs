using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 第2形態の撃破の演出部品。QTEに勝った後、最後の一撃で胸を貫かれた魔王が手を伸ばし、光になって消える結末（DemonGodFinisherState）から勝利へつなぐ。
/// </summary>
[SceneComponent("DemonGodFinisher")]
public sealed class DemonGodFinisher : BossSequence<DemonGodBossController>, IBossFinisherSequence {

    /// <summary>
    /// 撃破の設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;

    /// <summary>
    /// 撃破の状態を保持する。
    /// </summary>
    private DemonGodFinisherState? _state;

    /// <summary>
    /// 共通のStateMachineへ渡す撃破の状態を取得する。
    /// </summary>
    internal override IBossState State => _state ??= Create();

    /// <summary>
    /// 設定を読み、体へ掛ける描き消しを用意して撃破の状態を作る。
    /// </summary>
    /// <returns>撃破の状態</returns>
    private DemonGodFinisherState Create() {

        DemonGodFinisherSettings loaded = DemonGodFinisherSettings.Load(Boss.AssetManager, settings);
        ModelRenderer model = GameObject.RequireComponent<RiggedModelRenderer>("DemonGodFinisherと同じGameObjectにRiggedModelRendererが必要です。");
        return new DemonGodFinisherState(Boss, loaded, Boss.AssetManager, new WarpForming(Core, Boss.AssetManager, loaded.Dissolve, model));

    }
    /// <summary>
    /// 今の撃破の状態を取得する。まだ使っていなければnull。
    /// </summary>
    internal DemonGodFinisherState? Current => _state;

    /// <summary>
    /// 設定値を検証する。
    /// </summary>
    public override void Start() => SettingsValidation.Text(settings, "DemonGodFinisher.settings");

}
