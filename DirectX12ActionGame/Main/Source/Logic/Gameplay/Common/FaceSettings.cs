using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 表情・まばたき・行動との対応をJSONで定義する。
/// </summary>
public sealed class FaceSettings : IValidatable {

    /// <summary>
    /// 表情ごとのMorphとWeightを取得または設定する。
    /// </summary>
    public Dictionary<string, Dictionary<string, float>> Expressions { get; set; } = [];
    /// <summary>
    /// 状態の参照キーと表情名の対応を取得または設定する。
    /// </summary>
    public Dictionary<string, string> States { get; set; } = [];
    /// <summary>
    /// まばたき用の左右のMorph名を取得または設定する。
    /// </summary>
    public string[] BlinkMorph { get; set; } = [];
    /// <summary>
    /// まばたき間隔の最小・最大秒を取得または設定する。
    /// </summary>
    public float[] BlinkIntervalSeconds { get; set; } = [];
    /// <summary>
    /// まばたき1回の秒数を取得または設定する。
    /// </summary>
    public float BlinkSeconds { get; set; }
    /// <summary>
    /// 表情へ切り替える秒数を取得または設定する。
    /// </summary>
    public float FadeInSeconds { get; set; }
    /// <summary>
    /// neutralへ戻る秒数を取得または設定する。
    /// </summary>
    public float FadeOutSeconds { get; set; }
    /// <summary>
    /// まばたきを停止する表情名を取得または設定する。
    /// </summary>
    public string[] ClosedExpressions { get; set; } = [];
    /// <summary>
    /// 無表情への復帰に使う表情IDを取得または設定する。
    /// </summary>
    public string NeutralExpression { get; set; } = string.Empty;
    /// <summary>
    /// 表情と数値のSchemaを検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    public void Validate(string path) {

        SettingsValidation.NotNull(Expressions, path + ".expressions", "表情の設定を指定してください。");
        SettingsValidation.Text(NeutralExpression, path + ".neutralExpression");
        SettingsValidation.Require(Expressions.ContainsKey(NeutralExpression), path + ".neutralExpression", "表情が見つかりません。");
        SettingsValidation.NotNull(States, path + ".states", "状態を指定してください。");
        SettingsValidation.NotNull(BlinkMorph, path + ".blinkMorph", "モーフの対象を指定してください。");
        SettingsValidation.Require(BlinkMorph.Length > 0 && !BlinkMorph.Any(string.IsNullOrWhiteSpace) && BlinkMorph.Distinct().Count() == BlinkMorph.Length,
            path + ".blinkMorph", "空でない名前を重複させずに指定してください。");
        SettingsValidation.NotNull(BlinkIntervalSeconds, path + ".blinkIntervalSeconds", "二つの値を指定してください。");
        SettingsValidation.Require(BlinkIntervalSeconds.Length == 2, path + ".blinkIntervalSeconds", "二つの値を指定してください。");
        SettingsValidation.Number(BlinkIntervalSeconds[0], path + ".blinkIntervalSeconds", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Number(BlinkIntervalSeconds[1], path + ".blinkIntervalSeconds", BlinkIntervalSeconds[0]);
        SettingsValidation.Number(BlinkSeconds, path + ".blinkSeconds", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Number(FadeInSeconds, path + ".fadeInSeconds", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Number(FadeOutSeconds, path + ".fadeOutSeconds", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.NotNull(ClosedExpressions, path + ".closedExpressions", "閉じた状態の表情を指定してください。");

        foreach ((string name, Dictionary<string, float> weights) in Expressions) {

            SettingsValidation.Text(name, path + ".expressions");
            SettingsValidation.NotNull(weights, path + ".expressions." + name, "抽選の重みを指定してください。");
            SettingsValidation.Require(weights.Count + BlinkMorph.Count(m => !weights.ContainsKey(m)) <= 8,
                path + ".expressions." + name, "まばたきを含め、対象は8個以下にしてください。");

            foreach ((string key, float value) in weights) {

                SettingsValidation.Text(key, path + ".expressions." + name);
                SettingsValidation.Number(value, path + ".expressions." + name, 0.0f, 1.0f);

            }

        }

        // 切替元・先とまばたきの和集合が既存GPUの8 Slotに収まることを確認する。
        foreach (Dictionary<string, float> from in Expressions.Values) {

            foreach (Dictionary<string, float> to in Expressions.Values) {

                SettingsValidation.Require(from.Keys.Concat(to.Keys).Concat(BlinkMorph).Distinct().Count() <= 8, path,
                    "表情の切り替えに使うモーフは、まばたきを含めて8個以下にしてください。");

            }

        }

        foreach (string expression in States.Values.Concat(ClosedExpressions)) {

            RequireExpression(expression, path);

        }

    }
    /// <summary>
    /// 指定した表情名が登録されていることを確認する。
    /// </summary>
    /// <param name = "expression">face.expressionsに登録された表情id</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    public void RequireExpression(string expression, string path) {

        if (!Expressions.ContainsKey(expression)) {

            throw new InvalidDataException(path + ": 表情が見つかりません: " + expression + "。指定できる値: " + string.Join(", ",
                Expressions.Keys));

        }

    }
    /// <summary>
    /// 実際にImportされたMorph名と全表情を照合する。
    /// </summary>
    /// <param name = "names">Modelから取得したMorph名の一覧</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    public void ValidateMorphs(IReadOnlyCollection<string> names, string path) {

        foreach (string morph in Expressions.Values.SelectMany(w => w.Keys).Concat(BlinkMorph).Distinct()) {

            if (!names.Contains(morph)) {

                throw new InvalidDataException(path + ": モーフが見つかりません: " + morph + "。指定できる値: " + string.Join(", ", names));

            }

        }

    }
    /// <summary>
    /// イベントと到着時のイベントの表情参照を照合する。
    /// </summary>
    /// <param name = "events">検証するTimelineイベントの一覧</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    public void ValidateEvents(IEnumerable<TimelineEvent> events, string path) {

        foreach (TimelineEvent value in events) {

            if (value is FaceTimelineEvent face) {

                RequireExpression(face.Expression, path);

            }

            ValidateEvents(value.FinalEvents, path);

        }

    }

}

