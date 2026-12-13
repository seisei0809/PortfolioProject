using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスのEffekseerの再生・停止・移動を受け持つ窓口。再生の持ち主はこのボスで、位置や向きの追従もここを通す。
/// </summary>
internal sealed class BossEffects {

    /// <summary>
    /// Effekseerの再生口を保持する。Sceneに無い場合はnull。
    /// </summary>
    private readonly EffekseerSpawner? _spawner;
    /// <summary>
    /// Effectの持ち主になるボスを保持する。
    /// </summary>
    private readonly Character _owner;

    /// <summary>
    /// Effekseerの再生口を取得する。Timelineのサービスへ渡すために使う。
    /// </summary>
    internal EffekseerSpawner? Spawner => _spawner;
    /// <summary>
    /// Effekseerの再生口と持ち主を受け取る。
    /// </summary>
    /// <param name="spawner">Effekseerの再生口。無ければnull</param>
    /// <param name="owner">Effectの持ち主になるボス</param>
    internal BossEffects(EffekseerSpawner? spawner, Character owner) {

        _spawner = spawner;
        _owner = owner;

    }
    /// <summary>
    /// ボスの位置から見たEffekseer Effectを再生する。
    /// </summary>
    /// <param name="effect">Effect FileのPack内Path</param>
    /// <param name="position">World位置</param>
    /// <param name="rotationDegrees">Euler角（度）</param>
    /// <param name="scale">拡大率</param>
    /// <param name="lifetime">止めるまでのボスの行動秒数。0なら自然に終わるまで</param>
    /// <param name="attach">ボスの位置と向きへ追従させるか</param>
    /// <param name="speed">所有者の時間倍率へさらに掛ける再生速度</param>
    /// <param name="timeGroup">再生に使う時間グループ。省略時はボスのグループを使う</param>
    /// <returns>再生中のEffect。Effekseerが無い場合はnull</returns>
    internal EffekseerInstance? Spawn(string effect, Vector3 position, Vector3 rotationDegrees = default,
        float scale = 1.0f, float lifetime = 0.0f, bool attach = false,
        float speed = 1.0f, string? timeGroup = null) => _spawner?.Spawn(new EffekseerSpawnRequest {
        Effect = effect,
        Position = position,
        RotationDegrees = rotationDegrees,
        Scale = scale,
        Speed = speed,
        Owner = _owner,
        Attach = attach,
        Lifetime = lifetime,
        TimeGroup = timeGroup
    });
    /// <summary>
    /// 再生中のEffectを止める。すでに終わったEffectは無視する。
    /// </summary>
    /// <param name="instance">Spawnが返したEffect。nullなら何もしない</param>
    internal void Stop(EffekseerInstance? instance) {

        if (instance is not null) {

            _spawner?.Stop(instance);

        }

    }
    /// <summary>
    /// 再生中のEffectの位置と向きを変える。すでに終わったEffectは無視する。
    /// </summary>
    /// <param name="instance">Spawnが返したEffect。nullなら何もしない</param>
    /// <param name="position">新しいWorld位置</param>
    /// <param name="rotationDegrees">新しいEuler角（度）</param>
    internal void Move(EffekseerInstance? instance, Vector3 position, Vector3? rotationDegrees = null) {

        if (instance is not null) {

            _spawner?.Move(instance, position, rotationDegrees);

        }

    }
    /// <summary>
    /// Effectがまだ再生中かを判定する。寿命や上限で解放された後はfalse。
    /// </summary>
    /// <param name="instance">Spawnが返したEffect</param>
    /// <returns>再生中ならtrue</returns>
    internal bool IsActive(EffekseerInstance instance) => _spawner?.IsActive(instance) == true;
    /// <summary>
    /// このボスが出したEffectを全て止める。再戦の初期化で使う。
    /// </summary>
    internal void StopAll() => _spawner?.StopAll();

}
