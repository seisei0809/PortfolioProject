using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃後の隙や攻撃前の溜めの間、ボスの色を明るく変えて「今がチャンス」だと分かるようにする。
/// </summary>
internal sealed class BossOpeningIndicator {

    /// <summary>
    /// 色を変えるModelを保持する。
    /// </summary>
    private readonly RiggedModelRenderer _renderer;
    /// <summary>
    /// 隙・溜めの間にボスの色へ掛ける倍率を保持する。
    /// </summary>
    private readonly Vector4 _tint;
    /// <summary>
    /// いま隙・溜めの色にしているかを保持する。
    /// </summary>
    private bool _active;

    /// <summary>
    /// 色を変えるModelと倍率で初期化する。
    /// </summary>
    /// <param name="renderer">ボスのModel</param>
    /// <param name="tint">隙・溜めの間にボスの色へ掛ける倍率（RGBA）</param>
    internal BossOpeningIndicator(RiggedModelRenderer renderer, float[] tint) {

        _renderer = renderer;
        _tint = new Vector4(tint[0], tint[1], tint[2], tint[3]);

    }
    /// <summary>
    /// 隙・溜めの始まりと終わりの時だけ、Modelの色を切り替える。
    /// </summary>
    /// <param name="opening">いま隙・溜めの時間窓の中か</param>
    internal void Update(bool opening) {

        if (opening == _active || !_renderer.IsReady) {

            return;

        }

        _active = opening;
        _renderer.SetTintOverride(opening ? _tint : Vector4.One, MaterialBlendMode.Opaque);

    }

}
