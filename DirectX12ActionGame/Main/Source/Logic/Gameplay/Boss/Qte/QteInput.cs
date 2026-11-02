namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいの入力方式。連打などの方式ごとのクラスがこの基底を継承して実装する。
/// 開始前にモデルの初期値を書き、毎Frame入力を読んでモデルを更新する。
/// </summary>
internal abstract class QteInput {

    /// <summary>
    /// 開始前に、モデルへ初期値を書く。
    /// </summary>
    /// <param name="model">せめぎあいの状態</param>
    internal abstract void Prepare(ClashModel model);
    /// <summary>
    /// 方式固有の入力処理を行う。
    /// </summary>
    /// <param name="model">せめぎあいの状態</param>
    /// <param name="input">このFrameに押されたボタン</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal abstract void Update(ClashModel model, ClashInput input, float deltaSeconds);

}
