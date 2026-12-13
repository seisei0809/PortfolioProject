using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 形態ごとに別のActorへ交代するボスの共通HUDの表示元。並べた候補のうち、表示中で準備の済んだ最初の敵の状態を渡す。
/// BattleHudSceneのenemyへこの部品のGameObjectを指定する。
/// </summary>
[SceneComponent("BossHudRelay")]
public sealed class BossHudRelay : Component, IEnemyHudSource {

    /// <summary>
    /// 表示元の候補を、先に戦う順に保持する。各GameObjectには敵HUDの参照元が必要。
    /// </summary>
    [SerializeField]
    private GameObject[] sources = [];

    /// <summary>
    /// 解決した候補を保持する。
    /// </summary>
    private IEnemyHudSource[] _sources = [];
    /// <summary>
    /// 候補の持ち主のGameObjectを、候補と同じ順で保持する。
    /// </summary>
    private GameObject[] _owners = [];

    /// <summary>
    /// 表示中の候補が準備済みかを取得する。
    /// </summary>
    bool IEnemyHudSource.IsHudReady => Current is { IsHudReady: true };
    /// <summary>
    /// 最初の候補のHPの段階数を取得する。交代後の段階数はGetHudStatusのStageCountで伝わる。
    /// </summary>
    int IEnemyHudSource.HealthStageCount => _sources.Length > 0 ? _sources[0].HealthStageCount : 1;
    /// <summary>
    /// 表示中の候補が演出中か、交代の途中で表示中の候補が無いかを取得する。
    /// </summary>
    bool IEnemyHudSource.Cinematic => Current?.Cinematic ?? true;

    /// <summary>
    /// 表示中で準備の済んだ最初の候補を取得する。無ければnull。
    /// </summary>
    private IEnemyHudSource? Current {

        get {

            for (int index = 0; index < _sources.Length; ++index) {

                if (_owners[index].ActiveInHierarchy && _sources[index].IsHudReady) {

                    return _sources[index];

                }

            }

            return null;

        }

    }

    /// <summary>
    /// 候補のGameObjectから敵HUDの参照元を解決する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Require(sources.Length > 0, "BossHudRelay.sources", "表示元の敵を1つ以上指定してください。");
        _owners = sources;
        _sources = sources.Select(source => source.Components.OfType<IEnemyHudSource>().SingleOrDefault()
            ?? throw new InvalidDataException($"BossHudRelay.sourcesの{source.Name}には敵HUDの参照元が必要です。")).ToArray();

    }

    /// <summary>
    /// 表示中の候補の状態を返す。交代の途中は最初の候補の状態を返す。
    /// </summary>
    /// <returns>敵の表示用の状態</returns>
    BossStatusSnapshot IEnemyHudSource.GetHudStatus() => (Current ?? _sources[0]).GetHudStatus();

}
