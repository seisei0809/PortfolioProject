using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴン戦の台本を時刻に沿って進め、台本の項目ごとのトラックへ区間を渡す。終了時に各トラックの一時的な変更を戻す。
/// </summary>
internal sealed class DragonCinematicPlayer : IDisposable {

    /// <summary>
    /// 演出のボスを保持する。
    /// </summary>
    private readonly BossController _boss;
    /// <summary>
    /// 台本を保持する。
    /// </summary>
    private readonly DragonCinematicScript _script;
    /// <summary>
    /// このFrameに通過した合図の名前を保持する。
    /// </summary>
    private readonly HashSet<string> _passed = [];
    /// <summary>
    /// 再生する順のトラックを保持する。Beginまでは空。
    /// </summary>
    private List<CinematicTrack> _tracks = [];
    /// <summary>
    /// プレイヤーの経路のトラックを保持する。経路が無ければnull。
    /// </summary>
    private PlayerPathTrack? _playerPath;
    /// <summary>
    /// カメラのトラックを保持する。ショットが無ければnull。
    /// </summary>
    private CinematicCameraTrack? _camera;
    /// <summary>
    /// 開始したかを保持する。
    /// </summary>
    private bool _started;
    /// <summary>
    /// 終えたかを保持する。
    /// </summary>
    private bool _disposed;

    /// <summary>
    /// 演出の開始からの秒数を取得する。
    /// </summary>
    internal float Time { get; private set; }
    /// <summary>
    /// 最後まで再生したかを取得する。
    /// </summary>
    internal bool Finished => Time >= _script.Duration;
    /// <summary>
    /// プレイヤーの経路の最後の点へ置き終え、位置の上書きをやめたかを取得する。
    /// </summary>
    internal bool PlayerPathEnded => _playerPath?.Ended ?? false;
    /// <summary>
    /// 台本を取得する。
    /// </summary>
    internal DragonCinematicScript Script => _script;
    /// <summary>
    /// 撮影しているカメラを取得する。ショットが無い時はnull。
    /// </summary>
    internal CinematicShotCamera? Camera => _camera?.Camera;

    /// <summary>
    /// ボスと台本を受け取る。再生はBeginで始める。
    /// </summary>
    /// <param name="boss">演出のボス</param>
    /// <param name="script">再生する台本</param>
    internal DragonCinematicPlayer(BossController boss, DragonCinematicScript script) {

        _boss = boss;
        _script = script;

    }
    /// <summary>
    /// 各トラックの一時的な変更（エフェクト・カメラ・時間の速さ・体の傾き）を戻す。2回目以降は何もしない。
    /// </summary>
    public void Dispose() {

        if (_disposed) {

            return;

        }

        _disposed = true;
        // 作った順の逆に戻す。各トラックの戻す物は互いに独立している。
        for (int index = _tracks.Count - 1; index >= 0; --index) {

            _tracks[index].Stop();

        }

        _tracks.Clear();

    }
    /// <summary>
    /// 座標系を決めて台本のトラックを作り、再生を始める。
    /// </summary>
    /// <param name="frameForward">座標系の正面。nullならプレイヤーからドラゴンへの水平の向き</param>
    /// <param name="frameOrigin">座標系の原点。nullなら開始時のプレイヤーの足元</param>
    internal void Begin(Vector3? frameForward = null, Vector3? frameOrigin = null) {

        DragonCinematicStage stage = new(_boss, frameForward, frameOrigin);
        _tracks = CinematicTrackRegistry.Create(new CinematicTrackContext(stage, _script, _passed));
        _playerPath = _tracks.OfType<PlayerPathTrack>().FirstOrDefault();
        _camera = _tracks.OfType<CinematicCameraTrack>().FirstOrDefault();
        _started = true;
        Advance(-1.0f, 0.0f);

    }
    /// <summary>
    /// 時刻を進め、各トラックへ区間を渡す。
    /// </summary>
    /// <param name="deltaSeconds">Sceneの時間の速さを反映した経過秒数</param>
    /// <param name="stopAt">入力待ちなどで止める台本時刻。nullなら最後まで進める</param>
    internal void Tick(float deltaSeconds, float? stopAt = null) {

        if (!_started || _disposed) {

            return;

        }

        float before = Time;
        Time = Math.Min(Time + deltaSeconds, Math.Min(stopAt ?? _script.Duration, _script.Duration));
        Advance(before, Time);

    }
    /// <summary>
    /// 前のTickで指定した名前の合図を通過したかを返す。
    /// </summary>
    /// <param name="name">合図の名前</param>
    /// <returns>通過したならtrue</returns>
    internal bool Passed(string name) => _passed.Contains(name);
    /// <summary>
    /// 属性のIDを、エフェクトのファイル名の部分（先頭を大文字）にする。
    /// </summary>
    /// <param name="element">属性のID</param>
    /// <returns>ファイル名の部分</returns>
    internal static string ElementName(string element) => element.Length == 0 ? element : char.ToUpperInvariant(element[0]) + element[1..];

    /// <summary>
    /// 区間（from、to]を、登録した順にすべてのトラックへ渡す。
    /// </summary>
    /// <param name="from">前の時刻（この時刻ちょうどは含まない）</param>
    /// <param name="to">今の時刻</param>
    private void Advance(float from, float to) {

        _passed.Clear();
        foreach (CinematicTrack track in _tracks) {

            track.Advance(from, to);

        }

    }

}
