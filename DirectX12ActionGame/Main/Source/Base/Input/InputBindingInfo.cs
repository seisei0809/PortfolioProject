namespace Seisei3DActionGame.Framework;

/// <summary>
/// 読み取り処理と操作表示が共有する、検証済みBindingの情報を表す。
/// </summary>
/// <param name="Device">入力機器の種類</param>
/// <param name="Path">機器とControlを表すPath</param>
/// <param name="Part">方向入力の合成先</param>
public readonly record struct InputBindingInfo(InputDevice Device, string Path, string Part);
