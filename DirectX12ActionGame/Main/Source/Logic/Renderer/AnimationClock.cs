namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 実際に評価されているClip内時刻と全長を秒で表す。
/// </summary>
/// <param name="TimeSeconds">Loopの終端で先頭へ戻る現在秒</param>
/// <param name="DurationSeconds">再生速度を掛ける前のClip全長秒</param>
public readonly record struct AnimationClock(double TimeSeconds, double DurationSeconds);
