using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 飛行区間と軌跡が妖精の位置・所有者の状態・区間の切り替えへ触るための狭い窓口。
/// </summary>
internal interface IFairyFlightBody {

    /// <summary>
    /// 現在の妖精のWorld位置を取得する。
    /// </summary>
    Vector3 Position { get; }
    /// <summary>
    /// 現在の飛行区間の経過秒数を取得する。
    /// </summary>
    float PhaseElapsed { get; }
    /// <summary>
    /// 命中点を通り抜ける距離を取得する。
    /// </summary>
    float PassDistance { get; }
    /// <summary>
    /// 命中点から周回位置へ戻る秒数を取得する。
    /// </summary>
    float ReturnSeconds { get; }
    /// <summary>
    /// 所有者の攻撃の基準点を取得する。
    /// </summary>
    Vector3 OwnerAimPoint { get; }
    /// <summary>
    /// 所有者の正面の向きを取得する。
    /// </summary>
    Vector3 OwnerForward { get; }
    /// <summary>
    /// 所有者の体の半径を取得する。
    /// </summary>
    float OwnerBodyRadius { get; }

    /// <summary>
    /// 妖精のWorld位置を設定する。
    /// </summary>
    /// <param name = "position">有限のWorld位置</param>
    void SetPosition(Vector3 position);
    /// <summary>
    /// 周回位置へなめらかに近づける。
    /// </summary>
    /// <param name = "home">周回位置</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    void Follow(Vector3 home, float deltaSeconds);
    /// <summary>
    /// 飛行区間を切り替え、経過秒数を0へ戻す。
    /// </summary>
    /// <param name = "phase">次に開始する飛行区間</param>
    void EnterPhase(IFairyFlightPhase phase);
    /// <summary>
    /// 待ちの後に、軌跡の発射区間へ入り発射のEffect Flagを送る。
    /// </summary>
    /// <param name = "flight">発射する1体分の軌跡</param>
    void BeginFlight(IFairyFlight flight);
    /// <summary>
    /// 到着時のEffect Flagを送る。
    /// </summary>
    void SendArriveFlag();

}
