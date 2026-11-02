namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 付与元ごとのデバフ1件。解除時の資源解放を効果自身が担当する。
/// </summary>
internal abstract class CharacterDebuff : IDisposable {

    /// <summary>
    /// 明示的に解除済みかを保持する。
    /// </summary>
    private bool _removed;

    /// <summary>
    /// 同じ種類を付与した領域やスキルを識別する。
    /// </summary>
    internal object Source { get; }
    /// <summary>
    /// 共通の表示定義を取得する。
    /// </summary>
    internal DebuffDefinition Definition { get; }
    /// <summary>
    /// 効果が有効かを取得する。
    /// </summary>
    internal virtual bool IsActive => !_removed;
    /// <summary>
    /// 蓄積数を取得する。0は数を表示しない効果を表す。
    /// </summary>
    internal virtual int Stacks => 0;
    /// <summary>
    /// 自由移動を前提とする行動を制限するかを取得する。
    /// </summary>
    internal virtual bool RestrictsMovement => false;

    /// <summary>
    /// 識別と所有元を固定する。
    /// </summary>
    /// <param name="source">付与元</param>
    /// <param name="definition">表示定義</param>
    protected CharacterDebuff(object source, DebuffDefinition definition) {

        Source = source;
        Definition = definition;

    }

    /// <summary>
    /// 重複呼出しでも自身の資源を一度だけ解放する。
    /// </summary>
    public void Dispose() {

        if (!_removed) {

            _removed = true;
            OnRemoved();

        }

    }

    /// <summary>
    /// 種類固有の解除を行う。
    /// </summary>
    protected virtual void OnRemoved() {

        // 解放する所有権がある効果だけが派生側で解除する。

    }

    /// <summary>
    /// 対象の行動時間で期限を進める。期限がない効果は何もしない。
    /// </summary>
    /// <param name="deltaSeconds">対象の行動時間</param>
    internal virtual void Tick(float deltaSeconds) {

        // 期限を持つ効果だけが派生側で更新する。

    }

}
