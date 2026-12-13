using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 台本の速度と、各Actorの時間グループの倍率をモデルへ反映する。
/// </summary>
internal sealed class CinematicTimeWarpTrack : CinematicTrack {

    /// <summary>
    /// 指定時刻の状態を再現する対象であることを示す。
    /// </summary>
    internal override bool RestoresStateAtTime => true;

    /// <summary>
    /// 再生する場面を保持する。
    /// </summary>
    private readonly Scene _scene;
    /// <summary>
    /// 台本の速度の曲線を保持する。
    /// </summary>
    private readonly CinematicTimeWarp _warp;
    /// <summary>
    /// 演出を開始する前のSceneの速度を保持する。
    /// </summary>
    private readonly float _previousTimeScale;
    /// <summary>
    /// 台本の再生速度を適用するモデルを保持する。
    /// </summary>
    private readonly RiggedModelRenderer[] _models;
    /// <summary>
    /// 演出の合図で時間グループを変更した時に、その倍率を即座に反映するボス。
    /// </summary>
    private readonly BossController _boss;

    /// <summary>
    /// 台本とActorを受け取り、再生を始める。
    /// </summary>
    /// <param name="boss">演出に登場するボス</param>
    /// <param name="script">再生する台本</param>
    internal CinematicTimeWarpTrack(BossController boss, BossCinematicScript script) {

        _scene = boss.Scene;
        _boss = boss;
        _warp = new CinematicTimeWarp(script.TimeWarp);
        _previousTimeScale = _scene.TimeScale;
        _models = script.AnimationsFollowTimeWarp
            ? new[] { boss.GameObject.GetComponent<RiggedModelRenderer>(), boss.Player.GameObject.GetComponent<RiggedModelRenderer>() }
                .OfType<RiggedModelRenderer>().ToArray() : [];
        Advance(0.0f, 0.0f);

    }
    /// <summary>
    /// 今の台本の速度に切り替える。
    /// </summary>
    /// <param name="from">前の台本時刻</param>
    /// <param name="to">今の台本時刻</param>
    internal override void Advance(float from, float to) {

        _scene.TimeScale = _warp.Speed(to);
        foreach (RiggedModelRenderer model in _models) {

            model.AnimationTimeScale = _scene.TimeScale;

        }
        RefreshAnimationSpeeds();

    }
    /// <summary>
    /// 台本停止中も、時間グループの変化をモデルへ反映する。
    /// </summary>
    internal void RefreshAnimationSpeeds() {

        _boss.Animator.TimeScale = _boss.TimeScale;
        _boss.Player.RefreshAnimationTimeScale();

    }
    /// <summary>
    /// 演出のScene速度とモデルへの補正を戻す。
    /// </summary>
    internal override void Stop() {

        _scene.TimeScale = _previousTimeScale;
        foreach (RiggedModelRenderer model in _models) {

            model.AnimationTimeScale = 1.0f;

        }

    }

}
