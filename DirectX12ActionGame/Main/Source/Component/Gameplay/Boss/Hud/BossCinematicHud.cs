using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 操作できる戦闘と操作停止中の演出で、通常HUDと黒帯を切り替える。
/// </summary>
[SceneComponent("BossCinematicHud")]
public sealed class BossCinematicHud : Component {

    /// <summary>
    /// 操作停止の取得先を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? boss = null;
    /// <summary>
    /// 演出中に隠す通常HUDの描画先を保持する。
    /// </summary>
    [SerializeField]
    private string[] combatHud = [];
    /// <summary>
    /// 演出中に表示する上下の黒帯を保持する。
    /// </summary>
    [SerializeField]
    private string[] letterbox = [];

    /// <summary>
    /// OnStart時に解決した表示部品をまとめて保持する。
    /// </summary>
    private CinematicBound? _bound;
    /// <summary>
    /// 通常HUDの文字描画を保持する。
    /// </summary>
    private TextRenderer[] _texts = [];
    /// <summary>
    /// 通常HUDの図形描画を保持する。
    /// </summary>
    private SpriteRenderer[] _sprites = [];
    /// <summary>
    /// 上下の黒帯の描画を保持する。
    /// </summary>
    private SpriteRenderer[] _bars = [];

    /// <summary>
    /// 表示担当を解決する。QTE案内と勝敗表示は通常HUDの対象に含めない。
    /// </summary>
    public override void Start() {

        BossController bossController = boss.RequireComponent<BossController>("BossCinematicHud.boss requires BossController.");
        SettingsValidation.NotNull(combatHud, "BossCinematicHud.combatHud", "combatHud required");
        SettingsValidation.Require(combatHud.Length > 0 && combatHud.All(name => !string.IsNullOrWhiteSpace(name)), "BossCinematicHud.combatHud", "non-empty sprite names required");
        SettingsValidation.NotNull(letterbox, "BossCinematicHud.letterbox", "two letterbox sprites required");
        SettingsValidation.Require(letterbox.Length == 2 && letterbox.All(name => !string.IsNullOrWhiteSpace(name)), "BossCinematicHud.letterbox", "two non-empty sprite names required");

        GameObject[] targets = combatHud.Select(Resolve).ToArray();
        _texts = targets.SelectMany(item => item.Components.OfType<TextRenderer>()).ToArray();
        _sprites = targets.SelectMany(item => item.Components.OfType<SpriteRenderer>()).ToArray();
        _bars = letterbox.Select(id => Resolve(id).RequireComponent<SpriteRenderer>($"Letterbox '{id}' requires SpriteRenderer.")).ToArray();
        _bound = new CinematicBound { Boss = bossController };
        Apply(true);

    }
    /// <summary>
    /// 状態遷移後の操作可否と通常HUDの表示を同じFrameで揃える。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        Apply(bound.Boss.Cinematic);

    }

    /// <summary>
    /// Scene内のID参照を初期化時にだけ解決する。
    /// </summary>
    /// <param name="id">参照先のGameObject ID</param>
    /// <returns>参照先</returns>
    private GameObject Resolve(string id) => DataValidation.Required(Scene.GameObjects.SingleOrDefault(item => item.Id == id), $"BossCinematicHud cannot find '{id}'.");
    /// <summary>
    /// 通常HUDの更新は続けたまま、描画の参加だけを切り替える。
    /// </summary>
    /// <param name="cinematic">演出中か</param>
    private void Apply(bool cinematic) {

        foreach (TextRenderer text in _texts) {

            text.PresentationVisible = !cinematic;

        }
        foreach (SpriteRenderer sprite in _sprites) {

            sprite.PresentationVisible = !cinematic;

        }
        foreach (SpriteRenderer bar in _bars) {

            bar.Visible = cinematic;

        }

    }

    /// <summary>
    /// OnStart時に解決したボスをまとめる。
    /// </summary>
    private sealed class CinematicBound {

        /// <summary>
        /// 演出中かどうかを読むボスを取得する。
        /// </summary>
        internal required BossController Boss { get; init; }

    }

}
