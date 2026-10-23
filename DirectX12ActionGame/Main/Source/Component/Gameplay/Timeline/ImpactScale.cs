namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Timelineイベントの命中時に、Damage・Hit Stop・怯み秒数・Breakへ掛ける倍率。
/// </summary>
/// <param name = "Damage">Damageへ掛ける倍率</param>
/// <param name = "HitStop">Hit Stopへ掛ける倍率</param>
/// <param name = "Stagger">怯み秒数へ掛ける倍率</param>
/// <param name = "Break">Breakゲージの溜まりへ掛ける倍率</param>
internal readonly record struct ImpactScale(float Damage, float HitStop, float Stagger, float Break = 1.0f);
