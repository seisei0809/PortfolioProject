using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 同じ床で使う歩行・踏み切り・接地の共通音をSceneへ設定する。
/// </summary>
[SceneComponent("FootstepSurface")]
public sealed class FootstepSurface : Component {

    /// <summary>
    /// 床材に対応する音の登録名を保持する。
    /// </summary>
    [SerializeField]
    private string cue = "player_step_floor";

    /// <summary>
    /// この床の音の登録名を取得する。
    /// </summary>
    internal string Cue => cue;

}
