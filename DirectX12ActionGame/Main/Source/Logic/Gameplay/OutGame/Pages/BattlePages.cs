using System.Numerics;
using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 戦闘の決着を固定し、勝利の決めポーズまたは死亡の画面効果へ接続する。
/// </summary>
internal sealed class BattlePage : MenuPage {

    /// <summary>
    /// 戦闘結果と時間の読取先を保持する。
    /// </summary>
    private CombatSession? session;
    /// <summary>
    /// 終了時のHPを読むプレイヤーを保持する。
    /// </summary>
    private PlayerController? player;

    /// <summary>
    /// 選択した戦闘Sceneを取得する。
    /// </summary>
    internal override string? ContentScene => Services.Stage.Scene;

    /// <summary>
    /// 出撃の共有情報を受け取る。
    /// </summary>
    /// <param name="services">画面の共有情報</param>
    internal BattlePage(FrontEndServices services) : base(services, "battle") {

    }
    /// <summary>
    /// 戦闘の操作とHUDを再開する。
    /// </summary>
    internal override void Enter() {

        var scene = Services.Router.Current ?? throw new InvalidOperationException("戦闘シーンが読み込まれていません。");
        session = scene.GetComponents<CombatSession>().Single();
        player = scene.GetComponents<PlayerController>().Single();

        Services.SetBattleHud(true);
        Services.Context.Sounds?.SetSceneMusic(scene, Services.Stage.Music);

    }
    /// <summary>
    /// 確定した勝敗と計測値を保存し、結果に対応する表示へ渡す。
    /// </summary>
    /// <param name="input">設定を開く操作</param>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        if (session is null || player is null) {

            return;

        }
        if (input.Settings) {

            OpenSettings();
            return;

        }
        if (session.Result != CombatResult.Fighting) {

            Services.Summary = new BattleSummary(session.Result == CombatResult.Victory, session.ElapsedSeconds, player.HealthCurrent);
            if (session.Result == CombatResult.Victory) {

                Services.Records.Record(Services.Stage.Id, Services.Element.Id, session.ElapsedSeconds, player.TotalDamageTaken == 0);

            }
            Services.Navigate(session.Result == CombatResult.Victory ? FrontEndPage.Outcome : FrontEndPage.Death);

        }

    }

}

/// <summary>
/// 決めポーズに勝敗と進む入力だけを重ねる。
/// </summary>
internal sealed class OutcomePage : MenuPage {

    /// <summary>
    /// デバイスに応じた文字を表示する、共通の決定ボタンを保持する。
    /// </summary>
    private ButtonUI? proceed;
    /// <summary>
    /// 決着前の入力が漏れないための待機時間を保持する。
    /// </summary>
    private float elapsed;

    /// <summary>
    /// 決着した戦闘Sceneを維持する。
    /// </summary>
    internal override string? ContentScene => null;
    /// <summary>
    /// 決めの瞬間を暗転させず表示する。
    /// </summary>
    internal override bool FadeIn => false;
    /// <summary>
    /// 固定した戦闘結果を受け取る。
    /// </summary>
    /// <param name="services">画面の共有情報</param>
    internal OutcomePage(FrontEndServices services) : base(services, "outcome") {

    }
    /// <summary>
    /// キャラクターの構図を保ち、見出しと共通の決定ボタンを下部に表示する。
    /// </summary>
    internal override void Enter() {

        BattleSummary summary = Services.Summary ?? throw new InvalidOperationException("戦闘結果を取得できません。");
        Services.SetBattleHud(false);
        if (Services.Router.Current is { } scene) {

            if (!summary.Victory) {

                PauseContent();

            }

        }
        Services.Context.SimulationPause.Set(this, !summary.Victory);
        Canvas.Text("Victory");
        if (summary.Victory) {

            Services.Context.Sounds?.Play("result_victory");

        }
        Canvas.Rectangle("PromptBackground");
        proceed = AddButton("Proceed", () => Services.Navigate(FrontEndPage.Result));
        proceed.CenterCaption = true;
        Focus();
        RefreshPrompt();

    }
    /// <summary>
    /// 次の入力で黒背景のリザルトへ移る。
    /// </summary>
    /// <param name="input">進む操作</param>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        elapsed += deltaSeconds;
        RefreshPrompt();
        base.Update(input with { Confirm = elapsed > 0.25f && input.Confirm, Cancel = false }, deltaSeconds);

    }
    /// <summary>
    /// 使用中の入力デバイスに合わせた短い表示へ更新する。
    /// </summary>
    private void RefreshPrompt() {

        if (proceed is not null) {

            proceed.Caption = Seisei3DActionGame.Framework.InputLabels.For(Services.Context.Input, "Confirm");

        }

    }

}

/// <summary>
/// 黒背景に結果と次の行動を表示する。
/// </summary>
internal sealed class ResultPage : MenuPage {

    /// <summary>
    /// Deathを表示しきるまでの秒数を保持する。
    /// </summary>
    private const float HeadingFadeSeconds = 1.0f;
    /// <summary>
    /// Deathが表示しきってからボタンを出すまでの秒数を保持する。
    /// </summary>
    private const float ButtonDelaySeconds = 1.0f;
    /// <summary>
    /// フェードインする敗北見出しを保持する。勝利時はnull。
    /// </summary>
    private TextRenderer? deathHeading;
    /// <summary>
    /// Diedの表示に合わせて敗北音を開始済みかを保持する。
    /// </summary>
    private bool deathSoundStarted;
    /// <summary>
    /// 黒リザルトへ入ってからの実時間を保持する。
    /// </summary>
    private float elapsed;
    /// <summary>
    /// 待機時間が終わり、ボタンを表示済みかを保持する。
    /// </summary>
    private bool buttonsVisible;

    /// <summary>
    /// 結果の戦闘Sceneを保持する。
    /// </summary>
    internal override string? ContentScene => null;
    /// <summary>
    /// 勝敗の文字の位置を暗転で途切れさせない。
    /// </summary>
    internal override bool FadeIn => false;
    /// <summary>
    /// 固定した戦闘結果を受け取る。
    /// </summary>
    /// <param name="services">画面の共有情報</param>
    internal ResultPage(FrontEndServices services) : base(services, "result") {

    }
    /// <summary>
    /// 見出しを同じ位置へ保ち、黒背景に結果とボタンを表示する。
    /// </summary>
    internal override void Enter() {

        BattleSummary summary = Services.Summary ?? throw new InvalidOperationException("戦闘結果を取得できません。");
        PauseContent();
        Services.SetBattleHud(false);
        Canvas.Rectangle("Background");
        if (summary.Victory) {

            Canvas.Text("Victory");
            string[] labels = ["Stage", "Element", "Time", "Health"];
            string[] values = [Services.Stage.Name, Services.Element.DisplayName,
                BattleTimeText.Format(summary.Seconds), $"{summary.Health:0}"];
            // 記録を残さないステージは、ステージ名と属性だけを並べる。
            int rows = Services.Stage.KeepsRecords ? labels.Length : 2;
            for (int index = 0; index < rows; ++index) {

                Canvas.DetailRow(labels[index], values[index]);

            }

        }
        else {

            deathHeading = Canvas.Text("Died");
            deathHeading.Color = new Vector4(1, 1, 1, 0);

        }
        BindButtons();
        buttonsVisible = summary.Victory;
        foreach (ButtonUI view in Buttons) {

            view.Visible = buttonsVisible;

        }


    }
    /// <summary>
    /// Deathをフェードインし、表示完了の1秒後に配置済みボタンを表示する。
    /// </summary>
    /// <param name="input">ボタンが出てから受け付ける操作</param>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        elapsed += deltaSeconds;
        if (deathHeading is not null && !buttonsVisible) {

            if (!deathSoundStarted) {

                deathSoundStarted = true;
                Services.Context.Sounds?.Play("result_defeat");
                Services.Context.Sounds?.SetMusic("player_down");

            }
            deathHeading.Color = new Vector4(1, 1, 1, Math.Clamp(elapsed / HeadingFadeSeconds, 0.0f, 1.0f));
            if (elapsed >= HeadingFadeSeconds + ButtonDelaySeconds) {

                buttonsVisible = true;
                foreach (ButtonUI view in Buttons) {

                    view.Visible = true;

                }

            }
            // 出現したFrameまでの決定入力は捨て、連打で再戦へ抜けないようにする。
            return;

        }
        base.Update(input, deltaSeconds);

    }
    /// <summary>
    /// 配置済みの4ボタンを取得し、非表示のまま初期選択を確定する。並びはゲーム中のメニューと同じ。
    /// </summary>
    private void BindButtons() {

        string variant = Services.Summary?.Victory == true ? "Victory." : "Death.";
        AddButton(variant + "Restart", Services.RestartStage);
        AddButton(variant + "Elements", () => Services.Navigate(FrontEndPage.Elements));
        AddButton(variant + "Stages", () => Services.Navigate(FrontEndPage.Stages));
        AddButton(variant + "Title", () => Services.Navigate(FrontEndPage.Title));
        Focus();

    }

}
