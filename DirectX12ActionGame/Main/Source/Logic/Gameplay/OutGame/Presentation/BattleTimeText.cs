namespace Seisei3DActionGame.Application;

/// <summary>
/// 戦闘時間を選択画面と結果画面で同じ桁へ丸めて表示する。
/// </summary>
internal static class BattleTimeText {

    /// <summary>
    /// 秒数を小数第1位へ丸め、分・秒・小数の文字列へ変える。
    /// </summary>
    /// <param name="seconds">表示する経過秒数</param>
    /// <returns>mm:ss.f形式の文字列</returns>
    internal static string Format(float seconds) {

        TimeSpan time = TimeSpan.FromMilliseconds(Math.Round(seconds * 10.0) * 100);
        return $"{(int)time.TotalMinutes:00}:{time.Seconds:00}.{time.Milliseconds / 100}";

    }

}
