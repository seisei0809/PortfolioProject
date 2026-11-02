namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスのHPの段階（区切り）に関する計算を1か所にまとめる。段階数はProfileのphasesの数から求め、HUDとせめぎあいと被弾は同じ値を使う。
/// </summary>
internal sealed class BossHealthStages {

    /// <summary>
    /// 段階の数（Profileのphasesの数）を保持する。
    /// </summary>
    private readonly int _count;
    /// <summary>
    /// 最後の段階で止めるHPを保持する。
    /// </summary>
    private readonly float _finalHealth;
    /// <summary>
    /// 最大HPを読むためのHPを保持する。
    /// </summary>
    private readonly CharacterHealth _health;

    /// <summary>
    /// 段階の数と区切りの値を受け取り、計算用の部品を組み立てる。
    /// </summary>
    /// <param name="stageCount">段階の数（1以上）</param>
    /// <param name="finalHealth">最後の段階で止めるHP</param>
    /// <param name="health">最大HPを読むHP</param>
    internal BossHealthStages(int stageCount, float finalHealth, CharacterHealth health) {

        if (stageCount < 1) {

            throw new ArgumentOutOfRangeException(nameof(stageCount), "ボスには少なくとも一つのHP段階が必要です。");

        }

        _count = stageCount;
        _finalHealth = finalHealth;
        _health = health;

    }
    /// <summary>
    /// 指定の段階が最後の段階かを判定する。
    /// </summary>
    /// <param name="stage">段階の番号（0から始まる）</param>
    /// <returns>最後の段階ならtrue</returns>
    internal bool IsFinal(int stage) => stage >= _count - 1;
    /// <summary>
    /// 段階の数（Profileのphasesの数）を取得する。
    /// </summary>
    internal int Count => _count;
    /// <summary>
    /// 指定の段階の区切りでHPを止める値を求める。最後の段階は設定の値、それ以外は最大HPを段階の数で等分した値。
    /// </summary>
    /// <param name="stage">段階の番号（0から始まる）</param>
    /// <returns>HPを止める値</returns>
    internal float Boundary(int stage) => IsFinal(stage) ? _finalHealth : _health.Maximum * (_count - 1 - stage) / _count;
    /// <summary>
    /// 失敗したせめぎあいで、ボスが回復できるHPの上限を求める。
    /// </summary>
    /// <param name="stage">段階の番号（0から始まる）</param>
    /// <returns>回復の上限となるHP</returns>
    internal float Ceiling(int stage) => _health.Maximum * (_count - stage) / _count;

}
