namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 練習の節目に画面の中央へ大きく出す文字。
/// </summary>
/// <param name="Caption">上に小さく出す見出し</param>
/// <param name="Title">大きく出す文</param>
/// <param name="Clear">練習を終えた知らせか</param>
public readonly record struct TutorialCard(string Caption, string Title, bool Clear);
