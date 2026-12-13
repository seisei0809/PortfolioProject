using System.Numerics;
using Seisei3DActionGame.Debugging;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 命中した床の子として跡を投影し、寿命に合わせて消す。
/// </summary>
[SceneComponent("SurfaceDecalEffect")]
public sealed class SurfaceDecalEffect : Component {

    /// <summary>
    /// 生成元から受け取る素材を保持する。
    /// </summary>
    private Material? material;
    /// <summary>
    /// 投影と寿命の設定を保持する。
    /// </summary>
    private SurfaceDecalSettings? settings;
    /// <summary>
    /// 効果の時計を合わせるCharacterを保持する。
    /// </summary>
    private Character? owner;
    /// <summary>
    /// Nativeへ登録した独立した投影を保持する。
    /// </summary>
    private Decal? decal;
    /// <summary>
    /// 跡を出してからの行動秒数を保持する。
    /// </summary>
    private float elapsed;
    /// <summary>
    /// 発生時の再生速度。Timelineの速度を跡の寿命とフェードにも反映する。
    /// </summary>
    private float playbackSpeed;
    /// <summary>
    /// 床から見た投影姿勢を、軸が直交しない場合も保てる行列として保持する。
    /// </summary>
    private Matrix4x4 local;

    /// <summary>
    /// 寿命または親の破棄で表示が終わったかを取得する。
    /// </summary>
    internal bool Finished { get; private set; }
    /// <summary>
    /// Sceneへ追加する前に表示内容を受け取る。
    /// </summary>
    /// <param name="definition">投影の設定</param>
    /// <param name="source">準備済みの共有素材</param>
    /// <param name="actor">時計を合わせる効果の持ち主</param>
    /// <param name="speed">発生元の再生速度。0なら停止</param>
    /// <param name="localTransform">床から見た投影姿勢</param>
    internal void Configure(SurfaceDecalSettings definition, Material source, Character? actor, float speed, Matrix4x4 localTransform) {

        if (IsRuntimeStarted) {

            throw new InvalidOperationException("床の跡の設定は開始前に行ってください。");

        }
        settings = definition;
        material = source;
        owner = actor;
        playbackSpeed = speed;
        local = localTransform;

    }
    /// <summary>
    /// 準備済み素材から、個別の投影を開始する。
    /// </summary>
    public override void Start() {

        if (material is null || settings is null) {

            throw new InvalidOperationException("床の跡には開始前に素材と寿命を指定してください。");

        }
        decal = new Decal(Core, material) { Opacity = 0, NormalThreshold = 0.5f };

    }
    /// <summary>
    /// 時計を進め、現れ始めと消える直前の不透明度を求める。
    /// </summary>
    /// <param name="deltaSeconds">Sceneの停止と時間倍率を反映した秒数</param>
    public override void Update(float deltaSeconds) {

        if (Finished || decal is null || settings is null || Context.SimulationPaused) {

            return;

        }
        elapsed += deltaSeconds * playbackSpeed * (owner is { IsRuntimeReady: true } ? owner.TimeScale : 1);
        Finished = elapsed >= settings.Lifetime;
        float appear = settings.FadeIn > 0 ? Math.Clamp(elapsed / settings.FadeIn, 0, 1) : 1;
        float fade = settings.FadeOut > 0 ? Math.Clamp((settings.Lifetime - elapsed) / settings.FadeOut, 0, 1) : 1;
        decal.Opacity = appear * fade;
        decal.Visible = !Finished && IsEffectivelyActive;

    }
    /// <summary>
    /// 親の回転・移動を含む姿勢を投影箱へ渡す。
    /// </summary>
    public override void Render() {

        if (decal is null || Finished || GameObject.Parent is not { } ground) {

            return;

        }
        // 相対行列に含まれる斜めの拡縮は、床を合成してWorldへ戻した後で評価する。
        if (!TransformHierarchy.TryApply(local * TransformHierarchy.World(ground), decal.Transform)
            || decal.Transform.Scale.Any(value => value < 0.001f)) {

            Debug.Log($"床の姿勢から投影箱を作れないため、ひび割れの表示を終了しました。床: {ground.Name}");
            Finished = true;
            decal.Visible = false;

        }

    }
    /// <summary>
    /// 親や自身の無効化を投影へ反映する。
    /// </summary>
    /// <param name="active">実効有効状態</param>
    protected override void OnActiveStateChanged(bool active) {

        if (decal is not null) {

            decal.Visible = active && !Finished;

        }

    }
    /// <summary>
    /// 親の破棄や寿命による終了で投影を解放する。
    /// </summary>
    public override void OnDestroy() {

        Finished = true;
        decal?.Dispose();
        decal = null;

    }

}
