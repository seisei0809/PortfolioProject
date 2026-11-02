using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 操作の案内を戦闘の開始から一定時間だけ表示し、その後ゆっくり消す。登場演出中は時間を数えない。
/// </summary>
[SceneComponent("CombatHelpHud")]
public sealed class CombatHelpHud : Component {

    /// <summary>
    /// 登場演出の有無を読むボスを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? boss = null;
    /// <summary>
    /// 操作の文字のGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? text = null;
    /// <summary>
    /// 戦闘が始まってから、案内を全部表示したまま保つ秒数を保持する。
    /// </summary>
    [SerializeField]
    private float holdSeconds = 8.0f;
    /// <summary>
    /// 保持の後に消えるまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float fadeSeconds = 1.0f;

    /// <summary>
    /// Start時に解決したボスと表示部品をまとめる。
    /// </summary>
    private CombatHelpBindings? _bound;
    /// <summary>
    /// 戦闘として操作できる状態になってから経過した秒数を保持する。
    /// </summary>
    private float _elapsed;

    /// <summary>
    /// ボスと表示部品を解決し、時間の設定を検証する。
    /// </summary>
    public override void Start() {

        BossController bossController = boss.RequireComponent<BossController>("CombatHelpHud.bossにはBossControllerが必要です。");
        TextRenderer label = text.RequireComponent<TextRenderer>("CombatHelpHud.textにはTextRendererが必要です。");
        SettingsValidation.Number(holdSeconds, "CombatHelpHud.holdSeconds", 0.0f);
        SettingsValidation.Number(fadeSeconds, "CombatHelpHud.fadeSeconds", 0.0f, inclusiveMinimum: false);
        _bound = new CombatHelpBindings { Boss = bossController, Text = label, TextColor = label.Color };

    }
    /// <summary>
    /// 操作できる時間だけ数え、保持の後は文字の不透明度を下げて、終わったら非表示にする。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        // 登場演出中は時間を数えず、演出が終わってから8秒の案内を始める。再戦の登場でも同じように数え直す。
        if (bound.Boss.Cinematic) {

            _elapsed = 0.0f;

        } else {

            _elapsed += deltaSeconds;

        }
        float remaining = Math.Clamp((holdSeconds + fadeSeconds - _elapsed) / fadeSeconds, 0.0f, 1.0f);
        bound.Text.Color = new Vector4(bound.TextColor.X, bound.TextColor.Y, bound.TextColor.Z, bound.TextColor.W * remaining);
        bound.Text.Visible = remaining > 0.0f;

    }

}
