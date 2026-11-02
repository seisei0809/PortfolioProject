using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 死亡した戦闘を動かしたままモノクロ化と暗転を進め、黒いリザルトへ渡す。
/// </summary>
internal sealed class DeathPage : MenuPage {

    /// <summary>
    /// 進捗指定で再生する画面効果のPack内Pathを保持する。
    /// </summary>
    private const string EffectPath = "ScreenEffects/Death.screen.json";
    /// <summary>
    /// グレーへ変わるまでの実時間の秒数を保持する。
    /// </summary>
    private const float MonochromeSeconds = 1.5f;
    /// <summary>
    /// グレーの戦闘画面を保持する実時間の秒数を保持する。
    /// </summary>
    private const float GrayHoldSeconds = 1.0f;
    /// <summary>
    /// グレーから黒へ変わる実時間の秒数を保持する。
    /// </summary>
    private const float BlackoutSeconds = 1.5f;
    /// <summary>
    /// この画面が開始した画面効果の解除先を保持する。
    /// </summary>
    private ScreenEffectController? effects;
    /// <summary>
    /// 死亡後に進んだ実時間を保持する。
    /// </summary>
    private float elapsed;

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
    /// HUDを隠し、進行中の画面効果を解除して死亡用の進捗を初期化する。
    /// </summary>
    internal override void Enter() {

        _ = Services.Router.Current ?? throw new InvalidOperationException("戦闘シーンが読み込まれていません。");
        Services.SetBattleHud(false);

        effects = Services.Context.ScreenEffects
            ?? throw new InvalidOperationException("共通の画面効果を利用できません。");
        effects.Stop();
        effects.SetProgress(EffectPath, 0.0f);

    }
    /// <summary>
    /// 実時間を進捗へ変換して送り、完全に黒くなってからリザルトへ進む。
    /// </summary>
    /// <param name="input">演出中は受け付けない操作</param>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        elapsed += deltaSeconds;
        // 既存Effectの前半がモノクロ化、後半が暗転。中央の進捗を保持してグレーの間を作る。
        float progress = elapsed < MonochromeSeconds
            ? 0.5f * elapsed / MonochromeSeconds
            : 0.5f + 0.5f * Math.Clamp((elapsed - MonochromeSeconds - GrayHoldSeconds) / BlackoutSeconds, 0.0f, 1.0f);
        effects?.SetProgress(EffectPath, progress);
        if (elapsed >= MonochromeSeconds + GrayHoldSeconds + BlackoutSeconds) {

            Services.Navigate(FrontEndPage.Result);

        }

    }
    /// <summary>
    /// この画面の効果だけを解除し、次のSceneへ色や暗転を残さない。
    /// </summary>
    public override void Dispose() {

        effects?.Stop(EffectPath);
        base.Dispose();

    }

}
