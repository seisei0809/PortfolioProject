using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Composition Rootで完成させたRuntime部品の読み取り専用集合。
/// </summary>
internal sealed record PlayerRuntimeParts {

    /// <summary>
    /// HP・座標・被弾通知の所有者を保持する。
    /// </summary>
    internal required Character Actor { get; init; }
    /// <summary>
    /// 検証済みPlayer Profileを保持する。
    /// </summary>
    internal required PlayerProfile Profile { get; init; }
    /// <summary>
    /// Core・Asset・Input・Sceneの共有サービスを保持する。
    /// </summary>
    internal required GameContext Context { get; init; }
    /// <summary>
    /// 移動入力の基準となるCamera GameObjectを保持する。
    /// </summary>
    internal required GameObject MovementReference { get; init; }
    /// <summary>
    /// 追従視点とCameraイベントを受け取るRigを保持する。
    /// </summary>
    internal required PlayerCameraRig? Camera { get; init; }
    /// <summary>
    /// Clip再生と停止を同期するAnimation部品を保持する。
    /// </summary>
    internal required PlayerAnimator Animator { get; init; }
    /// <summary>
    /// Clipごとの足元高さを補正する部品を保持する。
    /// </summary>
    internal required PlayerModelGrounding Grounding { get; init; }
    /// <summary>
    /// 移動意図と先行入力を読み取る契約を保持する。
    /// </summary>
    internal required PlayerInputReader Input { get; init; }
    /// <summary>
    /// 属性の選択と通常・強Timelineを同期する管理を保持する。
    /// </summary>
    internal required PlayerElementController Elements { get; init; }
    /// <summary>
    /// 属性別の最大値と回避消費を管理するスタミナを保持する。
    /// </summary>
    internal required PlayerStamina Stamina { get; init; }
    /// <summary>
    /// 属性IDに対応するスキルと再使用待ちを保持する。
    /// </summary>
    internal required PlayerSkills Skills { get; init; }
    /// <summary>
    /// 現在のLock-on相手を保持する照準管理を保持する。
    /// </summary>
    internal required PlayerLockOn LockOn { get; init; }
    /// <summary>
    /// 通常段・強段と再開待ちを保持するコンボ履歴を保持する。
    /// </summary>
    internal required PlayerComboTracker Combo { get; init; }
    /// <summary>
    /// ジャンプごとの空中コンボ・回避の使用履歴を保持する。
    /// </summary>
    internal required PlayerAirborne Airborne { get; init; }
    /// <summary>
    /// 開始する行動のTimeline定義を保持する。
    /// </summary>
    internal required ActionTimelinePlayer Timeline { get; init; }
    /// <summary>
    /// 現在Stateと遷移を管理する状態機械を保持する。
    /// </summary>
    internal required StateMachine<PlayerStateLifetime> Machine { get; init; }
    /// <summary>
    /// 入力を検査して状態遷移を要求する行動契約を保持する。
    /// </summary>
    internal required PlayerActionCoordinator Actions { get; init; }
    /// <summary>
    /// 遷移条件・コンボ・空中行動を調停する契約を保持する。
    /// </summary>
    internal required PlayerActionContext ActionContext { get; init; }
    /// <summary>
    /// 型付きBuilderからStateを生成するFactoryを保持する。
    /// </summary>
    internal required PlayerStateFactory States { get; init; }
    /// <summary>
    /// 所有者内で保持する死亡Stateを保持する。
    /// </summary>
    internal required PlayerDeadState Dead { get; init; }
    /// <summary>
    /// ジャスト回避の後退と宙返りのTimelineを保持する。
    /// </summary>
    internal required ActionTimeline JustDodgeTimeline { get; init; }
    /// <summary>
    /// 被弾Clipと取消窓のTimelineを保持する。
    /// </summary>
    internal required ActionTimeline HitTimeline { get; init; }
    /// <summary>
    /// 成立通知と世界・画面の解除を管理する部品を保持する。
    /// </summary>
    internal required PlayerJustDodgeHandler JustDodge { get; init; }
    /// <summary>
    /// Profileで定義した表示名・表情・優先度を保持する。
    /// </summary>
    internal required PlayerPresentation Presentation { get; init; }
    /// <summary>
    /// HUDへ読み取り専用Snapshotを渡す表示口を保持する。
    /// </summary>
    internal required PlayerStatusPresenter Status { get; init; }
    /// <summary>
    /// 空中行動中に足元へ出すVisualを保持する。
    /// </summary>
    internal required SkillVisual? Platform { get; init; }

    /// <summary>
    /// 一時的な表示と回避の特典を解除する。被弾による死亡とPlayerRuntimeで共有する。
    /// </summary>
    internal void ClearPresentation() {

        Skills.CancelJustDodgeBonuses();
        JustDodge.Reset();
        Presentation.Clear();

    }

}
