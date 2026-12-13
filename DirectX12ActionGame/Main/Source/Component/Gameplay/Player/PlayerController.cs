using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Sceneの入力参照とCharacter LifecycleをPlayer Runtimeへ接続する。
/// </summary>
[SceneComponent("PlayerController")]
public sealed class PlayerController : Character {

    /// <summary>
    /// 移動入力のCamera基準を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? movementReference = null;
    /// <summary>
    /// 開始時の位置と向きを持つScene上の目印を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? spawnPoint = null;

    /// <summary>
    /// このCharacterが所有する行動と表示の生存期間を保持する。
    /// </summary>
    private PlayerRuntime? _runtime;
    /// <summary>
    /// この所有者の起動時に生成したParticle一式を保持する。
    /// </summary>
    private PlayerEffectSet? _effects;
    /// <summary>
    /// 読み込んだProfileを保持する。
    /// </summary>
    private PlayerProfile _profile = new();

    /// <summary>
    /// Lock-on対象を取得する。
    /// </summary>
    public LockOnTarget? LockOnTarget => _runtime?.Status.LockOnTarget;
    /// <summary>
    /// 現在の属性IDを取得する。
    /// </summary>
    public string Element => _runtime?.Element ?? _profile.StartElement;
    /// <summary>
    /// 現在の行動表示を取得する。
    /// </summary>
    public override string StateName => _runtime?.StateName ?? string.Empty;

    /// <summary>
    /// 練習場が実際の行動開始とコンボ受付を観察するための値を取得する。
    /// </summary>
    internal PlayerTrainingSnapshot TrainingSnapshot => _runtime?.TrainingSnapshot ?? default;
    /// <summary>
    /// 現在選択している独立スキルを取得する。
    /// </summary>
    internal PlayerSkill CurrentSkill => (_runtime ?? throw new InvalidOperationException("プレイヤーは開始されていません。")).CurrentSkill;
    /// <summary>
    /// スキル固有の行動を実行中かを取得する。
    /// </summary>
    internal bool SkillActionActive => _runtime?.SkillActionActive == true;
    /// <summary>
    /// ジャスト回避の世界演出が有効かを取得する。
    /// </summary>
    internal bool JustDodgeActive => _runtime?.JustDodgeActive == true;
    /// <summary>
    /// HUDの読み取り専用窓口を取得する。
    /// </summary>
    public PlayerStatusPresenter Status => _runtime?.Status ?? throw new InvalidOperationException("プレイヤーは開始されていません。");
    /// <summary>
    /// 演出などで操作を受け付けない状態かを取得する。
    /// </summary>
    public bool ControlLocked { get; private set; }
    /// <summary>
    /// 演出ではないが操作を受け付けない状態（落下と呼び直しの間など）かを取得する。黒帯やボスの演出扱いにはしない。
    /// </summary>
    public bool InputSuspended { get; private set; }
    /// <summary>
    /// 演出中に被弾・回避判定を止めるかを取得または設定する。trueの間はDamageを受けず、回避の成立も起きない。
    /// </summary>
    public bool ExternallyInvulnerable { get; set; }
    /// <summary>
    /// 倒れた時のDiedまでの画面の移り変わりを取得または設定する。nullなら既定（モノクロ化→暗転）。倒す側が倒す前に指定する。
    /// </summary>
    public DeathPresentation? DeathPresentation { get; set; }

    /// <summary>
    /// 死亡とTimeline無敵時間を判定する。
    /// </summary>
    protected override bool IsInvulnerable => !IsAlive || ExternallyInvulnerable || _runtime?.Invulnerable == true;

    /// <summary>
    /// 現在の属性が持つ照明色を取得する。
    /// </summary>
    internal float[] ElementLightColor => _profile.Elements.Get(Element).LightColor;
    /// <summary>
    /// 通常と演出で共有する後方ジャスト回避のTimeline Pathを取得する。
    /// </summary>
    internal string JustDodgeTimelinePath => _profile.JustDodge.Timeline;
    /// <summary>
    /// 各スキルが付与するデバフの共通定義をHUDの事前準備へ渡す。
    /// </summary>
    internal IEnumerable<DebuffDefinition> DebuffDefinitions => _profile.Skills.SelectMany(s => s.DebuffDefinitions());
    /// <summary>
    /// 演出用の非LoopClipが最後まで再生されたかを取得する。
    /// </summary>
    internal bool IsPoseFinished => _runtime?.IsPoseFinished ?? false;

    /// <summary>
    /// 指定した属性の照明色を取得する。
    /// </summary>
    /// <param name="id">属性ID</param>
    /// <returns>照明色のRGB</returns>
    internal Vector3 GetElementLightColor(string id) {

        float[] color = _profile.Elements.Get(id).LightColor;
        return new Vector3(color[0], color[1], color[2]);

    }

    /// <summary>
    /// 出撃前の属性を確定する。戦闘入力による切り替えは受け付けない。
    /// </summary>
    /// <param name="id">選択した属性ID</param>
    public void SelectElement(string id) {

        (_runtime ?? throw new InvalidOperationException("プレイヤーは開始されていません。")).SelectElement(id);

    }
    /// <summary>
    /// 未消費の行動入力を破棄し、操作の再開時に持ち越さない。
    /// </summary>
    internal void ClearActionInput() => _runtime?.ClearActionInput();
    /// <summary>
    /// 共通CharacterとPlayer Runtimeを構築する。
    /// </summary>
    public override void Start() {

        if (spawnPoint is { } point) {

            GameObject.Transform.Position = (float[])point.Transform.Position.Clone();
            GameObject.Transform.Rotation = (float[])point.Transform.Rotation.Clone();

        }
        base.Start();
        _effects = new PlayerEffectSet(this, _profile.Visuals);
        _runtime = new PlayerRuntimeBuilder()
            .WithActor(this)
            .WithProfile(_profile)
            .WithContext(Context)
            .WithMovementReference(movementReference)
            .WithVisuals(_effects)
            .WithIsActive(() => IsEffectivelyActive)
            .Build();

    }
    /// <summary>
    /// 操作の受け付けを切り替える。ロックすると進行中の行動を止めて待機へ戻し、解除すると通常の入力へ戻る。
    /// </summary>
    /// <param name="locked">操作を受け付けないか</param>
    public void SetControlLocked(bool locked) => SetControlLocked(locked, preserveAirborne: false);

    /// <summary>
    /// 操作を切り替え、空中の行動に引き継ぐ場合はジャンプと空中行動の使用履歴を保つ。
    /// </summary>
    /// <param name="locked">操作を受け付けないか</param>
    /// <param name="preserveAirborne">ジャンプと空中行動の使用履歴を保つか</param>
    internal void SetControlLocked(bool locked, bool preserveAirborne) {

        ControlLocked = locked;
        _runtime?.SetInputLocked(ControlLocked || InputSuspended, preserveAirborne);

    }
    /// <summary>
    /// 演出ではない操作の停止を切り替える。黒帯を出さず、ボスも止めずに、プレイヤーの入力と進行中の行動だけを止める。
    /// </summary>
    /// <param name="suspended">操作を受け付けないか</param>
    public void SetInputSuspended(bool suspended) {

        InputSuspended = suspended;
        _runtime?.SetInputLocked(ControlLocked || InputSuspended);

    }
    /// <summary>
    /// 行動時間の取得口とFrame更新を接続する。
    /// </summary>
    /// <param name="deltaSeconds">実時間</param>
    public override void Update(float deltaSeconds) => _runtime?.Update(deltaSeconds, ConsumeHitStop);
    /// <summary>
    /// 描画直前の同期を委譲する。
    /// </summary>
    public override void Render() => _runtime?.Render();
    /// <summary>
    /// 所有するRuntimeを終了してから共通Characterを解放する。
    /// </summary>
    public override void OnDestroy() {

        try {

            _runtime?.Dispose();

        }
        finally {

            _runtime = null;
            try {

                _effects?.Dispose();

            }
            finally {

                _effects = null;
                base.OnDestroy();

            }

        }

    }

    /// <summary>
    /// 無効化で期間と表示を解除する。
    /// </summary>
    /// <param name="active">実効Active状態</param>
    protected override void OnActiveStateChanged(bool active) {

        base.OnActiveStateChanged(active);
        if (!active) {

            _runtime?.ClearEncounterEffects();
            _runtime?.ClearPresentation();

        }
        _effects?.SetActive(active);

    }
    /// <summary>
    /// 被弾通知を行動部品へ渡す。
    /// </summary>
    /// <param name="damage">被弾情報</param>
    protected override void OnDamaged(DamageInfo damage) => _runtime?.OnDamaged(damage);
    /// <summary>
    /// 回避成立候補を行動部品へ渡す。
    /// </summary>
    /// <param name="attacker">攻撃者</param>
    protected override void OnAttackEvaded(Character attacker) => _runtime?.OnAttackEvaded(attacker);
    /// <summary>
    /// Hit Stopの再生停止を委譲する。
    /// </summary>
    /// <param name="stopped">停止中か</param>
    protected override void OnHitStopChanged(bool stopped) => _runtime?.SetPaused(stopped);
    /// <summary>
    /// 設定を読み、共通Character値を返す。
    /// </summary>
    /// <param name="profilePath">ProfileのPath</param>
    /// <returns>共通設定</returns>
    protected override CharacterSettings LoadSettings(string profilePath) {

        _profile = PlayerProfile.Load(Assets, profilePath);
        return _profile.Character;

    }
    /// <summary>
    /// 再戦の履歴解除を委譲する。
    /// </summary>
    protected override void OnReset() {

        ControlLocked = false;
        InputSuspended = false;
        ExternallyInvulnerable = false;
        _runtime?.Reset();

    }

    /// <summary>
    /// 戦闘区間の切り替えで、敵への効果と回避特典・時間演出を解除する。
    /// </summary>
    internal void ClearEncounterEffects() => _runtime?.ClearEncounterEffects();
    /// <summary>
    /// 演出へ入る時に、敵を止める・引き寄せるスキルの領域だけを解除する。
    /// </summary>
    internal void ReleaseRestraints() => _runtime?.ReleaseRestraints();
    /// <summary>
    /// 演出のために、行動の表情より優先する表情を指定または解除する。
    /// </summary>
    /// <param name="expression">face.expressionsに登録された表情id。解除する時はnull</param>
    internal void SetExpressionOverride(string? expression) => _runtime?.SetExpressionOverride(expression);
    /// <summary>
    /// Lock-on対象を直接決める。演出の後に、演出の前の対象へ戻すために使う。nullなら解除する。
    /// </summary>
    /// <param name="target">新しいLock-on対象</param>
    internal void SetLockOnTarget(LockOnTarget? target) => _runtime?.SetLockOnTarget(target);
    /// <summary>
    /// 演出用のClipを一度再生し、次の行動まで終了した姿勢を保持する。
    /// </summary>
    /// <param name="clip">再生するClip名</param>
    /// <param name="loop">終了後も繰り返すか</param>
    /// <param name="speed">再生速度の倍率（1で通常速度）</param>
    internal void PlayPose(string clip, bool loop = false, float speed = 1.0f) => _runtime?.PlayPose(clip, loop, speed);
    /// <summary>
    /// 台本の合図に従って演出用のClipを再生する。
    /// </summary>
    /// <param name="cue">Clipの再生条件と開始位置</param>
    /// <param name="time">現在の台本時刻</param>
    /// <param name="seek">合図の始点から指定時刻までの姿勢を直接表示するか</param>
    internal void PlayCinematicPose(CinematicAnimationCue cue, float time, bool seek = false) => _runtime?.PlayCinematicPose(cue, time, seek);
    /// <summary>
    /// 時間グループの変更を、描画前の演出用アニメーションへ即時反映する。
    /// </summary>
    internal void RefreshAnimationTimeScale() => _runtime?.RefreshAnimationTimeScale();
    /// <summary>
    /// 演出用に再生中のClipの再生速度だけを変える。
    /// </summary>
    /// <param name="speed">再生速度</param>
    internal void SetPoseSpeed(float speed) => _runtime?.SetPoseSpeed(speed);
    /// <summary>
    /// 既存Clipの指定時刻の構えを演出用に保持する。
    /// </summary>
    /// <param name="clip">使用する既存Clip</param>
    /// <param name="seconds">Clip内の実秒数</param>
    internal void HoldPose(string clip, float seconds) => _runtime?.HoldPose(clip, seconds);
    /// <summary>
    /// カットシーンにPoseの制御を渡す、または通常Stateへ返す。
    /// </summary>
    /// <param name="active">演出の制御中か</param>
    internal void SetCinematicPose(bool active) => _runtime?.SetCinematicPose(active);
    /// <summary>
    /// 足元の妖精を出して滞空する処理を、空中攻撃や回避と同じ部品で切り替える。
    /// </summary>
    /// <param name="active">足場を出すか</param>
    internal void SetAirPlatform(bool active) => _runtime?.SetAirPlatform(active);
    /// <summary>
    /// 周りを飛ぶ妖精を出すか隠す。演出の間だけ隠し、戻す時は元の位置へ置き直す。
    /// </summary>
    /// <param name="visible">出すならtrue</param>
    internal void SetCompanionsVisible(bool visible) {

        if (_effects is null) {

            return;

        }

        foreach (FairyCompanion fairy in _effects.Fairies) {

            if (fairy.GameObject.Active == visible) {

                continue;

            }

            fairy.GameObject.Active = visible;
            if (visible) {

                fairy.ResetPosition();

            }

        }

    }
    /// <summary>
    /// 既存のジャスト回避の表示反応だけを再利用する。
    /// </summary>
    /// <param name="attacker">開始時の相手。nullで解除</param>
    internal void ShowCinematicDodge(Character? attacker) => _runtime?.ShowCinematicDodge(attacker);
    /// <summary>
    /// 演出が所有する短い停止を同じAnimatorへ適用する。
    /// </summary>
    /// <param name="paused">停止中か</param>
    internal void SetCinematicPaused(bool paused) => _runtime?.SetPaused(paused);

}
