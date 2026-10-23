using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃範囲の予兆表示を、デバッグ用のキーで切り替える。判定には影響しない。
/// 同じキーをもう一度押すと既定の表示へ戻る。
/// </summary>
internal sealed class BossAreaDebugToggle {

    /// <summary>
    /// 予兆の表示モードを持つ管理を保持する。
    /// </summary>
    private readonly BossAreaTracker _areas;
    /// <summary>
    /// 範囲表示を全て隠すキーを保持する。
    /// </summary>
    private readonly InputAction _hideAreas;
    /// <summary>
    /// 範囲表示を全て出すキーを保持する。
    /// </summary>
    private readonly InputAction _showAllAreas;

    /// <summary>
    /// 表示の管理と2つのキーを受け取る。
    /// </summary>
    /// <param name="areas">予兆の表示モードを持つ管理</param>
    /// <param name="hideAreas">範囲表示を全て隠すキー</param>
    /// <param name="showAllAreas">範囲表示を全て出すキー</param>
    internal BossAreaDebugToggle(BossAreaTracker areas, InputAction hideAreas, InputAction showAllAreas) {

        _areas = areas;
        _hideAreas = hideAreas;
        _showAllAreas = showAllAreas;

    }
    /// <summary>
    /// このFrameに押されたキーを読み、表示モードを切り替える。
    /// </summary>
    internal void Update() {

        if (_hideAreas.WasPressedThisFrame()) {

            _areas.SetMode(_areas.Mode == BossAreaMode.Hidden ? BossAreaMode.Default : BossAreaMode.Hidden);

        }
        else if (_showAllAreas.WasPressedThisFrame()) {

            _areas.SetMode(_areas.Mode == BossAreaMode.All ? BossAreaMode.Default : BossAreaMode.All);

        }

    }

}
