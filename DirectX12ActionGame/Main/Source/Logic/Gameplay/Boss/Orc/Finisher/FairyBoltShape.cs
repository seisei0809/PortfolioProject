namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の細い束の形と速さ。群れの本数・広がり・発射の時間差・飛行時間・大きさをまとめて渡す。
/// </summary>
/// <param name="Count">束にする光の数</param>
/// <param name="Spread">群れの中心からの広がりの半径（m）</param>
/// <param name="LaunchWindow">先頭から最後の光までの発射の時間差（秒）</param>
/// <param name="TravelSeconds">1本の光が発射から胸へ届くまでの秒数</param>
/// <param name="Scale">光の表示の大きさ</param>
internal readonly record struct FairyBoltShape(int Count, float Spread, float LaunchWindow, float TravelSeconds, float Scale);
