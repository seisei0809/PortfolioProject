using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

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
    /// 円盤・輪郭・文字を持つScene配置のグループを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? note = null;
    /// <summary>
    /// 円環の下地を持つScene配置Objectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? tugTrack = null;
    /// <summary>
    /// 円環の塗りを持つScene配置Objectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? tugArc = null;
    /// <summary>
    /// 広がる輪を複製する、非表示の見本を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? feedbackTemplate = null;
    /// <summary>
    /// 同時に再生できる波紋の最大個数を保持する。
    /// </summary>
    [SerializeField]
    private int feedbackCount = 3;
    /// <summary>
    /// A/B/X/Y以外の操作案内に使う基準色（RGBA）を保持する。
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
    /// 見本から生成した波紋を所有する。
    /// </summary>
    private UIElementPool? feedbackPool;
    /// <summary>
    /// OnStartで解決した設定の値をまとめて保持する。
    /// </summary>
    private BossClashHudBindings? _bound;
    /// <summary>
    /// Sceneから取得した、せめぎあい中の表示部品の一式を保持する。
    /// </summary>
    private BossClashViews? _views;

    /// <summary>
    /// 所有する波紋のプールを解放する。
    /// </summary>
    public override void OnDestroy() {

        feedbackPool?.Dispose();
        feedbackPool = null;

    }
    /// <summary>
    /// 設定の値を検証して、表示の寸法・色・反応の時間を組み立てる。表示部品はSceneの参照から取得する。
    /// </summary>
    internal override void OnStart() {

        SettingsValidation.Require(feedbackCount > 0, "BossClashHud.feedbackCount", "正の個数を指定してください。");
        SettingsValidation.Require(buttonColor.Length == 4, "BossClashHud.buttonColor", "RGBAを指定してください。");
        SettingsValidation.Require(gaugeColor.Length == 4, "BossClashHud.gaugeColor", "RGBAを指定してください。");
        SettingsValidation.Require(trackColor.Length == 4, "BossClashHud.trackColor", "RGBAを指定してください。");
        SettingsValidation.Number(noteSize, "BossClashHud.noteSize", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Finite(buttonY, "BossClashHud.buttonY");
        SettingsValidation.Number(ringGap, "BossClashHud.ringGap", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(burstSeconds, "BossClashHud.burstSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(burstScale, "BossClashHud.burstScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(pressShrinkScale, "BossClashHud.pressShrinkScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(pressOvershootScale, "BossClashHud.pressOvershootScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(pressOvershootSeconds, "BossClashHud.pressOvershootSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(pressSettleSeconds, "BossClashHud.pressSettleSeconds", pressOvershootSeconds, inclusiveMinimum: false);

        _bound = new BossClashHudBindings {
            Layout = new ClashHudLayout(noteSize, buttonY, ringGap, ToColor(buttonColor)),
            Pulse = new ClashButtonPulseSettings(pressShrinkScale, pressOvershootScale, pressOvershootSeconds, pressSettleSeconds)
        };
        EnsureViews(_bound);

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

        BossClashViews views = EnsureViews(bound);
        views.Feedback.Advance(deltaSeconds);
        views.Pulse.Advance(deltaSeconds);
        if (status.ActionPrompt is BossActionPrompt actionPrompt) {

            HideClash(views);
            views.ActionPrompt.Draw(actionPrompt);
            return;

        }

        ClashModel? clash = status.Clash;
        if (clash is null) {

            HideClash(views);
            return;

        }

        UpdateButton(clash, views, bound);

    }

    /// <summary>
    /// 配置済みの表示部品を取得し、参照を保持する。
    /// </summary>
    /// <param name="bound">OnStartで解決した設定</param>
    /// <returns>生成済みの表示部品の一式</returns>
    private BossClashViews EnsureViews(BossClashHudBindings bound) {

        if (_views is not null) {

            return _views;

        }

        GameObject template = feedbackTemplate ?? throw new InvalidDataException("BossClashHud.feedbackTemplateを指定してください。");
        RectTransform layout = template.RequireComponent<RectTransform>("操作応答のひな形にはRectTransformが必要です。");
        feedbackPool = new UIElementPool(template, layout.Parent
            ?? throw new InvalidDataException("操作応答のひな形には配置の基準となる親が必要です。"));
        feedbackPool.SetCount(feedbackCount);
        NoteView button = NoteView.Bind(note ?? throw new InvalidDataException("BossClashHud.noteがありません。"));
        _views = new BossClashViews {
            Button = button,
            ActionPrompt = new ActionPromptView(button, bound.Layout, Input),
            Ring = new ClashTugRing(tugTrack.RequireComponent<SpriteRenderer>("BossClashHud.tugTrackがありません。"),
                tugArc.RequireComponent<SpriteRenderer>("BossClashHud.tugArcがありません。"), bound.Layout.RingGap,
                ToColor(trackColor), ToColor(gaugeColor)),
            Feedback = new QteButtonFeedback(feedbackPool.Items.Select(item => item.RequireComponent<SpriteRenderer>("QTEの外周にはSpriteRendererが必要です。")).ToArray(),
                new QteButtonFeedbackSettings(burstSeconds, burstScale)),
            Pulse = new ClashButtonPulse(bound.Pulse)
        };
        Seisei3DActionGame.UI.GameObjectGroup group = GameObject.GetComponent<Seisei3DActionGame.UI.GameObjectGroup>()
            ?? throw new InvalidDataException("BossClashHudにはGameObjectGroupが必要です。");
        group.Add(note!);
        foreach (GameObject item in _views.Ring.Objects.Concat(_views.Feedback.Objects)) {

            group.Add(item);

        }
        return _views;

    }
    /// <summary>
    /// このFrameの押下に反応を出し、ボタンと円環をせめぎあいの割合へ合わせる。
    /// </summary>
    /// <param name="clash">せめぎあいの状態</param>
    /// <param name="views">生成済みの表示部品の一式</param>
    /// <param name="bound">OnStartで解決した設定</param>
    private void UpdateButton(ClashModel clash, BossClashViews views, BossClashHudBindings bound) {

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
            views.Feedback.ShowPress(bound.Layout.NoteSize);

        }

        // 押した直後の大きさの反応を、ボタンの直径へ掛ける。
        float size = bound.Layout.NoteSize * views.Pulse.Scale();
        string label = Seisei3DActionGame.Framework.InputLabels.For(Input, "Attack");
        views.Button.Show(label, center, size, bound.Layout.ButtonColor, label.Length > 2 ? size * 0.2f : size * LabelRatio);
        views.Ring.Update(bound.Layout.NoteSize, clash.Progress);

    }
    /// <summary>
    /// ボタンと円環を隠す。
    /// </summary>
    /// <param name="views">生成済みの表示部品の一式</param>
    private static void HideClash(BossClashViews views) {

        views.Button.Hide();
        views.Ring.Hide();

    }
    /// <summary>
    /// 設定のRGBAの配列を色に変換する。
    /// </summary>
    /// <param name="color">RGBAの4要素の配列</param>
    /// <returns>表示色</returns>
    private static Vector4 ToColor(float[] color) => new(color[0], color[1], color[2], color[3]);

}
