namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 段階ごとの担当を順に接続し、どの出口でも演出の所有権を返す。最後の決めPoseは再戦などの解放まで保持する。
/// </summary>
internal sealed class OrcFinisherSequence : IDisposable {

    /// <summary>
    /// 演出の俳優と状態復元を保持する。
    /// </summary>
    private readonly OrcFinisherActors _actors;
    /// <summary>
    /// 構図の担当を保持する。
    /// </summary>
    private readonly OrcFinisherCamera _camera;
    /// <summary>
    /// 妖精の飛行担当を保持する。
    /// </summary>
    private readonly OrcFinisherFairies _fairies;
    /// <summary>
    /// 決めの瞬間と勝利の保持を担当する段階を保持する。
    /// </summary>
    private readonly FinishVictoryStep _victory;
    /// <summary>
    /// 一度だけ実行する段階の順序を保持する。
    /// </summary>
    private readonly StepSequence<ISequenceStep> _steps;
    /// <summary>
    /// 二重解放を防ぐ状態を保持する。
    /// </summary>
    private bool _disposed;

    /// <summary>
    /// 全段階が終了したかを取得する。
    /// </summary>
    internal bool Finished => _steps.Finished;
    /// <summary>
    /// Playerの死亡・無効化で中断したかを取得する。
    /// </summary>
    internal bool Aborted { get; private set; }
    /// <summary>
    /// 決めの瞬間を見せ、勝利表示のためにボスのHPを0へ確定してよいかを取得する。
    /// </summary>
    internal bool PeaceShown => !_disposed && _victory.PeaceShown;
    /// <summary>
    /// 入力待ちと勝利の構えを除く、飛ばしてよい段階かを取得する。
    /// </summary>
    internal bool Skippable => !_disposed && _steps.Current is not null and not FinishInputStep and not FinishVictoryStep;
    /// <summary>
    /// 各担当を短い順序一覧へ接続する。
    /// </summary>
    /// <param name="boss">演出を所有するボス</param>
    internal OrcFinisherSequence(OrcBossController boss) {

        // 操作や重力を取得する前に、現在属性の表示が揃っていることを確かめる。
        OrcFinishParticleSettings palette = boss.Encounter.Finish.Aerial.ParticlesFor(boss.Player.Element);

        _actors = new(boss);
        _camera = new(_actors);
        _fairies = new(_actors, palette);
        _victory = new(_actors);
        _steps = new StepSequence<ISequenceStep>([new FinishCenterLeapStep(_actors, _camera), new FinishSlashChargeStep(_actors, _camera),
            new FinishSlashReleaseStep(_actors, _camera), new FinishDodgeStep(_actors, _camera),
            new FinishPassStep(_actors, _camera), new FinishRiseStep(_actors, _camera), new FinishInputStep(_actors,
            _camera, _fairies), new FinishReleaseStep(_actors, _camera, _fairies), new FinishFlightStep(_actors,
            _camera, _fairies), new FinishDeathStep(_actors, _camera, _fairies), _victory]);
        try {

            boss.CameraRig?.SetDirector(_camera);
            _steps.Begin();

        }
        catch {

            Dispose();
            throw;

        }

    }

    /// <summary>
    /// 進行中の段階と所有する状態を一度だけ解放する。
    /// </summary>
    public void Dispose() {

        if (_disposed) {

            return;

        }

        _disposed = true;
        _steps.Stop();
        _actors.Boss.Clash = null;
        _actors.Boss.ActionPrompt = null;
        _actors.Boss.Timeline.Stop();
        _actors.Boss.ReleaseCameraDirector();
        _fairies.Dispose();
        _actors.Dispose();

    }

    /// <summary>
    /// 時間を実時間で進め、終了した段階を一度だけ次へ渡す。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    internal void Tick(float deltaSeconds) {

        if (_disposed || Finished) {

            return;

        }

        if (!_actors.Player.IsCombatActive) {

            Aborted = true;
            Dispose();
            return;

        }

        _actors.TickSlash(deltaSeconds);
        _steps.Tick(deltaSeconds);

        _actors.Boss.Animator.TimeScale = _actors.BossAnimationScale;
        _fairies.Tick();

    }
    /// <summary>
    /// Nativeアニメーションの更新後に手の骨へ飛行を同期する。
    /// </summary>
    internal void Sync() {

        if (!_disposed && !Finished) {

            _steps.Sync();

        }

    }

}

