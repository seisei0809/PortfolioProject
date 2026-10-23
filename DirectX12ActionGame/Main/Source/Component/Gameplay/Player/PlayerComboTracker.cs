namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 通常と強攻撃の独立した段数、最終段と再開待ちを管理するPure C#部品。
/// </summary>
internal sealed class PlayerComboTracker {

    /// <summary>
    /// 最終段後の通常攻撃の再開待ち秒数（Profileの値）を保持する。
    /// </summary>
    private readonly float _cooldownSeconds;
    /// <summary>
    /// 強攻撃を使ったコンボ終了後の強攻撃の再使用待ち秒数（Profileの値）を保持する。
    /// </summary>
    private readonly float _heavyCooldownSeconds;
    /// <summary>
    /// 次に出す通常攻撃の段を保持する。
    /// </summary>
    private int _normal;
    /// <summary>
    /// 次に出す強攻撃の段を保持する。
    /// </summary>
    private int _heavy;

    /// <summary>
    /// 現在の攻撃がどちらかの最終段かを取得する。
    /// </summary>
    internal bool IsFinal { get; private set; }
    /// <summary>
    /// 次のコンボまでの残り秒数を取得する。
    /// </summary>
    internal float CooldownRemaining { get; private set; }
    /// <summary>
    /// 次の通常攻撃を始められるかを取得する。強攻撃の待ちは別に判定する。
    /// </summary>
    internal bool CanContinue => !IsFinal && CooldownRemaining <= 0.0f;
    /// <summary>
    /// 次の強攻撃までの残り秒数を取得する。通常攻撃と移動中にも進む。
    /// </summary>
    internal float HeavyCooldownRemaining { get; private set; }
    /// <summary>
    /// Profileの再開待ち秒数を受け取り、段数と待ちを初期化する。
    /// </summary>
    /// <param name = "cooldownSeconds">最終段後の通常攻撃の再開待ち秒数</param>
    /// <param name = "heavyCooldownSeconds">強攻撃を使ったコンボ終了後の強攻撃の再使用待ち秒数</param>
    internal PlayerComboTracker(float cooldownSeconds, float heavyCooldownSeconds) {

        _cooldownSeconds = cooldownSeconds;
        _heavyCooldownSeconds = heavyCooldownSeconds;

    }
    /// <summary>
    /// 指定した種類の攻撃を開始できるかを確認する。
    /// </summary>
    /// <param name = "heavy">強攻撃ならtrue</param>
    /// <returns>段数とその種類の再使用待ちが開始を許可する場合はtrue</returns>
    internal bool CanBegin(bool heavy) => CanContinue && (!heavy || HeavyCooldownRemaining <= 0.0f);
    /// <summary>
    /// 指定した種類の次の段を取得し、その種類だけを進める。
    /// </summary>
    /// <param name = "heavy">強攻撃ならtrue</param>
    /// <param name = "count">選択したコンボの段数</param>
    /// <returns>今回再生する段の0始まりIndex</returns>
    internal int Begin(bool heavy, int count) {

        if (!CanBegin(heavy) || count <= 0) {

            throw new InvalidOperationException("The combo cannot begin another attack.");

        }

        int index = Math.Min(heavy ? _heavy : _normal, count - 1);
        if (heavy) {

            _heavy = index + 1;

        }
        else {

            _normal = index + 1;

        }

        IsFinal = index == count - 1;
        return index;

    }
    /// <summary>
    /// コンボを切り、通常の再開待ちと強攻撃専用の再使用待ちを設定する。
    /// </summary>
    internal void Finish() {

        if (IsFinal) {

            CooldownRemaining = _cooldownSeconds;

        }

        // 強攻撃を含むコンボは、途中で移動・回避・スキルへ切り替えても強攻撃だけの待ちを残す。
        // 通常攻撃のコンボが終わっても、進行中の強攻撃の待ちは消さない。
        if (_heavy > 0) {

            HeavyCooldownRemaining = MathF.Max(HeavyCooldownRemaining, _heavyCooldownSeconds);

        }

        _normal = 0;
        _heavy = 0;
        IsFinal = false;

    }
    /// <summary>
    /// 行動時間で待ちを進める。
    /// </summary>
    /// <param name = "deltaSeconds">Hit Stopを除いた経過秒数</param>
    internal void Update(float deltaSeconds) {

        CooldownRemaining = MathF.Max(0.0f, CooldownRemaining - deltaSeconds);
        HeavyCooldownRemaining = MathF.Max(0.0f, HeavyCooldownRemaining - deltaSeconds);

    }
    /// <summary>
    /// 再戦時に段数と待ち時間を消す。
    /// </summary>
    internal void Reset() {

        _normal = 0;
        _heavy = 0;
        IsFinal = false;
        CooldownRemaining = 0.0f;
        HeavyCooldownRemaining = 0.0f;

    }

}
