namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Spawnerが再生中のEffectを古い順に持ち、上限を超えた時の追い出しと、終わったEffectの解放をまとめて行う。
/// 停止・解放の具体的な手順は、呼び出し側が渡す処理で決める。
/// </summary>
/// <typeparam name = "TEntry">再生中のEffectと追従情報の組</typeparam>
internal sealed class ActiveEffectBook<TEntry> where TEntry : class {

    /// <summary>
    /// 再生中のEffectを古い順に保持する。
    /// </summary>
    private readonly List<TEntry> _entries = [];

    /// <summary>
    /// 再生中のEffectの一覧を、古い順に取得する。
    /// </summary>
    internal IReadOnlyList<TEntry> Entries => _entries;
    /// <summary>
    /// 上限に達している時は、一番古いEffectを止めて解放し、枠を空ける。
    /// </summary>
    /// <param name = "maximum">同時に持てるEffectの上限</param>
    /// <param name = "stopAndDispose">追い出すEffectを止めて解放する処理</param>
    internal void EvictOldestIfFull(int maximum, Action<TEntry> stopAndDispose) {

        if (_entries.Count < maximum) {

            return;

        }

        stopAndDispose(_entries[0]);
        _entries.RemoveAt(0);

    }
    /// <summary>
    /// 再生を始めたEffectを末尾へ加える。
    /// </summary>
    /// <param name = "entry">加える再生中のEffect</param>
    internal void Add(TEntry entry) => _entries.Add(entry);
    /// <summary>
    /// 再生が終わったEffectを後ろから見て解放し、一覧から外す。
    /// </summary>
    /// <param name = "isPlaying">そのEffectがまだ再生中かを返す処理</param>
    /// <param name = "dispose">終わったEffectを解放する処理</param>
    internal void RemoveFinished(Func<TEntry, bool> isPlaying, Action<TEntry> dispose) {

        for (int index = _entries.Count - 1; index >= 0; --index) {

            if (!isPlaying(_entries[index])) {

                dispose(_entries[index]);
                _entries.RemoveAt(index);

            }

        }

    }
    /// <summary>
    /// 全てのEffectを古い順に解放し、一覧を空にする。
    /// </summary>
    /// <param name = "stopAndDispose">Effectを止めて解放する処理</param>
    internal void Clear(Action<TEntry> stopAndDispose) {

        foreach (TEntry entry in _entries) {

            stopAndDispose(entry);

        }

        _entries.Clear();

    }

}
