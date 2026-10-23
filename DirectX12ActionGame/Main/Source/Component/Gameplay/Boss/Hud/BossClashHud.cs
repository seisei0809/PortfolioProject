using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあい（連打）中のHUD。画面中央下に攻撃ボタン1つと、その周りのせめぎあいの円環を出す。
/// このクラスはSceneの設定を受け取り、ボタン・円環・押した時の反応の表示部品へ値を渡すことだけを担当する。
/// </summary>
[SceneComponent("BossClashHud")]
public sealed class BossClashHud : BossHudPart {

    /// <summary>
    /// ボタン名の大きさを、ボタンの直径に対する割合で決める。
    /// </summary>
    private const float LabelRatio = 0.4f;
    /// <summary>
    /// ボタンの円盤のTexture Asset Pathを保持する。
    /// </summary>
    [SerializeField]
    private string discTexture = "Textures/QteNoteDisc.png";
    /// <summary>
    /// ボタンの固定輪郭と白い輪のTexture Asset Pathを保持する。
    /// </summary>
    [SerializeField]
    private string ringTexture = "Textures/QteNoteRing.png";
    /// <summary>
    /// 円環の画像を置くTexture Asset Pathの接頭辞を保持する。末尾は/にする。
    /// </summary>
    [SerializeField]
    private string timerTexturePrefix = "Textures/QteTimer/";
    /// <summary>
    /// 通常攻撃ボタンの色（RGBA）を保持する。
    /// </summary>
    [SerializeField]
    private float[] buttonColor = [0.0f, 0.5f, 1.0f, 1.0f];
    /// <summary>
    /// Player側の扇形の色（RGBA）を保持する。
    /// </summary>
    [SerializeField]
    private float[] gaugeColor = [0.0f, 0.5f, 1.0f, 1.0f];
    /// <summary>
    /// ボス側の下地の色（RGBA）を保持する。
    /// </summary>
    [SerializeField]
    private float[] trackColor = [1.0f, 0.0f, 0.0f, 0.8f];
    /// <summary>
    /// ボタンの直径（UIの基準解像度でのPixel）を保持する。
    /// </summary>
    [SerializeField]
    private float noteSize = 136.0f;
    /// <summary>
    /// ボタンを置く高さ（画面中央からの下方向のPixel）を保持する。顔を狙う構図で人物の顔へ重ならないよう、画面下寄りへ置く。
    /// </summary>
    [SerializeField]
    private float buttonY = 80.0f;
    /// <summary>
    /// ボタンの縁から円環の内側までの間隔（Pixel）を保持する。
    /// </summary>
    [SerializeField]
    private float ringGap = 4.0f;
    /// <summary>
    /// 白い輪が広がって消えるまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float burstSeconds = 0.25f;
    /// <summary>
    /// 白い輪が広がり終わる時の、ボタンの大きさに対する倍率を保持する。
    /// </summary>
    [SerializeField]
    private float burstScale = 1.7f;
    /// <summary>
    /// 押し込んだ時のボタンの大きさの倍率を保持する。
    /// </summary>
    [SerializeField]
    private float pressShrinkScale = 0.82f;
    /// <summary>
    /// 跳ね返った時のボタンの大きさの倍率を保持する。
    /// </summary>
    [SerializeField]
    private float pressOvershootScale = 1.08f;
    /// <summary>
    /// 押してから跳ね返りに達するまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float pressOvershootSeconds = 0.06f;
    /// <summary>
    /// 押してから元の大きさへ戻り終わるまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float pressSettleSeconds = 0.12f;
    /// <summary>
    /// OnStartで解決した設定の値をまとめて保持する。
    /// </summary>
    private ClashBound? _bound;
    /// <summary>
    /// 最初に必要になった時に生成した、せめぎあい中の表示部品の一式を保持する。
    /// </summary>
    private ClashViews? _views;

    /// <summary>
    /// 設定の値を検証して、表示の寸法・色・反応の時間を組み立てる。表示部品はSceneから最初に必要になった時に作る。
    /// </summary>
    internal override void OnStart() {

        SettingsValidation.Require(buttonColor.Length == 4, "BossClashHud.buttonColor", "RGBA required");
        SettingsValidation.Require(gaugeColor.Length == 4, "BossClashHud.gaugeColor", "RGBA required");
        SettingsValidation.Require(trackColor.Length == 4, "BossClashHud.trackColor", "RGBA required");
        SettingsValidation.Number(noteSize, "BossClashHud.noteSize", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Finite(buttonY, "BossClashHud.buttonY");
        SettingsValidation.Number(ringGap, "BossClashHud.ringGap", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(timerTexturePrefix, "BossClashHud.timerTexturePrefix");
        SettingsValidation.Number(burstSeconds, "BossClashHud.burstSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(burstScale, "BossClashHud.burstScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(pressShrinkScale, "BossClashHud.pressShrinkScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(pressOvershootScale, "BossClashHud.pressOvershootScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(pressOvershootSeconds, "BossClashHud.pressOvershootSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(pressSettleSeconds, "BossClashHud.pressSettleSeconds", pressOvershootSeconds, inclusiveMinimum: false);

        _bound = new ClashBound {
            Layout = new ClashHudLayout(noteSize, buttonY, ringGap, ringTexture, discTexture, ToColor(buttonColor)),
            Pulse = new ClashButtonPulseSettings(pressShrinkScale, pressOvershootScale, pressOvershootSeconds, pressSettleSeconds)
        };

    }
    /// <summary>
    /// せめぎあいの入力を受け付ける間だけボタンと円環を表示し、押した時の反応と円環の割合を更新する。ボタンの案内は別の表示として優先する。
    /// </summary>
    /// <param name="status">ボスの表示用の状態</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal override void Refresh(BossStatusSnapshot status, float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        ClashViews views = EnsureViews(bound);
        views.Feedback.Advance(deltaSeconds);
        views.Pulse.Advance(deltaSeconds);
        if (status.ActionPrompt is BossActionPrompt actionPrompt) {

            HideClash(views);
            views.ActionPrompt.Draw(actionPrompt);
            return;

        }

        ClashModel? clash = status.Clash;
        if (clash is null || clash.IntroActive) {

            HideClash(views);
            return;

        }

        UpdateButton(clash, views, bound);

    }

    /// <summary>
    /// 表示部品を最初に必要になった時にだけ生成する。
    /// </summary>
    /// <param name="bound">OnStartで解決した設定</param>
    /// <returns>生成済みの表示部品の一式</returns>
    private ClashViews EnsureViews(ClashBound bound) {

        if (_views is not null) {

            return _views;

        }

        Scene scene = GameObject.Scene ?? throw new InvalidOperationException("BossClashHud must be in a Scene.");
        NoteView note = NoteView.Create(scene, "ClashCurrent", bound.Layout.RingTexture, bound.Layout.DiscTexture);
        _views = new ClashViews {
            Button = note,
            ActionPrompt = new ActionPromptView(note, bound.Layout),
            Ring = new ClashTugRing(scene, timerTexturePrefix, bound.Layout.RingGap, ToColor(trackColor), ToColor(gaugeColor)),
            Feedback = new QteButtonFeedback(scene, new QteButtonFeedbackSettings(ringTexture, burstSeconds, burstScale)),
            Pulse = new ClashButtonPulse(bound.Pulse)
        };
        return _views;

    }
    /// <summary>
    /// このFrameの押下に反応を出し、ボタンと円環をせめぎあいの割合へ合わせる。
    /// </summary>
    /// <param name="clash">せめぎあいの状態</param>
    /// <param name="views">生成済みの表示部品の一式</param>
    /// <param name="bound">OnStartで解決した設定</param>
    private static void UpdateButton(ClashModel clash, ClashViews views, ClashBound bound) {

        Vector2 center = new(0.0f, bound.Layout.ButtonY);
        foreach (ClashJudgeEvent judge in clash.JudgeEvents) {

            if (judge.Judge == ClashJudge.Correct) {

                views.Pulse.Press();

            }

        }

        // 衝撃波の拍が鳴った時だけ、白い輪を広げる。挑戦が新しくなって拍の数が戻った時は数え直す。
        if (clash.ShockBeats < views.ShownBeats) {

            views.ShownBeats = 0;

        }

        if (clash.ShockBeats > views.ShownBeats) {

            views.ShownBeats = clash.ShockBeats;
            views.Feedback.ShowPress(center, bound.Layout.NoteSize);

        }

        // 押した直後の大きさの反応を、ボタンの直径へ掛ける。
        float size = bound.Layout.NoteSize * views.Pulse.Scale();
        views.Button.Show(clash.Gamepad ? "X" : "Enter", center, size, bound.Layout.ButtonColor, size * LabelRatio);
        views.Ring.Update(center, bound.Layout.NoteSize, clash.Progress);

    }
    /// <summary>
    /// ボタンと円環を隠す。
    /// </summary>
    /// <param name="views">生成済みの表示部品の一式</param>
    private static void HideClash(ClashViews views) {

        views.Button.Hide();
        views.Ring.Hide();

    }
    /// <summary>
    /// 設定のRGBAの配列を色に変換する。
    /// </summary>
    /// <param name="color">RGBAの4要素の配列</param>
    /// <returns>表示色</returns>
    private static Vector4 ToColor(float[] color) => new(color[0], color[1], color[2], color[3]);

    /// <summary>
    /// OnStartで解決した設定と配置をまとめる。
    /// </summary>
    private sealed class ClashBound {

        /// <summary>
        /// ボタンの寸法・画像・色を取得または設定する。
        /// </summary>
        internal required ClashHudLayout Layout { get; init; }
        /// <summary>
        /// 押した時の大きさの反応の倍率と時間を取得または設定する。
        /// </summary>
        internal required ClashButtonPulseSettings Pulse { get; init; }

    }
    /// <summary>
    /// せめぎあい中に使う表示部品の一式をまとめる。
    /// </summary>
    private sealed class ClashViews {

        /// <summary>
        /// 中央の攻撃ボタンの表示枠を取得または設定する。
        /// </summary>
        internal required NoteView Button { get; init; }
        /// <summary>
        /// 決めの一撃や最後の放出の案内に使うボタンの表示部品を取得または設定する。
        /// </summary>
        internal required ActionPromptView ActionPrompt { get; init; }
        /// <summary>
        /// ボタンの周りのせめぎあいの円環を取得または設定する。
        /// </summary>
        internal required ClashTugRing Ring { get; init; }
        /// <summary>
        /// 衝撃波の拍ごとに出す白い輪の部品を取得または設定する。
        /// </summary>
        internal required QteButtonFeedback Feedback { get; init; }
        /// <summary>
        /// 押した時の大きさの反応を取得または設定する。
        /// </summary>
        internal required ClashButtonPulse Pulse { get; init; }
        /// <summary>
        /// 白い輪を出した衝撃波の拍の数を取得または設定する。
        /// </summary>
        internal int ShownBeats { get; set; }

    }

}
