using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 台本からトラックを作る手順の登録表。登録した順に作り、再生も同じ順に進める。
/// 新しい種類の項目は、トラックのクラスとここへの1行の登録で追加する。
/// </summary>
internal static class CinematicTrackRegistry {

    /// <summary>
    /// 登録したトラックの作り方を、再生する順に保持する。台本に項目が無ければnullを返す。
    /// </summary>
    private static readonly List<Func<CinematicTrackContext, CinematicTrack?>> s_factories = [

        context => new CinematicTimeWarpTrack(context.Stage.Boss, context.Script),
        context => context.Script.Dragon.Count > 0
            ? new BossPathTrack(context.Stage.Boss, new CinematicPath(context.Stage.ResolvePath(context.Script.Dragon))) : null,
        context => context.Script.Player.Count > 0
            ? new PlayerPathTrack(context.Stage.Player, new CinematicPath(context.Stage.ResolvePath(context.Script.Player))) : null,
        context => context.Stage.Boss.GameObject.GetComponent<RiggedModelRenderer>() is { } model
            ? new BossAnimationTrack(context.Stage.Boss.Animator, model, context.Script) : null,
        context => new CinematicCueTrack<CinematicAnimationCue>(context.Script.PlayerAnimations, cue => cue.Time,
            (cue, time) => context.Stage.Player.PlayCinematicPose(cue, time),
            (cue, time) => context.Stage.Player.PlayCinematicPose(cue, time, seek: true)),
        context => new CinematicCueTrack<CinematicExpressionCue>(context.Script.PlayerExpressions, cue => cue.Time,
            (cue, _) => context.Stage.Player.SetExpressionOverride(cue.Expression.Length > 0 ? cue.Expression : null),
            (cue, _) => context.Stage.Player.SetExpressionOverride(cue.Expression.Length > 0 ? cue.Expression : null)),
        context => new CinematicCueTrack<CinematicScreenCue>(context.Script.ScreenCues, cue => cue.Time,
            (cue, _) => context.Stage.Boss.ScreenEffects?.Play(cue.Effect, context.Stage.Boss.GameObject, cue.Duration > 0.0f ? cue.Duration : null)),
        context => context.Script.Spotlights.Count > 0
            ? new CinematicSpotlightTrack(context.Script.Spotlights, context.Stage.Player.GameObject.GetComponent<CharacterSpotlight>()) : null,
        context => context.Script.Sounds.Count > 0 ? new CinematicSoundTrack(context.Stage, context.Script.Sounds) : null,
        context => new CinematicEffectTrack(context.Stage, context.Script.Effects),
        context => context.Script.Volleys.Count > 0 ? new CinematicVolleyTrack(context.Stage, context.Script.Volleys) : null,
        context => new CinematicCueTrack<CinematicMarker>(context.Script.Markers, marker => marker.Time, (marker, _) => context.Passed.Add(marker.Name)),
        context => context.Script.Shots.Count > 0 && context.Stage.Boss.CameraRig is { } rig ? new CinematicCameraTrack(context.Stage, context.Script.Shots, rig) : null

    ];

    /// <summary>
    /// 台本に項目のあるトラックを、登録した順に作る。
    /// </summary>
    /// <param name="context">トラックを作るのに使う座標系・台本・合図の記録先</param>
    /// <returns>作ったトラックの並び</returns>
    internal static List<CinematicTrack> Create(CinematicTrackContext context) {

        List<CinematicTrack> tracks = new(s_factories.Count);
        foreach (Func<CinematicTrackContext, CinematicTrack?> factory in s_factories) {

            if (factory(context) is { } track) {

                tracks.Add(track);

            }

        }

        return tracks;

    }

}
