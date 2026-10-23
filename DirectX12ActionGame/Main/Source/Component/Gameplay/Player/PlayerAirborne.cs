namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 着地まで共有するジャンプ回数と、ジャンプごとの空中コンボ権、足場の状態を管理する。
/// </summary>
internal sealed class PlayerAirborne {

    /// <summary>
    /// 地上からのジャンプで使う回数を表す。
    /// </summary>
    internal const int FirstJumpCount = 1;
    /// <summary>
    /// ジャンプとジャンプの間で使える最大回数（二段ジャンプまで）を表す。
    /// </summary>
    internal const int MaximumJumpCount = 2;

    /// <summary>
    /// 今回の滞空を始めたかを取得する。
    /// </summary>
    public bool Active { get; private set; }
    /// <summary>
    /// 空中攻撃または空中回避の足場が有効かを取得する。
    /// </summary>
    public bool PlatformActive { get; private set; }

    /// <summary>
    /// 今回の滞空で使用したジャンプの段数を取得する。
    /// </summary>
    internal int JumpCount { get; private set; }
    /// <summary>
    /// 現在のジャンプで空中コンボを開始済みかを取得する。ジャンプ（二段目を含む）ごとに1回使える。
    /// </summary>
    internal bool ComboUsed { get; private set; }
    /// <summary>
    /// このジャンプで開始した空中コンボを継続中かを取得する。回避の足場とは別に判定する。
    /// </summary>
    internal bool ComboActive { get; private set; }
    /// <summary>
    /// 現在のジャンプで使った空中回避の回数を取得する。ジャンプ（二段目を含む）ごとに0へ戻る。
    /// </summary>
    internal int AirDodgesUsed { get; private set; }
    /// <summary>
    /// 最後の接地から経過した秒数を取得する。未接地では無限大。
    /// </summary>
    internal float SinceGrounded { get; private set; } = float.PositiveInfinity;
    /// <summary>
    /// 接地の猶予時間を更新する。
    /// </summary>
    /// <param name = "grounded">地面に立っているか</param>
    /// <param name = "deltaSeconds">行動の経過秒数</param>
    internal void ObserveGround(bool grounded, float deltaSeconds) {

        SinceGrounded = grounded ? 0.0f : SinceGrounded + deltaSeconds;

    }
    /// <summary>
    /// 地上または二段目のジャンプを開始する。
    /// </summary>
    /// <param name = "first">地上ジャンプならtrue</param>
    internal void BeginJump(bool first) {

        Active = true;
        JumpCount = first ? FirstJumpCount : MaximumJumpCount;
        // ジャンプごとに空中コンボ権を1つ与える。二段目は一段目で使い切っていても戻る。
        ComboUsed = false;
        ComboActive = false;
        AirDodgesUsed = 0;
        SinceGrounded = float.PositiveInfinity;

    }
    /// <summary>
    /// 飛び出しやコンボ終了後の落下状態を開始する。
    /// </summary>
    internal void BeginFall() {

        Active = true;

    }
    /// <summary>
    /// 空中コンボ権を消費し、足場を有効にする。
    /// </summary>
    /// <returns>初回で足場を作れる場合はtrue</returns>
    internal bool TryBeginCombo() {

        if (!Active || ComboUsed) {

            return false;

        }

        ComboUsed = true;
        ComboActive = true;
        PlatformActive = true;
        return true;

    }
    /// <summary>
    /// 空中回避をあと1回使えるかを、状態を変えずに確認する。回数の判定はここだけに置く。
    /// </summary>
    /// <param name = "limit">1回のジャンプで使える空中回避の回数</param>
    /// <returns>空中にいて回数が残っている場合はtrue</returns>
    internal bool CanDodge(int limit) => Active && AirDodgesUsed < limit;
    /// <summary>
    /// 空中回避を1回使えるかを確認して、使えるなら数えて足場を有効にする。ジャンプ（二段目を含む）ごとに回数が戻る。
    /// </summary>
    /// <param name = "limit">1回のジャンプで使える空中回避の回数</param>
    /// <returns>使えて数えた場合はtrue</returns>
    internal bool TryBeginDodge(int limit) {

        if (!CanDodge(limit)) {

            return false;

        }

        AirDodgesUsed++;
        // 回避でコンボを中断しても使用権は戻さず、回避の足場から使い直すことを防ぐ。
        ComboActive = false;
        PlatformActive = true;
        return true;

    }
    /// <summary>
    /// 足場を終える。ジャンプ回数と、そのジャンプで消費したコンボ権は次のジャンプか着地まで残す。
    /// </summary>
    internal void EndPlatform() {

        PlatformActive = false;
        ComboActive = false;

    }
    /// <summary>
    /// 着地または再戦で滞空中の使用履歴を消す。
    /// </summary>
    internal void Reset() {

        Active = false;
        JumpCount = 0;
        ComboUsed = false;
        ComboActive = false;
        AirDodgesUsed = 0;
        PlatformActive = false;
        SinceGrounded = float.PositiveInfinity;

    }

}
