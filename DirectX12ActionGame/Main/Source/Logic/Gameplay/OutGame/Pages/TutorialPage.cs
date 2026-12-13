using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 練習の進捗をシーン内へ残し、短い案内・停止中のボタン・移動先だけを表示する。
/// </summary>
internal sealed class TutorialPage : MenuPage {

    /// <summary>
    /// シーンに保持される練習の進捗を保持する。
    /// </summary>
    private TutorialSession? session;
    /// <summary>
    /// 案内の文字を保持する。
    /// </summary>
    private TextRenderer? message;
    /// <summary>
    /// 現在案内するボタンの表示を保持する。
    /// </summary>
    private NoteView? prompt;
    /// <summary>
    /// 移動先の緑のひし形を保持する。
    /// </summary>
    private SpriteRenderer? destination;
    /// <summary>
    /// 目印の投影に使うカメラを保持する。
    /// </summary>
    private Camera? camera;
    /// <summary>
    /// チュートリアル全体で表示する操作案内の下地を保持する。
    /// </summary>
    private SpriteRenderer? helpBackground;
    /// <summary>
    /// 操作名・Action名・操作手順と、一列に並べる表示を保持する。
    /// </summary>
    private readonly List<(string Name, string Action, string Instruction, TextRenderer Label)> helpRows = [];
    /// <summary>
    /// 操作案内を最後に更新した接続済み機器の配置を保持する。nullはKeyboard/Mouse。
    /// </summary>
    private GamepadLayout? helpLayout;
    /// <summary>
    /// Keyboard/Mouseで開始した場合も、最初の操作案内を反映済みか保持する。
    /// </summary>
    private bool helpInitialized;
    /// <summary>
    /// 接続機器に合わせる練習終了の案内を保持する。
    /// </summary>
    private TextRenderer? finishHint;
    /// <summary>
    /// スキルゲージへ注目させる配置済みの暗幕を保持する。
    /// </summary>
    private SpriteRenderer? skillFocusShade;
    /// <summary>
    /// 説明の板を保持する。
    /// </summary>
    private SpriteRenderer? panel;
    /// <summary>
    /// 板の上の、今のレッスンの番号を保持する。
    /// </summary>
    private TextRenderer? lessonNumber;
    /// <summary>
    /// 板の上の、今のレッスンの名前を保持する。
    /// </summary>
    private TextRenderer? lessonTitle;
    /// <summary>
    /// 板の上の、レッスンの進み具合の塗りを保持する。
    /// </summary>
    private SpriteRenderer? progress;
    /// <summary>
    /// 板の右下の、次へ進むボタンを保持する。
    /// </summary>
    private AdvanceHintView? advance;
    /// <summary>
    /// 中央に出すレッスンの名前を保持する。
    /// </summary>
    private TutorialCardView? card;
    /// <summary>
    /// 画面を開いてからの秒数を保持する。
    /// </summary>
    private float elapsed;
    /// <summary>
    /// 説明の1行の高さ（基準解像度）を保持する。
    /// </summary>
    private const float MessageLineHeight = 33.0f;

    /// <summary>
    /// 選んだ練習場のシーンを取得する。
    /// </summary>
    internal override string? ContentScene => Services.Stage.Scene;
    /// <summary>
    /// この画面で開始するBGMを取得する。
    /// </summary>
    internal override string? Music => string.Empty;
    /// <summary>
    /// 確認画面を取り消した時も、練習の表示を暗転させない。
    /// </summary>
    internal override bool FadeIn => false;
    /// <summary>
    /// 共通の勝利演出中は通常操作と設定を受け付けない。
    /// </summary>
    internal override bool IsCinematic => session?.Ending == true;

    /// <summary>
    /// 画面の共有情報を受け取る。
    /// </summary>
    /// <param name="services">画面と入力の接続先</param>
    internal TutorialPage(FrontEndServices services) : base(services, "tutorial") {

    }
    /// <summary>
    /// 背景の進捗を再利用して、案内だけを構築する。
    /// </summary>
    internal override void Enter() {

        var scene = Services.Router.Current ?? throw new InvalidOperationException("チュートリアルのシーンを取得できません。");
        session = scene.GetComponents<TutorialSession>().Single();
        session.RearmPrompt();
        camera = scene.GetComponents<Camera>().Single();

        if (session.Ending || session.Choosing) {

            Services.SetBattleHud(false);
            return;

        }

        Services.SetBattleHud(true);
        panel = Canvas.Rectangle("MessageBackground");
        Canvas.Rectangle("HeaderBackground");
        lessonNumber = Canvas.Text("LessonNumber");
        lessonTitle = Canvas.Text("LessonTitle");
        Canvas.Rectangle("ProgressBack");
        progress = Canvas.Rectangle("ProgressFill");
        advance = new AdvanceHintView(Canvas.Rectangle("AdvanceKey"), Canvas.Text("AdvanceLabel"), Canvas.Text("AdvanceCaption"));
        card = new TutorialCardView(Canvas);
        message = Canvas.Text("Message");
        skillFocusShade = Canvas.Rectangle("SkillFocusShade");
        destination = Canvas.Rectangle("Destination");
        prompt = NoteView.Bind(Canvas.Object("Prompt"));
        helpBackground = Canvas.Rectangle("HelpBackground");
        for (int index = 0; index < ControlHelpEntry.Tutorial.Count; ++index) {

            TextRenderer label = Canvas.Text($"Help.{index}");
            helpRows.Add((ControlHelpEntry.Tutorial[index].Name, ControlHelpEntry.Tutorial[index].Action, ControlHelpEntry.Tutorial[index].Instruction, label));

        }
        Canvas.Rectangle("FinishHintBackground");
        finishHint = Canvas.Text("FinishHint");
        UpdateHelp();

    }
    /// <summary>
    /// 現在の指示と選択機器のボタンを表示し、設定の開閉を受け付ける。
    /// </summary>
    /// <param name="input">設定操作</param>
    /// <param name="deltaSeconds">実時間</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        if (session?.Choosing == true) {

            Services.Navigate(FrontEndPage.TutorialChoice);
            return;

        }
        if (session?.Ending == true) {

            Canvas.Dispose();
            Services.SetBattleHud(false);
            if (session.VictoryShown) {

                Services.Summary = new BattleSummary(true, 0, session.Actor.HealthCurrent);
                Services.Navigate(FrontEndPage.Outcome);

            }
            return;

        }
        if (input.FinishTutorial && !(input.Confirm && session?.WaitingForConfirmation == true)) {

            Services.Navigate(FrontEndPage.TutorialFinish);
            return;

        }
        if (input.Settings) {

            OpenSettings();
            return;

        }
        if (session is null || message is null || prompt is null || destination is null) {

            return;

        }
        session.TickPrompt(deltaSeconds);
        elapsed += deltaSeconds;
        ShowLesson(session, message);
        if (skillFocusShade is not null) {

            skillFocusShade.Visible = session.FocusSkillGauge;

        }
        UpdateHelp();
        if (session.PromptAction.Length > 0 && !session.WaitingForConfirmation) {

            InputAction action = Services.Context.Input.GetActionMap(session.PromptMap).GetAction(session.PromptAction);
            string label = InputLabels.For(action, helpLayout);
            Vector4 color = NoteView.FaceColor(action, new Vector4(0, 0.5f, 1, 1));
            prompt.Show(label, new Vector2(0, 180), 120, color, label.Length > 2 ? 24 : 48);

        }
        else {

            prompt.Hide();

        }
        destination.Visible = false;
        if (session.Destination is Vector3 target && camera?.TryWorldToScreen(target + Vector3.UnitY * 0.3f, out Vector2 point) == true) {

            (uint width, uint height) = Services.Context.Core.GetClientSize();
            destination.Position = Services.Context.UIBoard.ToReferencePosition(point, width, height) - destination.Size * 0.5f;
            destination.Visible = true;

        }

    }
    /// <summary>
    /// 今のレッスンの名前・進み具合・説明の板・次へ進むボタンと、中央の大きな文字を反映する。
    /// </summary>
    /// <param name="current">練習の進捗</param>
    /// <param name="text">説明の文字</param>
    private void ShowLesson(TutorialSession current, TextRenderer text) {

        if (panel is null || lessonNumber is null || lessonTitle is null || progress is null || advance is null || card is null) {

            return;

        }
        card.Draw(current.Card, current.CardOpacity);
        lessonNumber.Text = current.FreePractice ? string.Empty : $"Lesson {current.LessonNumber} / {current.LessonCount}";
        lessonTitle.Text = current.LessonTitle;
        GaugeLayout.SetRatio(progress, current.Progress);
        progress.Visible = current.Progress > 0.0f;

        // 中央に大きな文字を出している間と、説明のない間は板を出さない。
        bool explaining = current.Message.Length > 0 && current.Card is null;
        panel.Visible = explaining;
        text.Visible = explaining;
        if (text.Text != current.Message) {

            text.Text = current.Message;
            int lines = current.Message.Count(character => character == '\n') + 1;
            text.Layout.SetSize(new Vector2(0.0f, lines * MessageLineHeight), text.GameObject.Scene!.LayoutBoard);

        }
        if (explaining && current.CanConfirm) {

            InputAction action = Services.Context.Input.GetActionMap(current.PromptMap).GetAction(current.PromptAction);
            advance.Show(action, helpLayout, elapsed);

        }
        else {

            advance.Hide();

        }

    }
    /// <summary>
    /// 自由練習になってから左中段へ操作を一行ずつ縦に並べ、選択端末の接続・切断と配置の変化に合わせる。
    /// </summary>
    private void UpdateHelp() {

        if (helpBackground is null) {

            return;

        }
        // 再接続用の選択情報と表示を分け、切断中はKeyboard/Mouseの案内へ戻す。
        GamepadLayout? layout = Services.Context.Input.SelectedGamepad is { Connected: true } gamepad ? gamepad.Layout : null;
        // 操作一覧と終了案内は自由練習だけに出し、レッスン中の説明とボタン案内の邪魔をしない。
        bool freePractice = session?.FreePractice == true;
        Canvas.SetActive("HelpBackground", freePractice);
        Canvas.SetActive("FinishHintBackground", freePractice);
        bool refresh = !helpInitialized || layout != helpLayout;
        if (finishHint is not null && refresh) {

            // キーボードはキー、ゲームパッドは左右のトリガーの同時押しを案内する。
            string finish = layout is null ? InputLabels.For(Services.Context.Input, layout, "FinishTutorial")
                : InputLabels.For(Services.Context.Input, layout, "FinishTutorialLeft") + " + "
                + InputLabels.For(Services.Context.Input, layout, "FinishTutorialRight");
            finishHint.Text = finish + " : 練習を終了";

        }
        foreach (var row in helpRows) {

            if (refresh) {

                string binding = InputLabels.For(Services.Context.Input, layout, row.Action);
                row.Label.Text = row.Name + " : " + binding + row.Instruction;

            }

        }
        if (refresh) {

            helpLayout = layout;
            helpInitialized = true;

        }

    }
}
