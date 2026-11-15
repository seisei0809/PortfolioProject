using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 行動に所有される音の残り秒数と開始位置を保持する。
/// </summary>
internal sealed class TimedSoundPlayback {

    /// <summary>
    /// 音の登録名を取得する。
    /// </summary>
    internal string Cue { get; }
    /// <summary>
    /// 固定した発音地点を取得する。nullならキャラクターへ追従する。
    /// </summary>
    internal Vector3? Position { get; }
    /// <summary>
    /// 止めるまでの行動秒数を取得または設定する。
    /// </summary>
    internal float Remaining { get; set; }

    /// <summary>
    /// 音の寿命と固定位置を保持する。
    /// </summary>
    /// <param name="cue">音の登録名</param>
    /// <param name="seconds">再生する行動秒数</param>
    /// <param name="position">固定位置。nullなら追従</param>
    internal TimedSoundPlayback(string cue, float seconds, Vector3? position) {

        Cue = cue;
        Remaining = seconds;
        Position = position;

    }

}
