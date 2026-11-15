using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボス共通の、Start時に生成して固定する必須の部品をまとめる。
/// </summary>
internal sealed class BossBindings {

    /// <summary>
    /// 攻撃対象のCharacterを取得する。
    /// </summary>
    internal required Character Target { get; init; }
    /// <summary>
    /// 攻撃対象のPlayerを取得する。
    /// </summary>
    internal required PlayerController Player { get; init; }
    /// <summary>
    /// HPの段階の計算を取得する。
    /// </summary>
    internal required BossHealthStages Stages { get; init; }
    /// <summary>
    /// ボスのModelの描画部品を取得する。描画の出し入れだけに使う。
    /// </summary>
    internal required RiggedModelRenderer Renderer { get; init; }
    /// <summary>
    /// Animation再生部品を取得する。
    /// </summary>
    internal required PlayerAnimator Animator { get; init; }
    /// <summary>
    /// Timeline再生部品を取得する。
    /// </summary>
    internal required BossTimelineRunner Timeline { get; init; }
    /// <summary>
    /// Timelineイベントの送り先をまとめた部品を取得する。
    /// </summary>
    internal required TimelineEventDispatcher Dispatcher { get; init; }
    /// <summary>
    /// Effekseerの再生・停止・移動の窓口を取得する。
    /// </summary>
    internal required BossEffects Effects { get; init; }
    /// <summary>
    /// 攻撃判定の管理を取得する。
    /// </summary>
    internal required BossStrikeTracker Strikes { get; init; }
    /// <summary>
    /// 飛び道具の管理を取得する。
    /// </summary>
    internal required BossProjectileTracker Projectiles { get; init; }
    /// <summary>
    /// 予兆と判定が共有する位置・向きの管理を取得する。
    /// </summary>
    internal required BossAreaTracker Areas { get; init; }
    /// <summary>
    /// 怯みとBreakの管理を取得する。
    /// </summary>
    internal required BossDefense Defense { get; init; }
    /// <summary>
    /// 攻撃の選択を取得する。
    /// </summary>
    internal required BossActionSelector Selector { get; init; }
    /// <summary>
    /// HUDへ渡す表示用の状態を組み立てる部品を取得する。
    /// </summary>
    internal required BossStatusPresenter StatusPresenter { get; init; }
    /// <summary>
    /// 範囲表示の切り替えを取得する。
    /// </summary>
    internal required BossAreaDebugToggle AreaDebug { get; init; }
    /// <summary>
    /// 被弾に掛ける補正ルールの一覧を取得する。
    /// </summary>
    internal required BossDamageRuleSet DamageRules { get; init; }
    /// <summary>
    /// 状態を切り替える部品を取得する。
    /// </summary>
    internal required StateMachine<BossController> StateMachine { get; init; }

}
