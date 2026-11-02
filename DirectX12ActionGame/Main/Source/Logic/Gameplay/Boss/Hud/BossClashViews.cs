using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあい中に使う表示部品の一式をまとめる。
/// </summary>
internal sealed class BossClashViews {

    /// <summary>
    /// 中央の攻撃ボタンの表示枠を取得または設定する。
    /// </summary>
    internal required NoteView Button { get; init; }
    /// <summary>
    /// 決めの一撃や最後の放出の案内に使うボタンの表示部品を取得または設定する。
    /// </summary>
    internal required ActionPromptView ActionPrompt { get; init; }
    /// <summary>
    /// ボタンの周りのせめぎあいの円環を取得または設定する。
    /// </summary>
    internal required ClashTugRing Ring { get; init; }
    /// <summary>
    /// 衝撃波の拍ごとに出す白い輪の部品を取得または設定する。
    /// </summary>
    internal required QteButtonFeedback Feedback { get; init; }
    /// <summary>
    /// 押した時の大きさの反応を取得または設定する。
    /// </summary>
    internal required ClashButtonPulse Pulse { get; init; }
    /// <summary>
    /// 白い輪を出した衝撃波の拍の数を取得または設定する。
    /// </summary>
    internal int ShownBeats { get; set; }

}
