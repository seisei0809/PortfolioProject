using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Lock-on対象の照準と、敵に宿っている妖精の数を文字で表示する。HPの表示はボスのHUDへ分ける。
/// </summary>
[SceneComponent("CombatHud")]
public sealed class CombatHud : Component {

    /// <summary>
    /// Lock-on中に画面中央へ照準を出すTextRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? reticleText = null;
    /// <summary>
    /// 敵に宿っている妖精の数を表示するTextRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? markText = null;
    /// <summary>
    /// 敵の狙い位置から見た、宿った数の表示位置の下方向のずれ（UI座標）を保持する。
    /// </summary>
    [SerializeField]
    private float markTextOffset = 40.0f;

    /// <summary>
    /// Start時に解決したPlayer・文字・カメラをまとめる。
    /// </summary>
    private CombatHudBindings? _bound;

    /// <summary>
    /// 表示先のTextRendererを解決する。
    /// </summary>
    public override void Start() {

        PlayerStatusPresenter presenter = BattleHudSources.For(Scene).Player.Status;
        TextRenderer reticleLabel = RequireText(reticleText, nameof(reticleText));
        TextRenderer markLabel = RequireText(markText, nameof(markText));
        Camera cameraComponent = BattleHudSources.For(Scene).Camera;
        _bound = new CombatHudBindings {
            Player = presenter,
            Registry = CombatRegistry.For(BattleHudSources.For(Scene).Player.Scene),
            Reticle = reticleLabel,
            Mark = markLabel,
            Camera = cameraComponent,
            ReticleOffset = reticleLabel.Position
        };

    }
    /// <summary>
    /// Characterの移動・攻撃が終わった後の状態を照準と妖精の数へ反映する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        if (!bound.Player.IsRuntimeReady) {

            return;

        }

        // Lock中はその敵、未Lock時は生きている最初の敵の照準を表示する。
        Character? enemy = bound.Player.LockOnTarget?.Character ?? FindFirstEnemy(bound);
        UpdateReticle(enemy, bound);

    }
    /// <summary>
    /// 敵の狙い位置を画面座標へ変換し、照準と宿った数をそこへ置く。画面外や背後なら表示しない。
    /// </summary>
    /// <param name="enemy">戦闘対象の敵Character</param>
    /// <param name="bound">Start時に解決した表示部品</param>
    private void UpdateReticle(Character? enemy, CombatHudBindings bound) {

        int marks = enemy is null ? 0 : bound.Player.CountMarks(enemy);
        bool locked = bound.Player.LockOnTarget is not null && ReferenceEquals(bound.Player.LockOnTarget.Character, enemy);
        if (enemy is null || (!locked && marks == 0) || !bound.Camera.TryWorldToScreen(enemy.AimPoint, out Vector2 screen)) {

            bound.Reticle.Text = string.Empty;
            bound.Mark.Text = string.Empty;
            return;

        }

        // Pixel座標を、画面中央を原点にしたUIの基準解像度の座標へ直す。
        (uint width, uint height) = Core.GetClientSize();
        Vector2 design = UIBoard.ToReferencePosition(screen, width, height, centered: true);
        bound.Reticle.Position = design + bound.ReticleOffset;
        bound.Reticle.Text = locked ? "◇" : string.Empty;
        bound.Mark.Position = new Vector2(0.0f, markTextOffset);
        bound.Mark.Text = new string('◆', marks);

    }
    /// <summary>
    /// GameObjectからTextRendererを取得する。
    /// </summary>
    /// <param name="gameObject">部品またはAssetを配置するGameObject</param>
    /// <param name="fieldName">検証エラーに表示するJSON Field名</param>
    /// <returns>TextRenderer</returns>
    private static TextRenderer RequireText(GameObject? gameObject,
        string fieldName) => gameObject.RequireComponent<TextRenderer>($"CombatHud.{fieldName}にはTextRendererが必要です。");
    /// <summary>
    /// Playerと別陣営で、Startが終わっている最初の敵を探す。
    /// </summary>
    /// <param name="bound">表示元と戦闘の登録先</param>
    /// <returns>敵。いなければnull</returns>
    private static Character? FindFirstEnemy(CombatHudBindings bound) {

        foreach (Character character in bound.Registry.Characters) {

            if (character.Team != bound.Player.Team && character.IsRuntimeReady) {

                return character;

            }

        }

        return null;

    }

}
