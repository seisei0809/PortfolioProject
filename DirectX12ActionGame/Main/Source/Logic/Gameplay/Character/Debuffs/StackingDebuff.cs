namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 対象に保存する上限付きの蓄積。炎の個数もこの値だけを参照する。
/// </summary>
internal sealed class StackingDebuff : CharacterDebuff {

    /// <summary>
    /// 蓄積の上限を保持する。
    /// </summary>
    private readonly int _maximum;
    /// <summary>
    /// 現在の蓄積数を保持する。
    /// </summary>
    private int _stacks;

    /// <summary>
    /// 有効な蓄積数を取得する。
    /// </summary>
    internal override int Stacks => IsActive ? _stacks : 0;
    /// <summary>
    /// 付与元と上限を保持する。
    /// </summary>
    /// <param name="source">付与元</param>
    /// <param name="definition">表示定義</param>
    /// <param name="maximum">上限</param>
    internal StackingDebuff(object source, DebuffDefinition definition, int maximum) : base(source, definition) {

        _maximum = maximum > 0 ? maximum : throw new ArgumentOutOfRangeException(nameof(maximum), "指定された値が許容範囲外です。");

    }
    /// <summary>
    /// 上限を超えずに蓄積する。
    /// </summary>
    /// <param name="count">加算する数</param>
    internal void Add(int count) {

        if (IsActive && count > 0) {

            _stacks = (int)Math.Min(_maximum, (long)_stacks + count);

        }

    }

}

