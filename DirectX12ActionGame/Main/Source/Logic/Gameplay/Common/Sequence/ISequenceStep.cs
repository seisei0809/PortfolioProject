namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 行動や演出の一段階。開始・更新・描画同期・終了を同じ順序で受け取る。
/// </summary>
internal interface ISequenceStep {

    /// <summary>
    /// この段階だけが使う表示と実行データを初期化する。
    /// </summary>
    void Enter();
    /// <summary>
    /// 所有者から渡された時計で進め、次の段階へ進めるかを返す。
    /// </summary>
    /// <param name="deltaSeconds">所有者が選んだ時計の経過秒数</param>
    /// <returns>この段階を終えてよいならtrue</returns>
    bool Tick(float deltaSeconds);
    /// <summary>
    /// Nativeアニメーション評価後の骨の位置へ表示を合わせる。
    /// </summary>
    void Sync();
    /// <summary>
    /// この段階の表示や入力の所有を解放する。中断時にも呼ばれる。
    /// </summary>
    void Exit();

}
