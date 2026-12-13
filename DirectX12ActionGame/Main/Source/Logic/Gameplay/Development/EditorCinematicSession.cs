using System.Text.Json;
using Seisei3DActionGame.Application;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Editor;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 台本の選択、ステージへの遷移、編集中のJSONとプレビューの接続を担当する。
/// </summary>
internal sealed class EditorCinematicSession : IDisposable {

    /// <summary>
    /// 台本を調整する場合にも使う時刻・座標・画面効果の設定を保持する。
    /// </summary>
    private static readonly Dictionary<string, string> labels = new() {
        ["duration"] = "長さ（秒）", ["time"] = "時刻（秒）", ["start"] = "始点（秒）", ["end"] = "終点（秒）",
        ["speed"] = "速さ", ["position"] = "座標", ["offset"] = "基準からの距離",
        ["yaw"] = "水平角", ["pitch"] = "上下の傾き", ["roll"] = "左右の傾き",
        ["cut"] = "補間せず切り替える", ["loop"] = "繰り返す", ["startTime"] = "Clip内の開始時刻（秒）",
        ["fieldOfViewFrom"] = "開始時の画角", ["fieldOfViewTo"] = "終了時の画角",
        ["shakeAmplitude"] = "揺れの強さ", ["shakeDelay"] = "揺れの待ち時間", ["shakeSeconds"] = "揺れの長さ",
        ["shakeFrequency"] = "揺れの頻度", ["animationCrossfade"] = "Clip切替の補間秒数",
        ["continueCrossfade"] = "待機Clipへの補間秒数", ["finishedCrossfade"] = "飛行Clipへの補間秒数",
        ["animationsFollowTimeWarp"] = "Clipにも時間の速さを反映",
        ["hidePlayerFairies"] = "周囲の妖精を隠す", ["holdSeconds"] = "停止時間", ["easeSeconds"] = "時間が戻るまでの秒数",
        ["scale"] = "大きさ", ["stop"] = "停止時刻（秒）", ["follow"] = "基準に追従",
        ["layerRotationStep"] = "重ねるごとの角度", ["layers"] = "層ごとの倍率",
        ["count"] = "個数", ["interval"] = "間隔", ["flightSeconds"] = "飛行時間",
        ["radius"] = "半径", ["height"] = "高さ",
        ["nearClip"] = "カメラの近クリップ面", ["farClip"] = "カメラの遠クリップ面"
    };
    /// <summary>
    /// ステージ内の再生と停止に使う共有環境を保持する。
    /// </summary>
    private readonly GameContext context;
    /// <summary>
    /// 保存までメモリ上に置くJSONを保持する。
    /// </summary>
    private readonly EditorAssetWorkspace workspace;
    /// <summary>
    /// エディタで指定できるボスと台本を保持する。
    /// </summary>
    private readonly EditorBossDefinition[] bosses;
    /// <summary>
    /// 開ける台本とその表示名を保持する。
    /// </summary>
    private readonly EditorCinematicDefinition[] entries;
    /// <summary>
    /// 一覧で選んだ台本の番号を保持する。
    /// </summary>
    private int selected;
    /// <summary>
    /// 現在ステージで開いている台本を保持する。
    /// </summary>
    private EditorCinematicDefinition? opened;
    /// <summary>
    /// Sceneの準備完了後に鑑賞するボスを保持する。
    /// </summary>
    private BossController? readyBoss;
    /// <summary>
    /// ステージ内で再生するプレビューを保持する。
    /// </summary>
    private EditorCinematicPreview? preview;
    /// <summary>
    /// 編集項目を台本のトラックごとに整理して保持する。
    /// </summary>
    private IGrouping<string, EditorField>[] tracks = [];
    /// <summary>
    /// 時間軸の操作と編集履歴を保持する。
    /// </summary>
    private readonly EditorTimelineEditor timeline = new();
    /// <summary>
    /// 台本全体の項目を右パネルに表示するかを保持する。
    /// </summary>
    private bool showScriptSettings;
    /// <summary>
    /// ロード完了時に通知を受けるルーターを保持する。
    /// </summary>
    private SceneRouter? router;
    /// <summary>
    /// 台本のSceneをプレビュー用に読み込む際の変更を保持する。
    /// </summary>
    private Func<string, string, string>? composeScene;

    /// <summary>
    /// 開発用の台本一覧を読み込む。
    /// </summary>
    /// <param name="context">共通の実行環境</param>
    /// <param name="workspace">編集するJSON</param>
    /// <param name="bosses">ボスの本体とステージの対応</param>
    internal EditorCinematicSession(GameContext context, EditorAssetWorkspace workspace, EditorBossDefinition[] bosses) {

        this.context = context;
        this.workspace = workspace;
        this.bosses = bosses;
        entries = DataSerializer.Deserialize<EditorCinematicDefinition[]>(workspace.ReadSource("Development/Cinematics.json"));

    }

    /// <summary>
    /// 再生中のステージを離れる前に、プレビューとロードの購読を片付ける。
    /// </summary>
    internal void Close() {

        preview?.Dispose();
        preview = null;
        readyBoss = null;
        opened = null;
        timeline.Clear();
        if (router is not null) {

            router.Loaded -= OnLoaded;
            router = null;

        }
        composeScene = null;

    }
    /// <summary>
    /// プレビュー中のSceneを読む場合だけ配置を組み替える。
    /// </summary>
    /// <param name="path">読もうとしているAsset</param>
    /// <param name="text">編集中の元JSON</param>
    /// <returns>SceneLoaderへ渡すJSON</returns>
    internal string ComposeScene(string path, string text) => composeScene?.Invoke(path, text) ?? text;
    /// <summary>
    /// 起動を終える前に再生と購読を解放する。
    /// </summary>
    public void Dispose() => Close();
    /// <summary>
    /// モデルの準備を待ち、台本の先頭を一時停止した状態で表示する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの実時間</param>
    internal void Update(float deltaSeconds) {

        if (preview is null && readyBoss is { IsRuntimeReady: true } boss && boss.Animator.IsReady && opened is { } entry) {

            readyBoss = null;
            showScriptSettings = false;
            RefreshFields(entry);
            BossCinematicScript script = entry.Read(workspace);
            EditorCinematicPreview starting = new(context, boss, entry);
            try {

                starting.Show(script, 0.0f);
                preview = starting;

            }
            catch {

                starting.Dispose();
                throw;

            }

        }

        preview?.Update(deltaSeconds);

    }
    /// <summary>
    /// 保存する前に参照を展開し、編集が別の台本へ与える影響も検証する。
    /// </summary>
    internal void Validate() {

        foreach (EditorCinematicDefinition entry in entries) {

            _ = entry.Read(workspace);

        }

    }
    /// <summary>
    /// 台本を選び、開いている場合は再生とフレーム編集を並べる。
    /// </summary>
    /// <param name="panel">今のFrameのパネル</param>
    /// <param name="services">ロードと画面遷移の共有先</param>
    /// <param name="enqueue">次のUpdateで実施する操作の登録先</param>
    internal void BuildPanel(EditorPanel panel, FrontEndServices services, Action<Action> enqueue) {

        panel.Choice("台本", entries.Select(entry => entry.Name).ToArray(), selected, value => selected = value);
        panel.Button("台本を開く", () => enqueue(() => Open(services)), entries.Length > 0);
        if (opened is not { } entry || preview is not { Duration: > 0.0f } current) {

            return;

        }

        panel.Text(entry.Name + "  " + entry.Script);
        panel.Button(current.Playing ? "一時停止" : "再生", () => enqueue(() => {

            if (current.Playing) {

                current.Pause();

            }
            else {

                current.Play();

            }

        }));
        panel.Button("先頭へ", () => enqueue(() => Seek(0.0f)));
        panel.Button("前のフレーム", () => enqueue(() => Seek(current.Time - 1.0f / 30.0f)));
        panel.Button("次のフレーム", () => enqueue(() => Seek(current.Time + 1.0f / 30.0f)));
        void Apply(string text, float? time) => ApplyTimeline(entry, text, time);
        panel.DrawTimeline = core => timeline.Draw(core, current.Time, Seek, Apply, enqueue);
        timeline.BuildControls(panel, current.Time, Apply, enqueue);
        panel.Text("右の値は横ドラッグ、Ctrl+クリックで直接入力。");
        panel.Toggle("台本全体の設定", showScriptSettings, value => showScriptSettings = value);
        IEnumerable<EditorField> fields = showScriptSettings
            ? tracks.FirstOrDefault(track => track.Key.Length == 0) ?? Enumerable.Empty<EditorField>()
            : timeline.Selected is { } selectedKey
                ? tracks.FirstOrDefault(track => track.Key == selectedKey.Track.ArrayName)?.Where(field => KeyPointer(field.Pointer) == selectedKey.Pointer) ?? []
                : [];
        foreach (EditorField field in fields) {

            if (field.IsToggle) {

                panel.Toggle(InspectorLabel(field), field.Value != 0, value => enqueue(() => Change(entry, field, value ? 1 : 0)));

            }
            else {

                bool angle = field.Pointer.EndsWith("/yaw", StringComparison.Ordinal) ||
                    field.Pointer.EndsWith("/pitch", StringComparison.Ordinal) || field.Pointer.EndsWith("/roll", StringComparison.Ordinal);
                panel.DragNumber(InspectorLabel(field), field.Value, angle ? 0.5 : 0.01, value => enqueue(() => Change(entry, field, value)));

            }

        }

    }

    /// <summary>
    /// 一覧から台本を選び、共通のロード画面を経由して実ステージを開く。
    /// </summary>
    /// <param name="services">ステージと画面遷移の共有先</param>
    private void Open(FrontEndServices services) {

        EditorCinematicDefinition entry = entries[selected];
        EditorBossDefinition actor = bosses.Single(item => item.Actor == entry.Actor);
        _ = entry.Read(workspace);
        Close();
        opened = entry;
        router = services.Router;
        router.Loaded += OnLoaded;
        composeScene = (path, text) => path.Equals(actor.Scene, StringComparison.OrdinalIgnoreCase)
            ? EditorSceneComposition.ComposeCinematic(text, entry, actor, bosses) : text;
        services.CinematicPreviewScene = actor.Scene;
        context.Assets.InvalidateDataCache();
        router.Begin(actor.Scene);
        services.Navigate(FrontEndPage.CinematicWorkshop);

    }
    /// <summary>
    /// 読み込んだSceneで自動行動を外し、モデルが準備できるまで開始を待つ。
    /// </summary>
    /// <param name="scene">今回の台本の実ステージ</param>
    private void OnLoaded(Scene scene) {

        BossController boss = scene.GetComponents<BossController>().Single(item => item.GameObject.ActiveInHierarchy);
        string idle = bosses.Single(item => item.Actor == opened!.Actor).IdleClip;
        boss.IdleOverride = new EditorPreviewIdleState(idle, airborne: true);
        readyBoss = boss;

    }
    /// <summary>
    /// JSONを再読込し、同じステージ上で任意の時刻を表示する。
    /// </summary>
    /// <param name="time">表示する台本時刻</param>
    private void Seek(float time) {

        EditorCinematicDefinition entry = opened!;
        preview!.Show(entry.Read(workspace), time);

    }
    /// <summary>
    /// 値を検証してからメモリ上の台本へ反映し、同じ時刻を撮り直す。
    /// </summary>
    /// <param name="entry">編集中の台本</param>
    /// <param name="field">変更する値</param>
    /// <param name="value">変更後の値</param>
    private void Change(EditorCinematicDefinition entry, EditorField field, double value) {

        string source = workspace.ReadSource(entry.Script);
        timeline.Commit(EditorJsonDocument.Patch(source, field, value), null, (text, time) => ApplyTimeline(entry, text, time), field.Pointer);

    }
    /// <summary>
    /// 時間軸の変更を検証して保持し、同じSceneで該当する画を表示する。
    /// </summary>
    /// <param name="entry">編集中の台本</param>
    /// <param name="text">採用する候補</param>
    /// <param name="time">操作直後に表示する時刻。未指定なら今の時刻</param>
    private void ApplyTimeline(EditorCinematicDefinition entry, string text, float? time) {

        workspace.Edit(entry.Script, _ => text, candidate => _ = entry.Read(workspace, candidate));
        RefreshFields(entry);
        Seek(time ?? preview!.Time);

    }
    /// <summary>
    /// JSON上の順序を保ち、編集項目をトラックごとにまとめる。
    /// </summary>
    /// <param name="entry">現在開いている台本</param>
    private void RefreshFields(EditorCinematicDefinition entry) {

        string text = workspace.ReadSource(entry.Script);
        timeline.Bind(entry.Script, text, GameplayTimelineTracks.Cinematic);
        tracks = EditorSettingFields.Read(text, labels, damageFile: false)
            .GroupBy(field => TrackName(field.Pointer)).ToArray();

    }
    /// <summary>
    /// JSON上の座標を、編集する対象と軸が分かる名前で表示する。
    /// </summary>
    /// <param name="field">表示するキーの値</param>
    /// <returns>右パネルのラベル</returns>
    private static string InspectorLabel(EditorField field) {

        string label = field.Label.Split("  ", 2)[0];
        string[] path = field.Pointer.Split('/');
        string suffix = path.Length > 4 ? path[3] switch {
            "eyeFrom" => "カメラ始点",
            "eyeTo" => "カメラ終点",
            "lookFrom" => "注視点の始点",
            "lookTo" => "注視点の終点",
            _ => ""
        } : "";
        if (path.Length >= 5 && path[^2] is "position" or "offset" && path[^1] is "0" or "1" or "2") {

            string axis = "XYZ"[path[^1][0] - '0'].ToString();
            if (suffix.Length > 0) {

                return $"{suffix} {axis}";

            }
            return path.Length > 5 ? $"{label} {axis}  {string.Join('/', path.Skip(3).SkipLast(2))}" : $"{label} {axis}";

        }
        return suffix.Length > 0 ? $"{suffix} {label}" : label;

    }
    /// <summary>
    /// トラックのJSONキーを取得する。
    /// </summary>
    /// <param name="pointer">値を指すJSON Pointer</param>
    /// <returns>最上位のキー。台本全体の設定は空文字</returns>
    private static string TrackName(string pointer) {

        string[] parts = pointer.Split('/');
        return parts.Length > 3 ? parts[1] : "";

    }
    /// <summary>
    /// 同じキーフレームに属する値をまとめるための位置を取得する。
    /// </summary>
    /// <param name="pointer">値を指すJSON Pointer</param>
    /// <returns>配列の番号までのJSON Pointer</returns>
    private static string KeyPointer(string pointer) => string.Join('/', pointer.Split('/').Take(3));

}
