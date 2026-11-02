using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 命中点から周回位置へ戻る帰りの区間。終点は毎Frameの周回位置なので、Playerが動いても戻る先がずれない。
/// </summary>
internal sealed class ReturnFairyFlightPhase : IFairyFlightPhase {

    /// <summary>
    /// 帰りの曲線の始点を保持する。
    /// </summary>
    private readonly Vector3 _from;
    /// <summary>
    /// 帰りの曲線の制御点を保持する。命中点の先へ置き、通り抜けてから戻る弧にする。
    /// </summary>
    private readonly Vector3 _control;
    /// <summary>
    /// 帰りの所要秒数を保持する。
    /// </summary>
    private readonly float _seconds;

    /// <summary>
    /// 発射を受けられるかを取得する。戻っている途中も受けられる。
    /// </summary>
    public bool IsAvailable => true;

    /// <summary>
    /// 帰りの曲線の始点・制御点・秒数を受け取る。
    /// </summary>
    /// <param name = "from">帰りの曲線の始点</param>
    /// <param name = "control">帰りの曲線の制御点</param>
    /// <param name = "seconds">帰りの所要秒数</param>
    internal ReturnFairyFlightPhase(Vector3 from, Vector3 control, float seconds) {

        _from = from;
        _control = control;
        _seconds = seconds;

    }

    /// <summary>
    /// 帰りの曲線を進め、終わると周回へ戻る。
    /// </summary>
    /// <param name = "body">妖精の位置と区間の切り替えを扱う窓口</param>
    /// <param name = "home">周回位置</param>
    /// <param name = "deltaSeconds">経過秒数（帰りは経過時刻で進める）</param>
    public void Tick(IFairyFlightBody body, Vector3 home, float deltaSeconds) {

        float k = Math.Clamp(body.PhaseElapsed / _seconds, 0.0f, 1.0f);
        // 命中直後は速く、周回位置の手前でゆっくりになるEase Out。
        float eased = EaseCurves.EaseOutQuadratic(k);
        float u = 1.0f - eased;
        body.SetPosition(_from * (u * u) + _control * (2.0f * u * eased) + home * (eased * eased));
        if (k >= 1.0f) {

            body.EnterPhase(HoverFairyFlightPhase.Instance);

        }

    }
    /// <summary>
    /// 取り消す資源がないため何もしない。
    /// </summary>
    public void Cancel() {

    }

}
