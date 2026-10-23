namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 連打のせめぎあいで負けた回数を数える。再挑戦をまたいで持ち越し、再戦で0へ戻す。
/// </summary>
internal sealed class ClashFailureTally {

    /// <summary>
    /// 負けた回数を保持する。
    /// </summary>
    private int _count;

    /// <summary>
    /// 負けた回数を取得する。
    /// </summary>
    internal int Count => _count;
    /// <summary>
    /// 負けた回数を1つ増やす。
    /// </summary>
    internal void Record() => ++_count;
    /// <summary>
    /// 負けた回数を0へ戻す。
    /// </summary>
    internal void Reset() => _count = 0;

}
