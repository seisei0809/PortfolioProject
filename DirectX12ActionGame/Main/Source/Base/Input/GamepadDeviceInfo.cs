namespace Seisei3DActionGame.Framework;

/// <summary>
/// 刻印に合わせた操作案内を選ぶ機種を表す。
/// </summary>
public enum GamepadLayout {

    Generic,
    Xbox,
    PlayStation,
    Nintendo

}

/// <summary>
/// 接続順と独立した機器名・識別子・配置を保持する。
/// </summary>
/// <param name="Slot">現在の物理Slot</param>
/// <param name="Identity">シリアルまたはデバイスパスの識別子</param>
/// <param name="Name">表示用の機器名</param>
/// <param name="Layout">ボタンの刻印</param>
/// <param name="Connected">現在接続しているか</param>
public sealed record GamepadDeviceInfo(int Slot, string Identity, string Name, GamepadLayout Layout, bool Connected);
