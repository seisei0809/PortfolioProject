namespace Seisei3DActionGame.Application;

/// <summary>
/// ステージの遊び方の種類。出撃先の画面と、記録を残すかを決める。
/// </summary>
internal enum StageKind {

    // ボスと戦い、最短時間とノーダメージを記録する
    Battle,
    // 操作を順に練習する。記録は残さない
    Tutorial

}
