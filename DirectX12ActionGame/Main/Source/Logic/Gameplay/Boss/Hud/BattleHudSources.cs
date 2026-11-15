using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 共通UI Sceneへ接続する戦闘側の読み取り先をまとめる。
/// </summary>
/// <param name="Player">プレイヤーの表示情報</param>
/// <param name="Enemy">敵の共通表示情報。敵のいないステージではnull</param>
/// <param name="Camera">照準を投影する戦闘カメラ</param>
internal sealed record BattleHudSources(PlayerController Player, IEnemyHudSource? Enemy, Camera Camera) {

    /// <summary>
    /// このUI Sceneへ開始前に接続された読み取り先を取得する。
    /// </summary>
    /// <param name="scene">UIを所有するScene</param>
    /// <returns>戦闘側の参照一式</returns>
    internal static BattleHudSources For(Scene scene) => scene.GetComponents<BattleHudGroup>().Single().Sources;

}
