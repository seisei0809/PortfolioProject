using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 空中の構えを保ち、準備完了後は時間制限なしで通常攻撃の押下を待つ。
/// </summary>
internal sealed class FinishInputStep : IFinisherStep {

    /// <summary>
    /// 演出の俳優を保持する。
    /// </summary>
    private readonly BossFinisherActors _actors;
    /// <summary>
    /// 構図を保持する。
    /// </summary>
    private readonly BossFinisherCamera _camera;
    /// <summary>
    /// 収束を保持する。
    /// </summary>
    private readonly BossFinisherFairies _fairies;
    /// <summary>
    /// 溜め開始からの実時間を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 段階をまたいで進める収束の時計を保持する。
    /// </summary>
    private float _gatherElapsed;

    /// <summary>
    /// 俳優・構図・収束を接続する。
    /// </summary>
    /// <param name="actors">俳優</param>
    /// <param name="camera">構図</param>
    /// <param name="fairies">収束</param>
    internal FinishInputStep(BossFinisherActors actors, BossFinisherCamera camera, BossFinisherFairies fairies) {

        _actors = actors;
        _camera = camera;
        _fairies = fairies;

    }

    /// <summary>
    /// 溜めのPoseと表情を開始する。
    /// </summary>
    public void Enter() {

        _actors.BossAnimationScale = _actors.Boss.TimeScale;
        _actors.PlayerPose(_actors.Settings.Clips.Charge);
        _fairies.BeginGather();
        _actors.Player.SetExpressionOverride(_actors.Settings.ChargeExpression);
        _camera.MoveTo("charge", () => _actors.Boss.AimPoint, anchor: () => _actors.Boss.Position);
        _gatherElapsed = 0;
        _elapsed = 0;

    }
    /// <summary>
    /// 溜めの準備後は通常攻撃の押下だけで進む。判定窓・失敗・制限時間を持たない。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    /// <returns>発射ボタンを押したか</returns>
    public bool Tick(float deltaSeconds) {

        _elapsed += deltaSeconds;
        _gatherElapsed += deltaSeconds;
        _actors.BossAnimationScale = _actors.Boss.TimeScale;
        if (_elapsed < _actors.Settings.Timing.Intro) {

            return false;

        }

        ClashInput input = _actors.Boss.ClashInputReader.Read();
        float[] offset = _actors.Settings.PromptOffset;
        _actors.Boss.ActionPrompt = new BossActionPrompt(new Vector2(offset[0], offset[1]), input.Gamepad);
        return input.AttackPressed;

    }
    /// <summary>
    /// 背後の妖精群へ収束を同期する。
    /// </summary>
    public void Sync() => _fairies.Gather(_gatherElapsed);
    /// <summary>
    /// 発射ボタンの案内を終了する。
    /// </summary>
    public void Exit() => _actors.Boss.ActionPrompt = null;

}
