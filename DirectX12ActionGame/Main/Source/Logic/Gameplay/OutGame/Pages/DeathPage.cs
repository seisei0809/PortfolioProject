using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 倒れた後の画面の移り変わり（既定はモノクロ化→暗転、戦闘は動かしたまま）を進め、黒いリザルトへ渡す。
/// 倒した側がプレイヤーへDeathPresentationを渡していれば、その画面効果・秒数・戦闘を止めるかに従う。
/// </summary>
internal sealed class DeathPage : MenuPage {

    /// <summary>
    /// この画面が開始した画面効果の解除先を保持する。
    /// </summary>
    private ScreenEffectController? effects;
    /// <summary>
    /// 死亡後に進んだ実時間を保持する。
    /// </summary>
    private float elapsed;
    /// <summary>
    /// 今回の画面の移り変わりを保持する。
    /// </summary>
    private DeathPresentation presentation = DeathPresentation.Default;

    /// <summary>
    /// 死亡した戦闘Sceneを維持する。
    /// </summary>
    internal override string? ContentScene => null;
    /// <summary>
    /// 色の変化に共通の黒フェードを重ねない。
    /// </summary>
    internal override bool FadeIn => false;
    /// <summary>
    /// 結果と遷移先の共有情報を受け取る。
    /// </summary>
    /// <param name="services">画面の共有情報</param>
    internal DeathPage(FrontEndServices services) : base(services, "death") {

    }
    /// <summary>
    /// HUDを隠し、進行中の画面効果を解除して、倒れたプレイヤーの移り変わりの進捗を初期化する。
    /// </summary>
    internal override void Enter() {

        var scene = Services.Router.Current ?? throw new InvalidOperationException("戦闘シーンが読み込まれていません。");
        Services.SetBattleHud(false);

        presentation = scene.GetComponents<PlayerController>().FirstOrDefault()?.DeathPresentation ?? DeathPresentation.Default;
        effects = Services.Context.ScreenEffects
            ?? throw new InvalidOperationException("共通の画面効果を利用できません。");
        effects.Stop();
        effects.SetProgress(presentation.ScreenEffect, 0.0f);
        // 指定があれば、画面が移り変わる間は戦闘を止める（倒れた瞬間で時間を止めた見せ方）。
        if (presentation.FreezeBattle) {

            Services.Context.SimulationPause.Set(this, true);

        }

    }
    /// <summary>
    /// 実時間を進捗へ変換して送り、完全に黒くなってからリザルトへ進む。
    /// </summary>
    /// <param name="input">演出中は受け付けない操作</param>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        elapsed += deltaSeconds;
        // 画面効果の前半（モノクロ化・白くなる）と後半（暗転）の間に、前半の終わりの画面を保持する間を作る。
        effects?.SetProgress(presentation.ScreenEffect, presentation.Progress(elapsed));
        if (elapsed >= presentation.TotalSeconds) {

            Services.Navigate(FrontEndPage.Result);

        }

    }
    /// <summary>
    /// この画面の効果と戦闘の停止だけを解除し、次のSceneへ色や暗転を残さない。
    /// </summary>
    public override void Dispose() {

        effects?.Stop(presentation.ScreenEffect);
        Services.Context.SimulationPause.Release(this);
        base.Dispose();

    }

}
