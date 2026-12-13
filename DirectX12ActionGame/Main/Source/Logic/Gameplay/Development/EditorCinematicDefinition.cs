using System.Numerics;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Editor;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 台本の保存先と、鑑賞を始めるためのステージ上の配置を指定する。
/// </summary>
internal sealed class EditorCinematicDefinition {

    /// <summary>
    /// 一覧の表示名を取得または設定する。
    /// </summary>
    public string Name { get; set; } = "";
    /// <summary>
    /// Workshop.jsonで定義したボスのActor IDを取得または設定する。
    /// </summary>
    public string Actor { get; set; } = "";
    /// <summary>
    /// Assetsからの台本の相対パスを取得または設定する。
    /// </summary>
    public string Script { get; set; } = "";
    /// <summary>
    /// 開始時のプレイヤーの足元を台本の座標系で取得または設定する。未指定ならSceneの配置を使う。
    /// </summary>
    public float[]? PlayerStart { get; set; }
    /// <summary>
    /// 開始時のボスの足元を台本の座標系で取得または設定する。未指定ならSceneの配置を使う。
    /// </summary>
    public float[]? BossStart { get; set; }
    /// <summary>
    /// 台本に開始時の指定がない場合にボスが取る姿勢を取得または設定する。
    /// </summary>
    public string? BossStartClip { get; set; }
    /// <summary>
    /// 台本に開始時の指定がない場合にプレイヤーが取る姿勢を取得または設定する。
    /// </summary>
    public string? PlayerStartClip { get; set; }
    /// <summary>
    /// ボスにSerializeFieldで渡した広場の座標系を使うかを取得または設定する。
    /// </summary>
    public bool UseArenaFrame { get; set; }
    /// <summary>
    /// 最初から表示する舞台装置のScene IDを取得または設定する。
    /// </summary>
    public string[] Show { get; set; } = [];
    /// <summary>
    /// 最初から隠す舞台装置のScene IDを取得または設定する。
    /// </summary>
    public string[] Hide { get; set; } = [];
    /// <summary>
    /// ドラゴンの登場で使う飛行台本の書式かを取得または設定する。
    /// </summary>
    public bool DragonIntro { get; set; }

    /// <summary>
    /// 台本が参照するステージの原点と正面を取得する。
    /// </summary>
    /// <param name="boss">今回の台本に登場するボス</param>
    /// <returns>台本の経路やカメラが参照する原点と正面</returns>
    internal (Vector3 Origin, Vector3 Forward) Frame(BossController boss) => (UseArenaFrame, boss) switch {
        (false, _) => (Vector3.Zero, Vector3.UnitZ),
        (true, DemonKingBossController king) => (king.ArenaCenter, king.ArenaForward),
        (true, DemonGodBossController god) => (god.ArenaCenter, god.ArenaForward),
        _ => throw new InvalidDataException($"広場の座標系を参照できない台本です。{Script}")
    };

    /// <summary>
    /// 編集中のJSONを検証し、共通の再生機構へ渡すトラックを取得する。
    /// </summary>
    /// <param name="workspace">参照先のJSONを読む場所</param>
    /// <param name="candidate">編集中の値を採用する前に確認する候補</param>
    /// <returns>検証された再生用台本</returns>
    internal BossCinematicScript Read(EditorAssetWorkspace workspace, string? candidate = null) {

        using JsonAssetResolver resolver = new(path => candidate is not null && path.Equals(Script, StringComparison.OrdinalIgnoreCase)
            ? candidate : workspace.ReadSource(path));
        DataNode root = new(resolver.Read(Script));
        if (!DragonIntro) {

            BossCinematicScript script = DataSerializer.Deserialize<BossCinematicScript>(root)
                ?? throw new InvalidDataException($"台本が空です。{Script}");
            script.Validate(Script);
            return script;

        }

        DragonIntroSettings intro = DataSerializer.Deserialize<DragonIntroSettings>(root)
            ?? throw new InvalidDataException($"台本が空です。{Script}");
        intro.Validate(Script);
        return new BossCinematicScript {
            Duration = intro.Duration,
            Dragon = intro.Flight,
            DragonAnimations = intro.Animations,
            Shots = intro.Shots,
            TimeWarp = intro.TimeWarp,
            ScreenCues = intro.ScreenCues,
            AnimationCrossfade = intro.AnimationCrossfade,
            ContinueClip = intro.FinishedCrossfade >= 0.0f ? intro.HoverAnimation : string.Empty,
            ContinueCrossfade = Math.Max(0.0f, intro.FinishedCrossfade)
        };

    }
    /// <summary>
    /// 開始配置の座標に有限のX・Y・Zが揃っているかを確認する。
    /// </summary>
    /// <param name="values">Sceneの座標と同じ順に並ぶX・Y・Z</param>
    internal static void ValidatePosition(float[] values) {

        if (values.Length != 3 || !values.All(float.IsFinite)) {

            throw new InvalidDataException("台本プレビューの座標にはX・Y・Zの有限値を指定してください。");

        }

    }

}
