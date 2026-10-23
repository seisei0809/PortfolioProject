using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 登場演出で画面中央に出すボス名。残り秒数の最後の部分で薄くなって消える。
/// </summary>
[SceneComponent("BossBannerHud")]
public sealed class BossBannerHud : BossHudPart {

    /// <summary>
    /// ボス名を表示するTextRendererのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? text = null;
    /// <summary>
    /// 薄くなり始める残り秒数を保持する。
    /// </summary>
    [SerializeField]
    private float fadeSeconds = 0.8f;

    /// <summary>
    /// OnStart時に解決した表示部品をまとめて保持する。
    /// </summary>
    private BannerBound? _bound;

    /// <summary>
    /// 表示部品を解決する。
    /// </summary>
    internal override void OnStart() {

        TextRenderer label = Require<TextRenderer>(text, nameof(text));
        if (fadeSeconds <= 0.0f) {

            throw new InvalidDataException("BossBannerHud.fadeSeconds must be positive.");

        }

        _bound = new BannerBound { Text = label };

    }
    /// <summary>
    /// 名前の表示と透明度を更新する。
    /// </summary>
    /// <param name="status">ボスの表示用の状態</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal override void Refresh(BossStatusSnapshot status, float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        bound.Text.Text = status.BannerRemaining > 0.0f ? status.Name : string.Empty;
        bound.Text.Color = new Vector4(1.0f, 0.9f, 0.6f, Math.Clamp(status.BannerRemaining / fadeSeconds, 0.0f, 1.0f));

    }

    /// <summary>
    /// OnStart時に解決した表示部品をまとめる。
    /// </summary>
    private sealed class BannerBound {

        /// <summary>
        /// 名前を表示する文字の部品を取得する。
        /// </summary>
        internal required TextRenderer Text { get; init; }

    }

}
