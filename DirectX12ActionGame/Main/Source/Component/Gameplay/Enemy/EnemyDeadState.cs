using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 撃破された状態。縦に潰れる演出をして、再戦まで留まる。
/// </summary>
internal sealed class EnemyDeadState : IState<TrainingEnemyController> {

    /// <summary>
    /// 潰れる演出の経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 撃破した瞬間のTransformのY座標を保持する。
    /// </summary>
    private float _startY;

    /// <summary>
    /// 撃破の表示名を取得する。
    /// </summary>
    public string DisplayName => "Down";

    /// <summary>
    /// 演出の計測を始める。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Enter(TrainingEnemyController owner) {

        _elapsed = 0.0f;
        _startY = owner.GameObject.Transform.Position[1];

    }
    /// <summary>
    /// Profileの高さの割合まで縮め、横に少し広げる。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public void Tick(TrainingEnemyController owner, float deltaSeconds) {

        TrainingEnemyDeathSettings death = owner.DeathSettings;
        _elapsed = MathF.Min(death.CrushSeconds, _elapsed + deltaSeconds);
        float k = _elapsed / death.CrushSeconds;
        owner.SetCrush(1.0f - (1.0f - death.CrushHeight) * (1.0f - (1.0f - k) * (1.0f - k)), _startY);

    }
    /// <summary>
    /// 後始末はない。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Exit(TrainingEnemyController owner) {

    }

}
