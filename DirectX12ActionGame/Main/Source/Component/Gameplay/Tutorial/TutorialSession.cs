using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 段階ごとの操作制限・時間停止・位置の復元を接続する。案内の描画はアウトゲームの画面へ渡す。
/// </summary>
[SceneComponent("TutorialSession")]
public sealed class TutorialSession : Component {

    /// <summary>
    /// 練習するプレイヤーを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? player = null;
    /// <summary>
    /// 対人操作の練習から出現する敵を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? dummy = null;
    /// <summary>
    /// 終了時に再生する共通の勝利TimelineのPathを保持する。
    /// </summary>
    [SerializeField]
    private string victoryTimeline = string.Empty;
    /// <summary>
    /// 練習の名前を大きく出す秒数を保持する。
    /// </summary>
    [SerializeField]
    private float titleSeconds = 2.4f;
    /// <summary>
    /// 練習を終えた知らせを出す秒数を保持する。
    /// </summary>
    [SerializeField]
    private float clearSeconds = 1.6f;
    /// <summary>
    /// 名前・説明・操作の案内の間に置く間の秒数を保持する。
    /// </summary>
    [SerializeField]
    private float gapSeconds = 0.4f;
    /// <summary>
    /// 説明を出してから、決定で進めるようになるまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float confirmDelaySeconds = 0.5f;

    /// <summary>
    /// 練習の段階を順に保持する。
    /// </summary>
    private readonly List<TutorialLesson> lessons = [
        new MoveTutorialLesson(),
        new ActionTutorialLesson("通常攻撃をしてみよう", "通常攻撃は妖精を飛ばして敵を攻撃します\n続けて押すとつながります", "通常攻撃を出してみよう", "Attack", value => value.Attack),
        new ActionTutorialLesson("強攻撃をしてみよう", "強攻撃は通常攻撃より強い攻撃です\n長押ししてから離すと、さらに強くなります", "強攻撃を押して離してみよう", "HeavyAttack", value => value.Heavy),
        new ComboTutorialLesson(),
        new ActionTutorialLesson("ジャンプしてみよう", "ジャンプで高い場所へ移動できます", "ジャンプを出してみよう", "Jump", value => value.JumpCount > 0),
        new DoubleJumpTutorialLesson(),
        new ActionTutorialLesson("回避してみよう", "回避で敵の攻撃を避けられます\n回避するとスタミナを使います", "回避を出してみよう", "Dodge", value => value.Dodge),
        new AirDodgeTutorialLesson(),
        new JustDodgeTutorialLesson(),
        new LockOnTutorialLesson(),
        new SkillTutorialLesson()
    ];
    /// <summary>
    /// 実際に操作するプレイヤーを保持する。
    /// </summary>
    private PlayerController? actor;
    /// <summary>
    /// 復元する足元の座標を保持する。
    /// </summary>
    private readonly Vector3 origin = Vector3.Zero;
    /// <summary>
    /// 画面の中央の文字が現れる、または消えるのにかける秒数を保持する。
    /// </summary>
    private const float CardFadeSeconds = 0.35f;
    /// <summary>
    /// 現在の段階の番号を保持する。
    /// </summary>
    private int index;
    /// <summary>
    /// 今の練習がどこまで進んだかを保持する。
    /// </summary>
    private Phase phase = Phase.Choosing;
    /// <summary>
    /// 次の段階へ移るまでの残り秒数を保持する。
    /// </summary>
    private float remaining;
    /// <summary>
    /// 画面の中央に出している文字を出してからの秒数を保持する。
    /// </summary>
    private float cardElapsed;
    /// <summary>
    /// 画面の中央に出している文字を出し続ける秒数を保持する。
    /// </summary>
    private float cardSeconds;
    /// <summary>
    /// 止めた案内を出してからの実時間の秒数を保持する。
    /// </summary>
    private float promptElapsed;
    /// <summary>
    /// 停止した場面で、指示ボタンを一度離したかを保持する。
    /// </summary>
    private bool armed;
    /// <summary>
    /// 接地リセットを一度行ったかを保持する。
    /// </summary>
    private bool resetStarted;
    /// <summary>
    /// Sceneの寿命中保持する共通の勝利演出を保持する。
    /// </summary>
    private PlayerVictorySequence? victory;
    /// <summary>
    /// 開始時に検証した勝利Timelineを保持する。
    /// </summary>
    private PlayerVictoryTimeline? victorySettings;
    /// <summary>
    /// 説明の確認待ちを含めて、時間を止めた入力待ちかを保持する。
    /// </summary>
    private bool pausedPrompt;
    /// <summary>
    /// 表示中の案内が、説明を読んで決定で進む待ちかを保持する。
    /// </summary>
    private bool explaining;

    /// <summary>
    /// スキルゲージ以外を暗くするかを取得する。
    /// </summary>
    public bool FocusSkillGauge { get; internal set; }
    /// <summary>
    /// 操作案内が参照するActionMap名を取得する。
    /// </summary>
    public string PromptMap { get; private set; } = "Player";
    /// <summary>
    /// 現在の短い案内を取得する。
    /// </summary>
    public string Message { get; private set; } = string.Empty;
    /// <summary>
    /// 停止待ちまたは継続案内のAction名を取得する。空なら案内なし。
    /// </summary>
    public string PromptAction { get; private set; } = string.Empty;
    /// <summary>
    /// 移動先の目印の位置を取得する。不要ならnull。
    /// </summary>
    public Vector3? Destination { get; internal set; }
    /// <summary>
    /// 全段階が終わり、自由に練習できるかを取得する。
    /// </summary>
    public bool FreePractice => index >= lessons.Count && !Ending;
    /// <summary>
    /// 終了演出中で通常の練習を止めているかを取得する。
    /// </summary>
    public bool Ending => victory is not null;
    /// <summary>
    /// ピースの瞬間にVICTORYを表示できるかを取得する。
    /// </summary>
    public bool VictoryShown => victory?.PeaceShown == true;
    /// <summary>
    /// 表示用の段階番号を取得する。
    /// </summary>
    public int LessonNumber => Math.Min(index + 1, lessons.Count);
    /// <summary>
    /// 説明を読み、共通の決定操作を待っているかを取得する。
    /// </summary>
    public bool WaitingForConfirmation => pausedPrompt && explaining;
    /// <summary>
    /// 説明を読み終えて決定で進める状態かを取得する。
    /// </summary>
    public bool CanConfirm => WaitingForConfirmation && promptElapsed >= confirmDelaySeconds;
    /// <summary>
    /// 練習を受けるか飛ばすかの選択を待っているかを取得する。
    /// </summary>
    public bool Choosing => phase == Phase.Choosing;
    /// <summary>
    /// 練習の数を取得する。
    /// </summary>
    public int LessonCount => lessons.Count;
    /// <summary>
    /// 終えた練習の割合を取得する。
    /// </summary>
    public float Progress => Math.Min(index + (phase == Phase.Clearing ? 1 : 0), lessons.Count) / (float)lessons.Count;
    /// <summary>
    /// 今の練習の名前を取得する。自由練習ではその名前を返す。
    /// </summary>
    public string LessonTitle => index < lessons.Count ? lessons[index].Title : "自由練習";
    /// <summary>
    /// 画面の中央に出す文字を取得する。出していなければnull。
    /// </summary>
    public TutorialCard? Card { get; private set; }
    /// <summary>
    /// 画面の中央に出す文字の現れ具合（0〜1）を取得する。出る時と消える時に滑らかに変わる。
    /// </summary>
    public float CardOpacity => Card is null ? 0.0f
        : GameMath.SmoothStep(Math.Clamp(Math.Min(cardElapsed, cardSeconds - cardElapsed) / CardFadeSeconds, 0.0f, 1.0f));
    /// <summary>
    /// 現在の更新で進める秒数を取得する。
    /// </summary>
    internal float DeltaSeconds { get; private set; }
    /// <summary>
    /// 練習相手の実際の状態を取得する。
    /// </summary>
    internal TrainingDummy Opponent => dummy.RequireComponent<TrainingDummy>("チュートリアルの練習相手を取得できません。");
    /// <summary>
    /// 練習相手の周期攻撃を取得する。
    /// </summary>
    internal PeriodicAreaAttack AreaAttack => dummy.RequireComponent<PeriodicAreaAttack>("チュートリアルの攻撃処理を取得できません。");
    /// <summary>
    /// 現在の実際の行動を取得する。
    /// </summary>
    internal PlayerTrainingSnapshot Snapshot => actor?.TrainingSnapshot ?? default;
    /// <summary>
    /// 操作するプレイヤーを取得する。
    /// </summary>
    internal PlayerController Actor => actor ?? throw new InvalidOperationException("チュートリアルのプレイヤーを取得できません。");
    /// <summary>
    /// 今の練習の番号の見出しを取得する。
    /// </summary>
    private string Heading => $"Lesson {LessonNumber}";
    /// <summary>
    /// 指示した入力を待っているかを取得する。
    /// </summary>
    internal bool Waiting => pausedPrompt;

    /// <summary>
    /// 対象だけを解決する。読み込み中に実際の練習は始めない。
    /// </summary>
    public override void Start() {

        victorySettings = PlayerVictoryTimeline.Load(Assets, victoryTimeline);
        actor = player.RequireComponent<PlayerController>("TutorialSession.playerにはPlayerControllerが必要です。");
        dummy.RequireComponent<TrainingDummy>("TutorialSession.dummyにはTrainingDummyが必要です。");
        AreaAttack.Enabled = false;

    }
    /// <summary>
    /// 接地・指示・実際の行動・完了・自由練習の順に進める。
    /// </summary>
    /// <param name="deltaSeconds">停止中は0、それ以外は実時間</param>
    public override void Update(float deltaSeconds) {

        DeltaSeconds = deltaSeconds;
        if (victory is not null) {

            victory.Tick(deltaSeconds);
            return;

        }
        if (!Snapshot.Ready || Choosing) {

            return;

        }
        TickCard(deltaSeconds);
        if (FreePractice) {

            // 自由練習では倒れても同じ出発点から操作を再開する。
            if (!Actor.IsAlive) {

                BeginFreePractice();

            }
            return;

        }
        if (phase == Phase.Settling) {

            Settle();
            return;

        }
        if (phase is Phase.Announcing or Phase.Pausing or Phase.Clearing) {

            remaining -= deltaSeconds;
            if (remaining <= 0.0f) {

                Advance();

            }
            return;

        }
        if (Waiting) {

            InputAction action = Input.GetActionMap(PromptMap).GetAction(PromptAction);
            if (!action.IsPressed()) {

                armed = true;

            }
            bool accepts = armed && (!explaining || CanConfirm);
            if (accepts && action.WasPressedThisFrame(includeMouse: Core.CursorLocked)) {

                HidePrompt();
                Resume();

            }
            return;

        }
        if (phase == Phase.Explaining) {

            // 説明を閉じた後、操作の案内を出すまで間を置く。
            Message = string.Empty;
            Wait(Phase.Pausing, gapSeconds);
            return;

        }
        lessons[index].Tick(this);
        if (lessons[index].Complete) {

            Allow();
            HidePrompt();
            Destination = null;
            FocusSkillGauge = false;
            Context.Sounds?.Play("ui_confirm");
            Message = string.Empty;
            ShowCard(new TutorialCard(Heading, "クリア！", true), clearSeconds);
            Wait(Phase.Clearing, clearSeconds + gapSeconds);
            Resume();

        }

    }
    /// <summary>
    /// 選択で練習を受けると決めた時に、最初の練習から始める。
    /// </summary>
    public void Begin() {

        if (Choosing) {

            phase = Phase.Settling;

        }

    }
    /// <summary>
    /// 選択で練習を飛ばすと決めた時に、説明なしで自由練習を始める。
    /// </summary>
    public void Skip() {

        if (Choosing) {

            index = lessons.Count;
            BeginFreePractice();

        }

    }
    /// <summary>
    /// どの練習段階からでも停止要求を解き、共通の勝利演出へ移る。
    /// </summary>
    public void Finish() {

        if (Ending || victorySettings is null || !Snapshot.Ready) {

            return;

        }
        // 攻撃や空中動作を終えて現在の足元へ接地させ、終了演出へ操作を渡す。
        Vector3 feet = Actor.Position;
        Vector3 forward = Actor.Forward;
        string element = Actor.Element;
        Actor.ClearEncounterEffects();
        Actor.ResetCharacter();
        Actor.SelectElement(element);
        Actor.Motor.Teleport(new Vector3(feet.X, Actor.FootOffset, feet.Z));
        Actor.Motor.FaceImmediately(forward);
        Allow();
        HidePrompt();
        Card = null;
        FocusSkillGauge = false;
        Destination = null;
        Resume();
        if (dummy is not null) {

            dummy.Active = false;

        }
        PlayerCameraRig? rig = Scene.GetComponents<PlayerCameraRig>().SingleOrDefault();
        victory = new PlayerVictorySequence(Actor, rig, victorySettings);
        victory.Start(approach: true);

    }
    /// <summary>
    /// 別のシーンへ入力制限や時間停止を残さない。
    /// </summary>
    public override void OnDestroy() {

        victory?.Dispose();
        victory = null;
        foreach (string name in new[] { "Player", "Camera" }) {

            Input.GetActionMap(name).Restrict(this, null);

        }
        Context.SimulationPause.Release(this);
        Scene.TimePause.Release(this);

    }
    /// <summary>
    /// 次に必要な操作だけを許可し、同じFrameから世界とNativeを停止する。
    /// </summary>
    /// <param name="message">短い案内</param>
    /// <param name="action">待つAction</param>
    /// <param name="additional">方向入力など同時に許可するAction</param>
    internal void Prompt(string message, string action, params string[] additional) {

        Guide(message, action, [action, .. additional]);
        PauseForInput();

    }
    /// <summary>
    /// 操作を進めながら、指定したボタンの案内を残す。
    /// </summary>
    /// <param name="message">案内文</param>
    /// <param name="action">表示する操作</param>
    /// <param name="allowed">実行を許可する操作</param>
    internal void Guide(string message, string action, params string[] allowed) {

        Message = message;
        PromptMap = "Player";
        PromptAction = action;
        pausedPrompt = false;
        explaining = false;
        Allow(allowed);

    }
    /// <summary>
    /// 説明を読む間は操作と世界を止め、決定で次へ進む。
    /// </summary>
    /// <param name="message">案内文</param>
    /// <param name="focusSkill">スキルゲージを強調するか</param>
    internal void ExplainPaused(string message, bool focusSkill = false) {

        Guide(message, "Confirm");
        PromptMap = "UI";
        explaining = true;
        FocusSkillGauge = focusSkill;
        PauseForInput();

    }
    /// <summary>
    /// 画面を再表示した時は一度離してからの入力を待ち、閉じた操作を引き継がない。
    /// </summary>
    internal void RearmPrompt() => armed = false;
    /// <summary>
    /// 止めた案内を出してからの時間を、止まらない実時間で進める。
    /// </summary>
    /// <param name="realSeconds">実時間の経過秒数</param>
    internal void TickPrompt(float realSeconds) => promptElapsed += pausedPrompt ? realSeconds : 0.0f;
    /// <summary>
    /// 入力待ちと継続表示のどちらの案内も解除する。
    /// </summary>
    internal void HidePrompt() {

        PromptAction = string.Empty;
        pausedPrompt = false;
        explaining = false;

    }
    /// <summary>
    /// 配置済みの練習相手を出し、初回だけ上から降ろす。
    /// </summary>
    internal void SummonOpponent() {

        if (dummy is not null && !dummy.Active) {

            dummy.Active = true;

        }

    }
    /// <summary>
    /// 現在のプレイヤーの背面へ、地点注視と揺れを残さず戻す。
    /// </summary>
    internal void ResetCamera() => Scene.GetComponents<PlayerCameraRig>().Single().ResetView();
    /// <summary>
    /// 時間を進める案内を表示する。
    /// </summary>
    /// <param name="message">短い案内</param>
    internal void Explain(string message) => Message = message;
    /// <summary>
    /// 段階に必要なActionだけを許可し、先行入力や別の操作を遮断する。
    /// </summary>
    /// <param name="actions">許可するAction名</param>
    internal void Allow(params string[] actions) {

        Input.GetActionMap("Player").Restrict(this, actions);
        Input.GetActionMap("Camera").Restrict(this, []);

    }
    /// <summary>
    /// Nativeとシーンの時間を同時に再開する。
    /// </summary>
    internal void Resume() {

        Scene.TimePause.Release(this);
        Context.SimulationPause.Release(this);

    }
    /// <summary>
    /// 前の段階の位置・コンボ・空中履歴を解除し、同じ足元へ戻す。
    /// </summary>
    internal void ResetPlayer() {

        string element = Actor.Element;
        Actor.ClearEncounterEffects();
        Actor.ResetCharacter();
        Actor.SelectElement(element);
        Actor.Motor.Teleport(origin + Vector3.UnitY * Actor.FootOffset);
        Actor.Motor.FaceImmediately(Vector3.UnitZ);
        ResetCamera();
        AreaAttack.Enabled = false;
        // 接地は通常の更新で確認する。行動はその間受け付けない。
        Allow();
        HidePrompt();
        FocusSkillGauge = false;
        Destination = null;
        Resume();

    }
    /// <summary>
    /// 入力待ちへ入る共通処理として先行入力を消し、シーンとNativeの停止を所有する。
    /// </summary>
    private void PauseForInput() {

        Actor.ClearActionInput();
        pausedPrompt = true;
        promptElapsed = 0.0f;
        armed = false;
        Scene.TimePause.Set(this, true);
        Context.SimulationPause.Set(this, true);

    }
    /// <summary>
    /// 操作制限を全解除し、練習相手の周期攻撃を再開する。
    /// </summary>
    private void BeginFreePractice() {

        ResetPlayer();
        phase = Phase.Running;
        SummonOpponent();
        AreaAttack.Enabled = true;
        AreaAttack.RestartCountdown(5);
        foreach (string name in new[] { "Player", "Camera" }) {

            Input.GetActionMap(name).Restrict(this, null);

        }
        Message = string.Empty;
        ShowCard(new TutorialCard("自由練習", "自由に練習できます", false), titleSeconds);

    }
    /// <summary>
    /// 前の練習の位置と操作を片付け、接地したら練習の名前を出す。
    /// </summary>
    private void Settle() {

        if (!resetStarted) {

            if (lessons[index].PreservePlayerOnEntry) {

                Actor.ClearEncounterEffects();
                Actor.ClearActionInput();
                ResetCamera();

            }
            else {

                ResetPlayer();

            }
            resetStarted = true;

        }
        if (!Snapshot.Grounded || !Snapshot.Idle) {

            return;

        }
        Context.Sounds?.Play("ui_select");
        ShowCard(new TutorialCard(Heading, lessons[index].Title, false), titleSeconds);
        Wait(Phase.Announcing, titleSeconds + gapSeconds);

    }
    /// <summary>
    /// 間を置き終えた後、次の段階（説明・操作・次の練習）へ移る。
    /// </summary>
    private void Advance() {

        switch (phase) {

            case Phase.Announcing when lessons[index].Explanation.Length > 0:
                phase = Phase.Explaining;
                ExplainPaused(lessons[index].Explanation);
                break;
            case Phase.Announcing:
            case Phase.Pausing:
                phase = Phase.Running;
                lessons[index].Begin(this);
                break;
            case Phase.Clearing:
                ++index;
                if (index >= lessons.Count) {

                    BeginFreePractice();

                }
                else {

                    phase = Phase.Settling;
                    resetStarted = false;

                }
                break;

        }

    }
    /// <summary>
    /// 指定した段階で、指定した秒数だけ待つ。
    /// </summary>
    /// <param name="next">待つ段階</param>
    /// <param name="seconds">待つ秒数</param>
    private void Wait(Phase next, float seconds) {

        phase = next;
        remaining = seconds;

    }
    /// <summary>
    /// 画面の中央へ文字を出す。
    /// </summary>
    /// <param name="card">出す文字</param>
    /// <param name="seconds">出し続ける秒数</param>
    private void ShowCard(TutorialCard card, float seconds) {

        Card = card;
        cardElapsed = 0.0f;
        cardSeconds = seconds;

    }
    /// <summary>
    /// 画面の中央の文字を出し続ける時間を進め、終わったら消す。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    private void TickCard(float deltaSeconds) {

        cardElapsed += deltaSeconds;
        if (cardElapsed >= cardSeconds) {

            Card = null;

        }

    }

    /// <summary>
    /// 練習の進み方の段階。
    /// </summary>
    private enum Phase {

        /// <summary>
        /// 練習を受けるかの選択を待つ。
        /// </summary>
        Choosing,
        /// <summary>
        /// 位置と操作を戻し、接地を待つ。
        /// </summary>
        Settling,
        /// <summary>
        /// 練習の名前を出す。
        /// </summary>
        Announcing,
        /// <summary>
        /// 説明を読むのを待つ。
        /// </summary>
        Explaining,
        /// <summary>
        /// 説明の後に間を置く。
        /// </summary>
        Pausing,
        /// <summary>
        /// 実際の操作を練習する。
        /// </summary>
        Running,
        /// <summary>
        /// 終えた知らせを出す。
        /// </summary>
        Clearing

    }

}
