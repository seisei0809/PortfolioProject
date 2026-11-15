namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 描画同期や終了処理を持たない段階にも使える、経過時間付きの段階の基底。
/// </summary>
internal abstract class SequenceStep : ISequenceStep {

    /// <summary>
    /// この段階へ入ってからの経過秒数。別の段階や中断前の値とは共有しない。
    /// </summary>
    protected float Elapsed;

    /// <summary>
    /// この段階の時計を0へ戻す。
    /// </summary>
    public virtual void Enter() => Elapsed = 0.0f;
    /// <summary>
    /// この段階を進め、終了条件を満たしたかを返す。
    /// </summary>
    /// <param name="deltaSeconds">所有者が選んだ時計の経過秒数</param>
    /// <returns>次の段階へ進めるならtrue</returns>
    public abstract bool Tick(float deltaSeconds);
    /// <summary>
    /// 骨の位置を使わない段階では追加の同期を行わない。
    /// </summary>
    public virtual void Sync() {

    }
    /// <summary>
    /// 終了時に追加の解放を持たない段階の既定処理。
    /// </summary>
    public virtual void Exit() {

    }

}
