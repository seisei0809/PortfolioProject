using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 跳躍と妖精の飛行を同じ時計で進め、命中の段階へ移っても着地まで継続する。
/// </summary>
internal sealed class PhaseBreakUppercut {

    /// <summary>
    /// 操作と構図の所有者。跳躍の終了まで同じ演出へ接続する。
    /// </summary>
    private readonly OrcPhaseBreakContext _context;
    /// <summary>
    /// アッパーの開始からの行動秒数。命中してもリセットしない。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 拳の評価後に先頭の妖精を放ったか。
    /// </summary>
    private bool _launched;
    /// <summary>
    /// 踏み切り時に作る垂直の放物線。着地後は位置を上書きしない。
    /// </summary>
    private ParabolicHop? _hop;
    /// <summary>
    /// 拳から顎へ向かう後続を含む妖精の束。
    /// </summary>
    private FairyBoltStream? _bolts;
    /// <summary>
    /// 演出の間だけ明るさを変える周回妖精の表示。
    /// </summary>
    private readonly PhaseBreakFairyPresentation _fairyPresentation = new();
    /// <summary>
    /// 踏み切りから命中の後まで拳に追従する光。
    /// </summary>
    private readonly PhaseBreakFistGlow _fistGlow = new();

    /// <summary>
    /// 後続の妖精と軌跡をすべて解放したか。
    /// </summary>
    internal bool FlightFinished => _bolts is null;

    /// <summary>
    /// 命中をまたいで使う、同じ演出の接続先を受け取る。
    /// </summary>
    /// <param name="context">Actorと設定の接続先</param>
    internal PhaseBreakUppercut(OrcPhaseBreakContext context) => _context = context;
    /// <summary>
    /// 構えの時点で属性に合う妖精を準備する。
    /// </summary>
    internal void Prepare() {

        OrcBossController owner = _context.Owner;
        OrcPhaseBreakSettings settings = _context.Settings;
        _bolts = new FairyBoltStream(owner, settings.FairyStream.EffectFor(owner.Player.Element));
        _fairyPresentation.Begin(owner.Player, settings.FairyStream.EffectFor(owner.Player.Element));

    }
    /// <summary>
    /// 跳躍の時計を始め、拳の光を出す。
    /// </summary>
    internal void Begin() {

        _elapsed = 0.0f;
        _launched = false;
        _hop = null;
        _fistGlow.Begin(_context.Owner, _context.Settings.FistGlowEffectFor(_context.Owner.Player.Element));

    }
    /// <summary>
    /// 時計を進め、命中の前後とも同じ放物線で着地まで移動する。
    /// </summary>
    /// <param name="deltaSeconds">ヒットストップを除いた行動秒数</param>
    internal void AdvancePlayer(float deltaSeconds) {

        _elapsed += deltaSeconds;
        TickPlayer(_context.Owner, _context.Settings);

    }
    /// <summary>
    /// 現在の拳へ光を追従させる。
    /// </summary>
    /// <param name="deltaSeconds">行動秒数</param>
    internal void UpdateGlow(float deltaSeconds) => _fistGlow.Tick(_context.Owner, deltaSeconds);
    /// <summary>
    /// 先頭の妖精を進め、顎へ届いたかを返す。
    /// </summary>
    /// <returns>放出済みで、先頭が顎へ届いたか</returns>
    internal bool ReachChin() {

        if (!_launched) {

            return false;

        }
        float flight = _elapsed - _context.Settings.ReleaseSeconds;
        _bolts?.Fly(flight);
        return flight >= _context.Settings.FairyStream.TravelSeconds;

    }
    /// <summary>
    /// Nativeで現在の拳が確定してから、一度だけ放出する。
    /// </summary>
    internal void SyncLaunch() {

        if (!_launched && _elapsed >= _context.Settings.ReleaseSeconds) {

            Launch(_context.Owner, _context.Settings);

        }

    }
    /// <summary>
    /// 命中後も後続と軌跡を進め、表示の保持が終わったら解放する。
    /// </summary>
    internal void AdvanceTail() {

        if (_bolts is null) {

            return;

        }
        OrcPhaseBreakSettings settings = _context.Settings;
        float flight = _elapsed - settings.ReleaseSeconds;
        _bolts.Fly(flight);
        if (flight >= settings.FairyStream.LaunchWindow + settings.FairyStream.TravelSeconds + settings.FairyStream.TrailSeconds) {

            _bolts.Dispose();
            _bolts = null;

        }

    }
    /// <summary>
    /// 命中後の設定時間で拳の光を消す。
    /// </summary>
    internal void EndGlowAfterHit() => _fistGlow.EndAfter(_context.Settings.FistGlowAfterHitSeconds);
    /// <summary>
    /// Actorを復元する前に、周回妖精の明るさと拳の光を戻す。
    /// </summary>
    internal void StopPresentation() {

        _fairyPresentation.Dispose();
        _fistGlow.Stop();

    }
    /// <summary>
    /// 操作と構図を戻した後、残った跳躍と妖精の束を解放する。
    /// </summary>
    internal void StopFlight() {

        _hop = null;
        _bolts?.Dispose();
        _bolts = null;

    }
    /// <summary>
    /// 踏み切りまでは到着点に構えたまま置き、踏み切ってから着地までは到着点の上で放物線に跳ばせる。着地後は到着点に留める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">区切りの演出の設定</param>
    private void TickPlayer(OrcBossController owner, OrcPhaseBreakSettings settings) {

        if (_elapsed < settings.TakeoffSeconds) {

            _context.Approach.Place(owner, _context.Approach.Goal);
            return;

        }

        // 着地後は位置の上書きを終え、通常の接地判定に引き継ぐ。
        if (_hop?.IsLanded == true) {

            return;

        }

        // 水平には動かさず、到着点の真上で頂点の高さまで持ち上げる。
        if (_hop is null) {

            owner.Player.PlayFootstep();

        }
        _hop ??= new ParabolicHop(_context.Approach.Goal, _context.Approach.Goal, settings.HopHeight, settings.LandSeconds - settings.TakeoffSeconds,
            apexProgress: (settings.ApexSeconds - settings.TakeoffSeconds) / (settings.LandSeconds - settings.TakeoffSeconds));
        _hop.Advance(_elapsed - settings.TakeoffSeconds - _hop.Elapsed);
        _context.Approach.Place(owner, _hop.Foot);
        if (_hop.IsLanded) {

            owner.Player.PlayFootstep();

        }

    }
    /// <summary>
    /// 評価済みの右拳から妖精を放ち、姿勢を一瞬止めて表情を切り替える。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">区切りの演出の設定</param>
    private void Launch(OrcBossController owner, OrcPhaseBreakSettings settings) {

        OrcPhaseBreakFairySettings fairy = settings.FairyStream;
        _launched = true;
        owner.Player.StartHitStop(settings.ReleasePoseHoldSeconds);
        owner.Player.SetExpressionOverride(settings.ReleaseExpression);
        Vector3 fist = PhaseBreakPoints.RightHand(owner);
        Vector3 chin = PhaseBreakPoints.Chin(owner, settings);
        Vector3 side = GameMath.RightOf(GameMath.FlatDirection(owner.Target.Forward, 1.0e-4f, Vector3.UnitZ));
        _bolts?.Launch(fist, chin, side, new FairyBoltShape(fairy.Count, fairy.Spread, fairy.LaunchWindow,
            fairy.TravelSeconds, fairy.Scale));

    }

}
