using System.Numerics;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// タイトルの待機姿勢と風景だけのカット列を、既存モデルで描画する。
/// </summary>
[SceneComponent("BattlePreviewDirector")]
public sealed class BattlePreviewDirector : Component {

    /// <summary>
    /// 表示するプレイヤーを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? player = null;
    /// <summary>
    /// 背景から隠すボスを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? boss = null;
    /// <summary>
    /// 構図を反映するカメラを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? camera = null;

    /// <summary>
    /// 設定済みのカット列を保持する。
    /// </summary>
    private Dictionary<string, PreviewSequence> sequences = [];
    /// <summary>
    /// 現在のカット列を保持する。
    /// </summary>
    private PreviewSequence? sequence;
    /// <summary>
    /// カメラへの書込先を保持する。
    /// </summary>
    private Camera? view;
    /// <summary>
    /// プレイヤーの既存Clipを再生するRendererを保持する。
    /// </summary>
    private RiggedModelRenderer? hero;
    /// <summary>
    /// 戦闘と同じ表情設定で、タイトルのまばたきを更新する担当を保持する。
    /// </summary>
    private FaceController? face;
    /// <summary>
    /// 非表示にするボスのRendererを保持する。
    /// </summary>
    private RiggedModelRenderer? enemy;
    /// <summary>
    /// 現在のカット番号を保持する。
    /// </summary>
    private int shotIndex;
    /// <summary>
    /// 現在のカットの経過秒数を保持する。
    /// </summary>
    private float elapsed;
    /// <summary>
    /// 準備できたモデルへ表示条件を反映したかを保持する。
    /// </summary>
    private bool applied;

    /// <summary>
    /// 既存モデルとデータのカット列を解決する。
    /// </summary>
    public override void Start() {

        hero = player.RequireComponent<RiggedModelRenderer>("背景表示のプレイヤーモデルがありません。");
        enemy = boss.RequireComponent<RiggedModelRenderer>("背景表示のボスモデルがありません。");
        view = camera.RequireComponent<Camera>("背景用のカメラがありません。");
        string profilePath = FrontEndCatalog.Load(Assets).PlayerProfile;
        face = new FaceController(hero, PlayerProfile.Load(Assets, profilePath).Face, profilePath);
        sequences = PreviewSequence.Load(Assets);
        SetSequence("title");

    }
    /// <summary>
    /// 画面で使うカット列を先頭から開始し、未設定の場合は人物と再生を隠す。
    /// </summary>
    /// <param name="id">設定データの識別子</param>
    internal void SetSequence(string id) {

        sequence = string.IsNullOrWhiteSpace(id) ? null : sequences.GetValueOrDefault(id);
        foreach (PreviewVariant variant in Scene.GetComponents<PreviewVariant>()) {

            variant.Show(sequence?.Variant ?? string.Empty);

        }
        shotIndex = 0;
        elapsed = 0;
        applied = false;

    }
    /// <summary>
    /// カットを繰り返し、人物の表示と視点を同期する。
    /// </summary>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (sequence is null) {

            if (hero is not null) {

                hero.Enabled = false;

            }
            if (enemy is not null) {

                enemy.Enabled = false;

            }
            return;

        }
        if (hero is not { IsReady: true } || enemy is not { IsReady: true } || view is null) {

            return;

        }
        if (!applied) {

            hero.Enabled = sequence.ShowPlayer;
            enemy.Enabled = false;
            if (sequence.ShowPlayer) {

                hero.PlayAnimation(new AnimationPlayback { Clip = "Idle", Loop = true });
                face?.Reset();

            }
            applied = true;

        }
        if (sequence.ShowPlayer) {

            face?.Update(deltaSeconds);

        }
        elapsed += deltaSeconds;
        while (elapsed >= sequence.Shots[shotIndex].Seconds) {

            elapsed -= sequence.Shots[shotIndex].Seconds;
            shotIndex = (shotIndex + 1) % sequence.Shots.Count;

        }
        PreviewShot shot = sequence.Shots[shotIndex];
        float phase = Math.Clamp(elapsed / shot.Seconds, 0, 1);
        float eased = GameMath.SmoothStep(phase);
        Vector3 eye = Vector3.Lerp(Vector(shot.EyeStart), Vector(shot.EyeEnd), eased);
        Vector3 look = Vector3.Lerp(Vector(shot.LookStart), Vector(shot.LookEnd), eased);
        view.SetView(eye, look, shot.Fov, deltaSeconds);

    }
    /// <summary>
    /// 検証済みの配列を位置へ変換する。
    /// </summary>
    /// <param name="value">有限値3つの配列</param>
    /// <returns>World位置</returns>
    private static Vector3 Vector(float[] value) => new(value[0], value[1], value[2]);

}
