using System.Numerics;
using Seisei3DActionGame.UI;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 膝つき中のボスの頭の上に、攻撃ボタンの案内の位置を画面座標で求める。画面の外へ出る時は画面の端へ寄せる。
/// </summary>
internal sealed class PhaseBreakPrompt {

    /// <summary>
    /// 画面の端から案内を離しておく余白（UIの基準解像度でのPixel）。
    /// </summary>
    private const float EdgeMargin = 80.0f;
    /// <summary>
    /// <summary>
    /// World位置を画面のPixelへ変換するCameraを保持する。
    /// </summary>
    private readonly Camera _camera;
    /// <summary>
    /// 頭の骨から案内を上へずらす高さ（m）を保持する。
    /// </summary>
    private readonly float _promptHeight;

    /// <summary>
    /// 変換に使うCameraと案内の高さを受け取る。
    /// </summary>

    /// <param name="camera">World位置を画面へ変換するCamera</param>
    /// <param name="promptHeight">頭の骨から案内を上へずらす高さ（m）</param>
    internal PhaseBreakPrompt(Camera camera, float promptHeight) {

        _camera = camera;
        _promptHeight = promptHeight;

    }
    /// <summary>
    /// ボスの頭の上の位置を画面へ投影し、画面の外なら端へ寄せた案内の表示情報を返す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="gamepad">Gamepadの表記を使うか</param>
    /// <returns>案内の中心（UIの基準座標）と入力機器の表示情報</returns>
    internal BossActionPrompt Locate(BossController owner, bool gamepad) {

        Vector3 anchor = ClashGeometry.BossHead(owner) + Vector3.UnitY * _promptHeight;
        float halfWidth = owner.Board.ReferenceWidth * 0.5f - EdgeMargin;
        float halfHeight = owner.Board.ReferenceHeight * 0.5f - EdgeMargin;
        // カメラの後ろへ回った時は、投影できないので画面の下端の中央へ置く。
        if (!_camera.TryWorldToScreen(anchor, out Vector2 screen)) {

            return new BossActionPrompt(new Vector2(0.0f, halfHeight), gamepad);

        }

        // Pixel座標を、画面中央を原点にしたUIの基準解像度の座標へ直し、画面の内側へ収める。
        (uint width, uint height) = owner.ClientSize;
        Vector2 design = new((screen.X - width * 0.5f) * owner.Board.ReferenceWidth / width, (screen.Y - height * 0.5f) * owner.Board.ReferenceHeight / height);
        design.X = Math.Clamp(design.X, -halfWidth, halfWidth);
        design.Y = Math.Clamp(design.Y, -halfHeight, halfHeight);
        return new BossActionPrompt(design, gamepad);

    }

}
