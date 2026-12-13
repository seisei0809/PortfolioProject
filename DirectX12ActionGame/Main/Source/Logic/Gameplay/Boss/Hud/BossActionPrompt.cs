using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// タイミング判定を持たない単発ボタンの表示情報を保持する。
/// </summary>
/// <param name="Offset">画面中央からの基準Pixel位置</param>
/// <param name="Gamepad">接続中のGamepad表記を使うか</param>
/// <param name="Label">表示する操作の表記。nullなら通常攻撃の表記</param>
internal readonly record struct BossActionPrompt(Vector2 Offset, bool Gamepad, string? Label = null);
