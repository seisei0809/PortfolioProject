using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerに限定せずRendererとPure C#の表情補間を接続する薄い部品。
/// </summary>
internal sealed class FaceController {

    /// <summary>
    /// Morphを表示するRendererを保持する。
    /// </summary>
    private readonly RiggedModelRenderer _renderer;
    /// <summary>
    /// 実時間で表情を合成する部品を保持する。
    /// </summary>
    private readonly FacePoseBlender _blender;
    /// <summary>
    /// Morph名を照合する設定を保持する。
    /// </summary>
    private readonly FaceSettings _settings;
    /// <summary>
    /// ModelのMorph名を検証済みかを保持する。
    /// </summary>
    private bool _validated;
    /// <summary>
    /// エラーへ表示する設定元を保持する。
    /// </summary>
    private readonly string _sourceName;

    /// <summary>
    /// Rendererと表情の定義を接続する。
    /// </summary>
    /// <param name = "renderer">PoseまたはAnimationを操作するModel Renderer</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    /// <param name = "sourceName">エラーへ表示する設定元のPath</param>
    internal FaceController(RiggedModelRenderer renderer, FaceSettings settings, string sourceName) {

        _renderer = renderer;
        _settings = settings;
        _sourceName = sourceName;
        _blender = new(settings);

    }
    /// <summary>
    /// イベントの要求を表示用の補間へ渡す。
    /// </summary>
    /// <param name = "request">発生元と優先度を含む表情要求</param>
    internal void OnExpressionRequested(ExpressionRequest request) => _blender.Request(request.Expression);
    /// <summary>
    /// Model準備完了後に名前を検証し、Morph合成を実時間で更新する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Update(float deltaSeconds) {

        if (!_renderer.IsReady) {

            return;

        }

        if (!_validated) {

            _settings.ValidateMorphs(_renderer.GetMorphNames(), _sourceName);
            _validated = true;

        }

        _renderer.SetMorphWeights(_blender.Tick(deltaSeconds));

    }
    /// <summary>
    /// 停止・再戦時にneutralへ戻す。
    /// </summary>
    internal void Reset() {

        _blender.Reset();
        if (_renderer.IsReady) {

            _renderer.SetMorphWeights(_blender.Tick(0));

        }

    }

}

