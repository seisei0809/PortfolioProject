namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// トラックを作るのに使う物。
/// </summary>
/// <param name="Stage">演出の座標系と基準の求め方</param>
/// <param name="Script">再生する台本</param>
/// <param name="Passed">通過した合図の名前の記録先</param>
internal sealed record CinematicTrackContext(DragonCinematicStage Stage, DragonCinematicScript Script, HashSet<string> Passed);
