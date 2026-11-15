using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// フィニッシャーが借りた妖精1体の飛行と、終了時に戻す表示を保持する。
/// </summary>
/// <param name="Control">演出中の飛行の所有権</param>
/// <param name="Start">取得時の位置</param>
/// <param name="Emitter">同じ個体の描画担当</param>
/// <param name="OriginalEffect">戻すParticleのPath</param>
internal sealed record DragonFinisherCompanion(FairyCinematicFlight Control, Vector3 Start,
    ParticleEmitter? Emitter, string? OriginalEffect);
