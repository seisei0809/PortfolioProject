using System.Numerics;
using System.Text;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 戦闘中のHP、Lock-on対象、決着を文字で表示する。表示内容の計算だけを行い、描画はTextRendererへ任せる。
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
    /// PlayerのHPを表示するTextRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? playerText = null;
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

    // HPバーの目盛りの数。
    /// <summary>
    /// HPとスタミナの表示バーを分割する数。
    /// </summary>
    private const int BarSegments = 20;
    /// <summary>
    /// Playerを保持する。
    /// </summary>
    private PlayerStatusPresenter? _player;
    /// <summary>
    /// 決着を持つCombatSessionを保持する。
    /// </summary>
    private CombatSession? _session;
    /// <summary>
    /// PlayerのHP表示を保持する。
    /// </summary>
    private TextRenderer? _playerText;
    /// <summary>
    /// 敵のHP表示を保持する。
    /// </summary>
    private TextRenderer? _enemyText;
    /// <summary>
    /// 照準表示を保持する。
    /// </summary>
    private TextRenderer? _reticleText;
    /// <summary>
    /// 決着表示を保持する。
    /// </summary>
    private TextRenderer? _resultText;
    /// <summary>
    /// 宿った数の表示先を保持する。
    /// </summary>
    private TextRenderer? _markText;
    /// <summary>
    /// 照準の位置計算に使うCameraを保持する。
    /// </summary>
    private Camera? _camera;
    /// <summary>
    /// Sceneで指定された照準の位置を保持する。文字の中心を狙い位置へ合わせるためのずれとして使う。
    /// </summary>
    private Vector2 _reticleOffset;

    /// <summary>
    /// 表示先のTextRendererを解決する。
    /// </summary>
    public override void Start() {

        _player = player?.GetComponent<PlayerController>()?.Status ?? throw new InvalidDataException("CombatHud.player must have a PlayerController.");
        _session = session?.GetComponent<CombatSession>();
        _playerText = RequireText(playerText, nameof(playerText));
        _enemyText = RequireText(enemyText, nameof(enemyText));
        _reticleText = RequireText(reticleText, nameof(reticleText));
        _resultText = RequireText(resultText, nameof(resultText));
        _markText = RequireText(markText, nameof(markText));
        _camera = camera?.GetComponent<Camera>() ?? throw new InvalidDataException("CombatHud.camera must have a Camera.");
        _reticleOffset = _reticleText.Position;

    }
    /// <summary>
    /// Characterの移動・攻撃が終わった後の状態を文字へ反映する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (!_player!.IsRuntimeReady) {

            return;

        }

        PlayerStatusSnapshot status = _player.Snapshot;
        string justDodge = status.JustDodgeRemaining > 0.0f ? "  JUST DODGE" : string.Empty;
        // 通常攻撃や移動は可能なまま、強攻撃だけが再使用待ちであることを表示する。
        string heavyWait = status.HeavyCooldownRemaining > 0.0f ? $"  強再開 {status.HeavyCooldownRemaining:0.0}秒" : string.Empty;
        _playerText!.Text = $"体力 {Bar(status.HealthCurrent, status.HealthMaximum)} {status.HealthCurrent:0}\n" + $"スタミナ {Bar(status.StaminaCurrent, status.StaminaMaximum)}\n" + $"属性 {status.ElementName}  スキル {status.SkillStatus}\n" + $"{status.StateName}{justDodge}{heavyWait}";
        // Lock中はその敵、未Lock時は生きている最初の敵を表示する。
        Character? enemy = _player.LockOnTarget?.Character ?? FindFirstEnemy();
        _enemyText!.Text = enemy is null ? string.Empty : $"敵 {Bar(enemy.HealthCurrent, enemy.HealthMaximum)} {enemy.HealthCurrent:0}\n{enemy.StateName}{(_session?.EnemyInvincible == true ? "  無敵" : string.Empty)}";
        UpdateReticle(enemy);
        _resultText!.Text = _session?.Result switch {

            CombatResult.Victory => "勝利\nR / Menu で再戦",
            CombatResult.Defeat => "敗北\nR / Menu で再戦",
            _ => string.Empty

        };

    }

    /// <summary>
    /// HPを■と□の目盛りへ変換する。
    /// </summary>
    /// <param name = "current">現在実行中の行動State</param>
    /// <param name = "maximum">最大溜めとして実行するか</param>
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
    private void UpdateReticle(Character? enemy) {

        int marks = enemy is null ? 0 : _player!.CountMarks(enemy);
        bool locked = _player!.LockOnTarget is not null && ReferenceEquals(_player.LockOnTarget.Character, enemy);
        if (enemy is null || (!locked && marks == 0) || !_camera!.TryWorldToScreen(enemy.AimPoint, out Vector2 screen)) {

            _reticleText!.Text = string.Empty;
            _markText!.Text = string.Empty;
            return;

        }

        // Pixel座標を、画面中央を原点にしたUIの基準解像度の座標へ直す。
        (uint width, uint height) = Core.GetClientSize();
        Vector2 design = new((screen.X - width * 0.5f) * UIBoard.ReferenceWidth / width, (screen.Y - height * 0.5f) * UIBoard.ReferenceHeight / height);
        _reticleText!.Position = design + _reticleOffset;
        _reticleText.Text = locked ? "◇" : string.Empty;
        _markText!.Position = design + new Vector2(0.0f, markTextOffset);
        _markText.Text = new string ('◆', marks);

    }
    /// <summary>
    /// GameObjectからTextRendererを取得する。
    /// </summary>
    /// <param name = "gameObject">部品またはAssetを配置するGameObject</param>
    /// <param name = "fieldName">検証エラーに表示するJSON Field名</param>
    /// <returns>TextRenderer</returns>
    private static TextRenderer RequireText(GameObject? gameObject, string fieldName) => gameObject?.GetComponent<TextRenderer>() ?? throw new InvalidDataException($"CombatHud.{fieldName} must have a TextRenderer.");
    /// <summary>
    /// Playerと別陣営で、Startが終わっている最初の敵を探す。
    /// </summary>
    /// <returns>敵。いなければnull</returns>
    private Character? FindFirstEnemy() {

        foreach (Character character in CombatRegistry.For(Scene).Characters) {

            if (character.Team != _player!.Team && character.IsRuntimeReady) {

                return character;

            }

        }

        return null;

    }

}
