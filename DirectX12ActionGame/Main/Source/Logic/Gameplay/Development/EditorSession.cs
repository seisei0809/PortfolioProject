using System.Text.Json;
using Seisei3DActionGame.Application;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;

using Seisei3DActionGame.Editor;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 調整ワールドの寿命、ボスの手動操作、JSON編集と試遊への遷移を接続する。
/// </summary>
internal sealed partial class EditorSession : IDisposable {

    /// <summary>
    /// 既存のゲームの共有環境を保持する。
    /// </summary>
    private readonly GameContext context;
    /// <summary>
    /// 調整対象のJSONを保持する。
    /// </summary>
    private readonly EditorAssetWorkspace workspace;
    /// <summary>
    /// 既存の画面とSceneの遷移先を保持する。
    /// </summary>
    private readonly FrontEndFlow flow;
    /// <summary>
    /// ボスの一覧と編集を許可する項目を保持する。
    /// </summary>
    private readonly EditorWorkshopDefinition definition;
    /// <summary>
    /// 台本を調整する画面とプレビューを保持する。
    /// </summary>
    private readonly EditorCinematicSession cinematics;
    /// <summary>
    /// 攻撃の時間軸の選択と履歴を保持する。
    /// </summary>
    private readonly EditorTimelineEditor attackTimeline = new();
    /// <summary>
    /// 調整ワールドで現在試している攻撃タイムラインを保持する。
    /// </summary>
    private EditorAttackTimelinePreview? attackTimelinePreview;
    /// <summary>
    /// 攻撃の時間軸で指定した時刻を保持する。
    /// </summary>
    private float attackTimelineTime;
    /// <summary>
    /// GUIで予約し、次のUpdateで実行する操作を保持する。
    /// </summary>
    private readonly Queue<Action> pending = new();
    /// <summary>
    /// 接続した調整Sceneを保持する。
    /// </summary>
    private Scene? connected;
    /// <summary>
    /// 操作対象のボスを保持する。
    /// </summary>
    private BossController? boss;
    /// <summary>
    /// 出現中の個体に接続したプレビュー操作を保持する。
    /// </summary>
    private EditorBossPreview? preview;
    /// <summary>
    /// ボスを読み直した後に実行する操作を保持する。
    /// </summary>
    private Action? afterReload;
    /// <summary>
    /// 出現させるボスの番号。-1なら出現させない。
    /// </summary>
    private int spawned = -1;
    /// <summary>
    /// GUIで選んだボスの番号を保持する。
    /// </summary>
    private int selected;
    /// <summary>
    /// 選んだボスの設定ファイルとClipの一覧を保持する。
    /// </summary>
    private EditorFieldCatalog? catalog;
    /// <summary>
    /// プレイヤーの編集できる設定を保持する。
    /// </summary>
    private EditorFieldCatalog? playerCatalog;
    /// <summary>
    /// 編集画面でプレイヤーを選んでいるかを保持する。
    /// </summary>
    private bool editingPlayer;
    /// <summary>
    /// 攻撃単位で設定とタイムラインを絞り込むかを保持する。
    /// </summary>
    private bool editingAttack = true;
    /// <summary>
    /// 選択したボスのProfileから取得した攻撃を保持する。
    /// </summary>
    private BossAttackSettings[] availableAttacks = [];
    /// <summary>
    /// 選んだ攻撃の番号を保持する。
    /// </summary>
    private int attackIndex;
    /// <summary>
    /// 選んだClipの番号を保持する。
    /// </summary>
    private int clipIndex;
    /// <summary>
    /// 選んだ設定ファイルの番号を保持する。
    /// </summary>
    private int fileIndex;
    /// <summary>
    /// 試遊するステージの番号を保持する。
    /// </summary>
    private int stageIndex;
    /// <summary>
    /// 編集項目を表示するページ番号を保持する。
    /// </summary>
    private int fieldPage;
    /// <summary>
    /// 操作・JSON編集・保存試遊のうち、表示する画面を保持する。
    /// </summary>
    private int tab;
    /// <summary>
    /// アニメーションの繰返しを保持する。
    /// </summary>
    private bool loop = true;
    /// <summary>
    /// 再生速度を保持する。
    /// </summary>
    private float speed = 1;
    /// <summary>
    /// 同じ攻撃を繰り返すかを保持する。
    /// </summary>
    private bool repeat;
    /// <summary>
    /// 自動で行動を選ぶかを保持する。
    /// </summary>
    private bool automatic;
    /// <summary>
    /// 変更した直後に再試行するかを保持する。
    /// </summary>
    private bool retryOnChange;
    /// <summary>
    /// プレイヤーを無敵にするかを保持する。
    /// </summary>
    private bool invulnerable = true;
    /// <summary>
    /// F11の押し始めを判定するため直前の状態を保持する。
    /// </summary>
    private bool previousReturn;
    /// <summary>
    /// 読込後のモデルが揃った時に、待機と接地を一度だけ設定したかを保持する。
    /// </summary>
    private bool previewInitialized;
    /// <summary>
    /// 画面へ表示する最後の操作結果を保持する。
    /// </summary>
    private string message = "";
    /// <summary>
    /// 開発用の読込先と既存の画面遷移へ接続する。
    /// </summary>
    /// <param name="context">Core・Scene・入力の共有環境</param>
    /// <param name="defaultScene">共通UIを配置したScene</param>
    /// <param name="workspace">開発側JSONの読込と編集内容</param>
    internal EditorSession(GameContext context, Scene defaultScene, EditorAssetWorkspace workspace) {

        this.context = context;
        this.workspace = workspace;
        flow = defaultScene.GetComponents<FrontEndFlow>().Single();
        definition = DataSerializer.Deserialize<EditorWorkshopDefinition>(workspace.ReadSource("Development/Workshop.json")) ?? throw new InvalidDataException("調整ツールの定義がありません。");
        if (definition.Bosses.Length == 0) {

            throw new InvalidDataException("調整するボスを一体以上定義してください。");

        }

        cinematics = new EditorCinematicSession(context, workspace, definition.Bosses);
        workspace.TransformForRead = (path, text) => path.Equals(EditorWorkshopPage.ScenePath, StringComparison.OrdinalIgnoreCase)
            ? EditorSceneComposition.Compose(text, workspace, spawned >= 0 ? definition.Bosses[spawned] : null)
            : cinematics.ComposeScene(path, text);
        SelectBoss(0);
        playerCatalog = new EditorFieldCatalog(workspace, new EditorBossDefinition { Profile = "Characters/Player.profile.json", Scene = EditorWorkshopPage.ScenePath, Actor = "player" }, definition.EditableFields);

    }

    /// <summary>
    /// Sceneを書き換える操作をFrameの先頭で行い、F11と繰返し再生を処理する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの実時間</param>
    internal void Update(float deltaSeconds) {

        if (flow.DevelopmentServices is not { BootComplete: true } services) {

            return;

        }

        bool key = context.Core.IsKeyDown(KeyCode.F11);
        if (key && !previousReturn && !services.Router.IsLoading && services.CurrentPage != FrontEndPage.Loading) {

            Run(ReturnToWorkshop);

        }

        previousReturn = key;
        if (services.Router.IsLoading) {

            return;

        }

        while (pending.TryDequeue(out Action? action)) {

            Run(action);
            if (services.Router.IsLoading) {

                return;

            }

        }

        if (services.CurrentPage == FrontEndPage.CinematicWorkshop) {

            Run(() => cinematics.Update(deltaSeconds));
            return;

        }

        if (services.CurrentPage != FrontEndPage.Workshop || services.Router.Current is not { } scene) {

            return;

        }

        if (!ReferenceEquals(scene, connected)) {

            connected = scene;
            boss = scene.GetComponents<BossController>().SingleOrDefault();
            preview = boss is null ? null : EditorBossPreviewFactory.Create(boss, definition.Bosses[spawned].IdleClip);

        }

        if (scene.GetComponents<PlayerController>().SingleOrDefault()is { IsRuntimeReady: true } player) {

            player.ExternallyInvulnerable = invulnerable;

        }

        if (boss is { IsRuntimeReady: true } ready && ready.Animator.IsReady) {

            if (!previewInitialized) {

                previewInitialized = true;
                preview!.Initialize();

            }

            if (afterReload is { } action) {

                afterReload = null;
                Run(action);

            }
            else if (repeat && ready.CurrentState is EditorPreviewIdleState) {

                Run(PlayAttack);

            }

        }

        if (attackTimelinePreview is { } timelinePreview) {

            Run(() => timelinePreview.Update(deltaSeconds));
            attackTimelineTime = timelinePreview.Time;

        }

    }

    /// <summary>
    /// ImGuiのFrameが始まった後に、調整用パネルを組み立てる。
    /// </summary>
    internal void Draw() {

        if (flow.DevelopmentServices is not { BootComplete: true } services) {

            context.Core.DrawToolPanel("", []);
            return;

        }

        EditorPanel panel = new("ボス調整 / Editor");
        if (services.Router.IsLoading || services.CurrentPage == FrontEndPage.Loading) {

            panel.Text("ステージを読み込み中です。");
            panel.Draw(context.Core);
            return;

        }
        if (services.CurrentPage == FrontEndPage.CinematicWorkshop) {

            if (message.Length > 0) {

                panel.Text(message);

            }
            panel.Text("未保存: " + workspace.DirtyCount + " ファイル");
            panel.Button("保存", () => pending.Enqueue(Save));
            panel.Button("調整ワールドへ戻る (F11)", () => pending.Enqueue(ReturnToWorkshop));
            cinematics.BuildPanel(panel, services, pending.Enqueue);
            panel.Draw(context.Core);
            return;

        }

        if (services.CurrentPage != FrontEndPage.Workshop) {

            panel.Text("試遊中です。F11で調整ワールドへ戻ります。");
            panel.Button("調整ワールドへ戻る (F11)", () => pending.Enqueue(ReturnToWorkshop));
            panel.Button("JSONの変更を破棄して戻る", () => pending.Enqueue(() => {

                workspace.Revert();
                ReturnToWorkshop();

            }));
            panel.Draw(context.Core);
            return;

        }

        if (message.Length > 0) {

            panel.Text(message);

        }
        panel.Choice("画面", ["配置・再生", "JSON調整", "保存・試遊", "台本調整"], tab, value => {

            tab = value;
            pending.Enqueue(EndAttackTimelinePreview);

        });
        if (tab == 0) {

            panel.Text("ボスを選んで出現させます。ゲーム画面をクリックすると操作でき、Escでパネルに戻ります。");
            panel.Choice("ボス", definition.Bosses.Select(item => item.Name).ToArray(), selected, value => pending.Enqueue(() => SelectBoss(value)));
            panel.Button("出現 / 初期位置へ", () => pending.Enqueue(() => {

                spawned = selected;
                Reload();

            }));
            panel.Button("削除", () => pending.Enqueue(() => {

                spawned = -1;
                repeat = false;
                Reload();

            }));
            panel.Button(context.Core.CursorLocked ? "操作を止める" : "プレイヤーを操作", () => pending.Enqueue(() => context.Core.CursorLocked = !context.Core.CursorLocked));
            panel.Toggle("プレイヤー無敵", invulnerable, value => invulnerable = value);
            panel.Choice("表示", ["通常", "素材の色", "法線", "深度", "影", "影の段"], (int)context.Core.SceneView, value => context.Core.SceneView = (SceneView)value);
            panel.Button("回復・状態をリセット", () => pending.Enqueue(Reload));
            panel.Button("スキルゲージを準備", () => pending.Enqueue(PrepareSkill));
            panel.Choice("プレイヤーの属性", services.Profile.Elements.Select(item => item.DisplayName).ToArray(), services.Profile.Elements.ToList().FindIndex(item => item.Id == services.Element.Id), value => pending.Enqueue(() => {

                services.Element = services.Profile.Elements.ElementAt(value);
                connected?.GetComponents<PlayerController>().SingleOrDefault()?.SelectElement(services.Element.Id);

            }));
            bool ready = boss is { IsRuntimeReady: true } target && target.Animator.IsReady && selected == spawned;
            if (ready) {

                BuildPlayback(panel);

            }

        }

        if (tab == 1) {

            try {

                BuildEditing(panel);

            }
            catch (Exception exception)when (exception is JsonException or IOException or UnauthorizedAccessException) {

                panel.Text("JSONを確認してください: " + exception.Message);

            }

        }

        if (tab == 2) {

            panel.Text("未保存: " + workspace.DirtyCount + " ファイル");
            panel.Button("保存", () => pending.Enqueue(Save));
            panel.Button("変更を破棄・JSONを読み直す", () => pending.Enqueue(() => {

                workspace.Revert();
                SelectBoss(selected);
                Reload();
                message = "JSONを読み直しました。";

            }));
            StageDefinition[] stages = services.Catalog.Stages.Where(item => item.Available).ToArray();
            panel.Choice("試遊するステージ", stages.Select(item => item.Name).ToArray(), stageIndex, value => stageIndex = value);
            panel.Button("ゲーム開始", () => pending.Enqueue(() => {

                Validate();
                context.Core.CursorLocked = true;
                context.Assets.InvalidateDataCache();
                services.Stage = stages[stageIndex];
                services.Navigate(services.Stage.PlayPage);

            }));

        }

        if (tab == 3) {

            cinematics.BuildPanel(panel, services, pending.Enqueue);

        }

        panel.Draw(context.Core);

    }
    /// <summary>
    /// Sceneが破棄される前に台本の再生を終える。
    /// </summary>
    public void Dispose() {

        EndAttackTimelinePreview();
        cinematics.Dispose();
        workspace.TransformForRead = null;

    }



    /// <summary>
    /// 調整ワールドで選択中のボスを操作できるかを取得する。
    /// </summary>
    private bool CanPreviewAttackTimeline => editingAttack && !editingPlayer && spawned == selected &&
        boss is { IsRuntimeReady: true } actor && actor.Animator.IsReady;









}
