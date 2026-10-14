using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerへ向き直りながら近づき、攻撃距離に入ったら攻撃状態へ移る。
/// </summary>
internal sealed class EnemyChaseState : IState<TrainingEnemyController> {

    /// <summary>
    /// 接近方針のInstanceを保持する。
    /// </summary>
    private IAttackPattern? _pattern;

    /// <summary>
    /// 接近方針の現在の表示を取得する。
    /// </summary>
    public string DisplayName => _pattern?.DisplayName ?? "Idle";

    /// <summary>
    /// Playerに気付いて追いかけているかを取得する。
    /// </summary>
    internal bool IsAware { get; private set; }

    /// <summary>
    /// 攻撃間隔の計測を始める。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Enter(TrainingEnemyController owner) {

        _pattern = owner.CreateAttackPattern();

    }
    /// <summary>
    /// Playerへ近づき、距離と攻撃間隔の条件を満たせば攻撃する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public void Tick(TrainingEnemyController owner, float deltaSeconds) {

        _pattern?.Tick(deltaSeconds);
        IsAware = _pattern?.IsAware == true;

    }
    /// <summary>
    /// 後始末はない。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Exit(TrainingEnemyController owner) {

    }

}
