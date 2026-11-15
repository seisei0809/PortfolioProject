namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 対象自身が所有するデバフ一覧。種類ごとの挙動を判定せず、取得・進行・解除と表示の集約を担当する。
/// </summary>
internal sealed class CharacterDebuffs {

    /// <summary>
    /// 付与元ごとに独立した効果を保持する。
    /// </summary>
    private readonly List<CharacterDebuff> _entries = [];

    /// <summary>
    /// 有効な効果が移動を制限しているかを取得する。
    /// </summary>
    internal bool RestrictsMovement => _entries.Any(e => e.IsActive && e.RestrictsMovement);
    /// <summary>
    /// 同じ付与元・種類の効果を取得する。
    /// </summary>
    /// <typeparam name="T">効果の型</typeparam>
    /// <param name="source">付与元</param>
    /// <param name="id">種類ID</param>
    /// <returns>有効な効果。なければnull</returns>
    internal T? Find<T>(object source,
        string id) where T : CharacterDebuff => _entries.OfType<T>().FirstOrDefault(e => e.IsActive && ReferenceEquals(e.Source,
        source) && e.Definition.Id == id);
    /// <summary>
    /// 自身の一覧へ効果の寿命を引き受ける。
    /// </summary>
    /// <typeparam name="T">効果の型</typeparam>
    /// <param name="entry">付与する効果</param>
    /// <returns>同じ効果</returns>
    internal T Add<T>(T entry) where T : CharacterDebuff {

        _entries.Add(entry);
        return entry;

    }
    /// <summary>
    /// この付与元だけを解除し、他の領域やスキルの効果を残す。
    /// </summary>
    /// <param name="source">解除する付与元</param>
    internal void RemoveSource(object source) {

        foreach (CharacterDebuff entry in _entries.Where(e => ReferenceEquals(e.Source, source)).ToArray()) {

            entry.Dispose();
            _entries.Remove(entry);

        }

    }
    /// <summary>
    /// 移動を制限する効果だけを解除し、炎の蓄積などは残す。
    /// </summary>
    internal void RemoveMovementRestrictions() {

        foreach (CharacterDebuff entry in _entries.Where(e => e.RestrictsMovement).ToArray()) {

            entry.Dispose();
            _entries.Remove(entry);

        }

    }
    /// <summary>
    /// 期限を進め、無効な所有権と終了済みの効果を片付ける。
    /// </summary>
    /// <param name="deltaSeconds">対象の行動時間</param>
    internal void Tick(float deltaSeconds) {

        foreach (CharacterDebuff entry in _entries) {

            if (entry.IsActive) {

                entry.Tick(deltaSeconds);

            }

        }
        foreach (CharacterDebuff entry in _entries.Where(e => !e.IsActive).ToArray()) {

            entry.Dispose();
            _entries.Remove(entry);

        }

    }
    /// <summary>
    /// 同じ種類をまとめた表示専用の値を返す。蓄積は有効な付与元の合計。
    /// </summary>
    /// <returns>表示順に並べたデバフ</returns>
    internal IReadOnlyList<DebuffStatus> Snapshot() {

        if (_entries.Count == 0) {

            return Array.Empty<DebuffStatus>();

        }
        return _entries.Where(e => e.IsActive).GroupBy(e => e.Definition.Id).Select(g => new DebuffStatus(g.First().Definition,
            g.Sum(e => e.Stacks))).OrderBy(e => e.Definition.Order).ToArray();

    }
    /// <summary>
    /// 死亡・無効化・再戦・区切りで全効果と所有権を解除する。
    /// </summary>
    internal void Clear() {

        foreach (CharacterDebuff entry in _entries) {

            entry.Dispose();

        }
        _entries.Clear();

    }

}

/// <summary>
/// HUDが読む種類と蓄積数。効果本体の操作口は公開しない。
/// </summary>
/// <param name="Definition">共通の表示定義</param>
/// <param name="Stacks">蓄積数。0は個数表示なし</param>
internal readonly record struct DebuffStatus(DebuffDefinition Definition, int Stacks);
