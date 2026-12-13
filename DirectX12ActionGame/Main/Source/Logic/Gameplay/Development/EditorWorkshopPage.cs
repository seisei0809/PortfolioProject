using Seisei3DActionGame.Gameplay;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 既存のScene遷移へ、調整ワールドを一つの画面として接続する。
/// </summary>
internal sealed class EditorWorkshopPage : MenuPage {

    /// <summary>
    /// 灰色の平面とプレイヤーを置くSceneのパス。
    /// </summary>
    internal const string ScenePath = "Scenes/EditorWorkshop.scene.json";
    /// <summary>
    /// 台本を調整する画面かどうかを保持する。
    /// </summary>
    private readonly bool cinematic;

    /// <summary>
    /// 調整用Sceneを表示先とする。
    /// </summary>
    internal override string? ContentScene => cinematic ? Services.CinematicPreviewScene : ScenePath;
    /// <summary>
    /// 切替時のフェードを使わない。
    /// </summary>
    internal override bool FadeIn => false;
    /// <summary>
    /// 台本を調整中はゲーム側の設定メニューを開かない。
    /// </summary>
    internal override bool IsCinematic => cinematic;
    /// <summary>
    /// 調整中はBGMを止める。
    /// </summary>
    internal override string? Music => "";

    /// <summary>
    /// 共通の画面遷移と、Sceneに置いた空のグループへ接続する。
    /// </summary>
    /// <param name="services">既存の画面遷移と選択の共有先</param>
    /// <param name="cinematic">戦闘Sceneを使って台本を調整するか</param>
    internal EditorWorkshopPage(FrontEndServices services, bool cinematic = false) : base(services, "editor") {

        this.cinematic = cinematic;

    }

    /// <summary>
    /// 調整画面はGUI側から操作するため、カーソルを解放して始める。
    /// </summary>
    internal override void Enter() => Services.Context.Core.CursorLocked = false;
    /// <summary>
    /// ゲーム側の決定・戻る入力を調整画面へ流さない。
    /// </summary>
    /// <param name="input">今回のFrameのメニュー入力</param>
    /// <param name="deltaSeconds">今回のFrameで経過した秒数</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

    }

}
