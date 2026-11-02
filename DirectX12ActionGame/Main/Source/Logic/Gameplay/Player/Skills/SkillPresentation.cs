using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 所有者ごとのスキル表示とイベント配信を接続し、単発Particleへ攻撃元を付けて生成する。
/// </summary>
internal sealed class SkillPresentation {

    /// <summary>
    /// 再生するイベントの配信先を保持する。
    /// </summary>
    private readonly TimelineEventDispatcher _events;
    /// <summary>
    /// 発生させた演出の所有者を保持する。
    /// </summary>
    private readonly Character _source;

    /// <summary>
    /// 生成済みのスキル表示を用途名から取得する窓口を保持する。
    /// </summary>
    internal SkillVisualResolver Visuals { get; }
    /// <summary>
    /// 単発Particleの生成先を取得する。
    /// </summary>
    internal EffectSpawner? Effects { get; }
    /// <summary>
    /// 既存の追従オーラが使用する再生先を取得する。
    /// </summary>
    internal EffekseerSpawner? Effekseer { get; }

    /// <summary>
    /// 構築側で解決した表示と配信の送り先を固定する。
    /// </summary>
    /// <param name="source">演出の所有者</param>
    /// <param name="events">イベントの配信先</param>
    /// <param name="visuals">所有者の表示プールの解決口</param>
    /// <param name="effects">Particleの生成先。Sceneに無ければnull</param>
    /// <param name="effekseer">既存オーラの再生先。Sceneに無ければnull</param>
    internal SkillPresentation(Character source, TimelineEventDispatcher events, SkillVisualResolver visuals,
        EffectSpawner? effects, EffekseerSpawner? effekseer) {

        _source = source;
        _events = events;
        Visuals = visuals;
        Effects = effects;
        Effekseer = effekseer;

    }
    /// <summary>
    /// 固定済みのイベント情報を共通の配信先へ渡す。
    /// </summary>
    /// <param name="request">所有者以外の対象・時刻・倍率</param>
    internal void Dispatch(TimelineDispatch request) => _events.Dispatch(request);
    /// <summary>
    /// 所有者を付けて、元の倍率で単発Particleを生成する。
    /// </summary>
    /// <param name="effect">Particle設定のPath</param>
    /// <param name="position">発生位置</param>
    internal void SpawnEffect(string effect, Vector3 position) => Effects?.Spawn(effect: effect,
        position: position, scale: 1.0f, timeScale: 1.0f, owner: _source);

}
