using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の塊と同じ向きへ直進する追加の妖精の軌跡を、最後の演出の設定から撃ち出す。束の生成と飛行は共有の妖精の束が担当する。
/// </summary>
internal sealed class OrcFinisherBarrage : IDisposable {

    /// <summary>
    /// 位置と生成元を持つ俳優を保持する。
    /// </summary>
    private readonly OrcFinisherActors _actors;
    /// <summary>
    /// 妖精の束の生成と飛行を保持する。
    /// </summary>
    private readonly FairyBoltStream _stream;

    /// <summary>
    /// 生成と表示の担当を接続する。
    /// </summary>
    /// <param name="actors">演出の俳優</param>
    /// <param name="effect">属性色のParticle JSON</param>
    internal OrcFinisherBarrage(OrcFinisherActors actors, string effect) {

        _actors = actors;
        _stream = new FairyBoltStream(actors.Boss, effect);

    }

    /// <summary>
    /// 命中・中断・終了で追加分のHandleをすべて返す。
    /// </summary>
    public void Dispose() => _stream.Dispose();

    /// <summary>
    /// 球状の群れの発射位置と胸を固定し、平行な軌跡と短い時間差を作る。
    /// </summary>
    /// <param name="launch">妖精の群れの中心</param>
    /// <param name="impact">胸の命中位置</param>
    internal void Launch(Vector3 launch, Vector3 impact) {

        OrcFinishBarrageSettings settings = _actors.Settings.Barrage;
        // 飛行時間は着弾までの時間から、発射の時間差を引いた分にする。
        FairyBoltShape shape = new(settings.Count, settings.Spread, settings.LaunchWindow,
            _actors.Settings.Timing.Flight - settings.LaunchWindow, settings.Scale);
        _stream.Launch(launch, impact, _actors.Side, shape);

    }
    /// <summary>
    /// 発射時刻を過ぎた光を生成し、加速しながら胸へ向けて動かす。
    /// </summary>
    /// <param name="elapsed">放出からの実時間</param>
    internal void Fly(float elapsed) => _stream.Fly(elapsed);

}
