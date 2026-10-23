using System.Numerics;
using System.Text;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 敵の状態、Lock-on対象、決着を文字で表示する。プレイヤーの残量バーはPlayerVitalsHudへ分ける。
/// </summary>
[SceneComponent("CombatHud")]
public sealed class CombatHud : Component {

    /// <summary>
    /// PlayerのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? player = null;
    /// <summary>
    /// 決着を受け取るCombatSessionのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? session = null;
    /// <summary>
    /// 敵のHPを表示するTextRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? enemyText = null;
    /// <summary>
    /// Lock-on中に画面中央へ照準を出すTextRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? reticleText = null;
    /// <summary>
    /// 決着を表示するTextRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? resultText = null;
    /// <summary>
    /// 敵に宿っている妖精の数を表示するTextRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? markText = null;
    /// <summary>
    /// 照準を敵の位置へ合わせるために使うCameraのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? camera = null;
    /// <summary>
    /// 敵の狙い位置から見た、宿った数の表示位置の下方向のずれ（UI座標）を保持する。
    /// </summary>
    [SerializeField]
    private float markTextOffset = 40.0f;

    /// <summary>
    /// 練習用の敵のHPを文字で表示するバーの分割数。
    /// </summary>
    private const int BarSegments = 20;
    /// <summary>
    /// Start時に解決したPlayer・文字・カメラをまとめる。
    /// </summary>
    private CombatBound? _bound;
    /// <summary>
    /// 決着を持つCombatSessionを保持する。Sceneに無い場合は結果を表示しない。
    /// </summary>
    private CombatSession? _session;

    /// <summary>
    /// 表示先のTextRendererを解決する。
    /// </summary>
    public override void Start() {

        PlayerStatusPresenter presenter = this.player.RequireComponent<PlayerController>("CombatHud.player must have a PlayerController.").Status;
        _session = session?.GetComponent<CombatSession>();
        TextRenderer enemyLabel = RequireText(enemyText, nameof(enemyText));
        TextRenderer reticleLabel = RequireText(reticleText, nameof(reticleText));
        TextRenderer resultLabel = RequireText(resultText, nameof(resultText));
        TextRenderer markLabel = RequireText(markText, nameof(markText));
        Camera cameraComponent = camera.RequireComponent<Camera>("CombatHud.camera must have a Camera.");
        _bound = new CombatBound {
            Player = presenter,
            Enemy = enemyLabel,
            Reticle = reticleLabel,
            Result = resultLabel,
            Mark = markLabel,
            Camera = cameraComponent,
            ReticleOffset = reticleLabel.Position
        };

    }
    /// <summary>
    /// Characterの移動・攻撃が終わった後の状態を文字へ反映する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        if (!bound.Player.IsRuntimeReady) {

            return;

        }

        // Lock中はその敵、未Lock時は生きている最初の敵を表示する。
        Character? enemy = bound.Player.LockOnTarget?.Character ?? FindFirstEnemy(bound.Player);
        bound.Enemy.Text = enemy is null ? string.Empty : $"敵 {Bar(enemy.HealthCurrent, enemy.HealthMaximum)} {enemy.HealthCurrent:0}\n{enemy.StateName}";
        UpdateReticle(enemy, bound);
        bound.Result.Text = _session?.Result switch {
            CombatResult.Victory => "勝利\nR / Menu で再戦",
            CombatResult.Defeat => "敗北\nR / Menu で再戦",
            _ => string.Empty
        };

    }
    /// <summary>
    /// HPを■と□の目盛りへ変換する。
    /// </summary>
    /// <param name = "current">現在実行中の行動State</param>
    /// <param name = "maximum">表示する最大値</param>
    /// <returns>目盛りの文字列</returns>
    private static string Bar(float current, float maximum) {

        int filled = (int)MathF.Ceiling(Math.Clamp(current / maximum, 0.0f, 1.0f) * BarSegments);
        StringBuilder builder = new(BarSegments);
        builder.Append('■', filled);
        builder.Append('□', BarSegments - filled);
        return builder.ToString();

    }
    /// <summary>
    /// 敵の狙い位置を画面座標へ変換し、照準と宿った数をそこへ置く。画面外や背後なら表示しない。
    /// </summary>
    /// <param name = "enemy">戦闘対象の敵Character</param>
    /// <param name = "bound">Start時に解決した表示部品</param>
    private void UpdateReticle(Character? enemy, CombatBound bound) {

        int marks = enemy is null ? 0 : bound.Player.CountMarks(enemy);
        bool locked = bound.Player.LockOnTarget is not null && ReferenceEquals(bound.Player.LockOnTarget.Character, enemy);
        if (enemy is null || (!locked && marks == 0) || !bound.Camera.TryWorldToScreen(enemy.AimPoint, out Vector2 screen)) {

            bound.Reticle.Text = string.Empty;
            bound.Mark.Text = string.Empty;
            return;

        }

        // Pixel座標を、画面中央を原点にしたUIの基準解像度の座標へ直す。
        (uint width, uint height) = Core.GetClientSize();
        Vector2 design = new((screen.X - width * 0.5f) * UIBoard.ReferenceWidth / width, (screen.Y - height * 0.5f) * UIBoard.ReferenceHeight / height);
        bound.Reticle.Position = design + bound.ReticleOffset;
        bound.Reticle.Text = locked ? "◇" : string.Empty;
        bound.Mark.Position = design + new Vector2(0.0f, markTextOffset);
        bound.Mark.Text = new string ('◆', marks);

    }
    /// <summary>
    /// GameObjectからTextRendererを取得する。
    /// </summary>
    /// <param name = "gameObject">部品またはAssetを配置するGameObject</param>
    /// <param name = "fieldName">検証エラーに表示するJSON Field名</param>
    /// <returns>TextRenderer</returns>
    private static TextRenderer RequireText(GameObject? gameObject, string fieldName) => gameObject.RequireComponent<TextRenderer>($"CombatHud.{fieldName} must have a TextRenderer.");
    /// <summary>
    /// Playerと別陣営で、Startが終わっている最初の敵を探す。
    /// </summary>
    /// <param name = "presenter">Playerの表示窓口</param>
    /// <returns>敵。いなければnull</returns>
    private Character? FindFirstEnemy(PlayerStatusPresenter presenter) {

        foreach (Character character in CombatRegistry.For(Scene).Characters) {

            if (character.Team != presenter.Team && character.IsRuntimeReady) {

                return character;

            }

        }

        return null;

    }

    /// <summary>
    /// Start時に解決した表示部品と照準の位置をまとめる。
    /// </summary>
    private sealed class CombatBound {

        /// <summary>
        /// Playerの表示窓口を取得または設定する。
        /// </summary>
        internal required PlayerStatusPresenter Player { get; init; }
        /// <summary>
        /// 敵の体力を表示するTextRendererを取得または設定する。
        /// </summary>
        internal required TextRenderer Enemy { get; init; }
        /// <summary>
        /// 照準を表示するTextRendererを取得または設定する。
        /// </summary>
        internal required TextRenderer Reticle { get; init; }
        /// <summary>
        /// 勝敗を表示するTextRendererを取得または設定する。
        /// </summary>
        internal required TextRenderer Result { get; init; }
        /// <summary>
        /// 宿った数を表示するTextRendererを取得または設定する。
        /// </summary>
        internal required TextRenderer Mark { get; init; }
        /// <summary>
        /// 画面座標への変換に使うCameraを取得または設定する。
        /// </summary>
        internal required Camera Camera { get; init; }
        /// <summary>
        /// 照準の文字の中心を狙い位置へ合わせるためのずれを取得または設定する。
        /// </summary>
        internal required Vector2 ReticleOffset { get; init; }

    }

}
