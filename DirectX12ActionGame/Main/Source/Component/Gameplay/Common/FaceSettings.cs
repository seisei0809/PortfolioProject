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

        if (Expressions is null || string.IsNullOrWhiteSpace(NeutralExpression) || !Expressions.ContainsKey(NeutralExpression) || States is null || BlinkMorph is null || BlinkMorph.Length == 0 || BlinkMorph.Any(string.IsNullOrWhiteSpace) || BlinkMorph.Distinct().Count() != BlinkMorph.Length || BlinkIntervalSeconds is null || BlinkIntervalSeconds.Length != 2 || BlinkIntervalSeconds.Any(v => !float.IsFinite(v) || v <= 0) || BlinkIntervalSeconds[1] < BlinkIntervalSeconds[0] || !float.IsFinite(BlinkSeconds) || BlinkSeconds <= 0 || !float.IsFinite(FadeInSeconds) || FadeInSeconds <= 0 || !float.IsFinite(FadeOutSeconds) || FadeOutSeconds <= 0 || ClosedExpressions is null) {

            throw new InvalidDataException(path + ": face schema or times are invalid.");

        }

        foreach ((string name, Dictionary<string, float> weights)in Expressions) {

            if (string.IsNullOrWhiteSpace(name) || weights is null || weights.Count + BlinkMorph.Count(m => !weights.ContainsKey(m)) > 8 || weights.Any(w => string.IsNullOrWhiteSpace(w.Key) || !float.IsFinite(w.Value) || w.Value < 0 || w.Value > 1)) {

                throw new InvalidDataException(path + ": face.expressions." + name + " requires weights [0,1] and at most 8 targets including blink.");

            }

        }

        // 切替元・先とまばたきの和集合が既存GPUの8 Slotに収まることを確認する。
        foreach (Dictionary<string, float> from in Expressions.Values) {

            foreach (Dictionary<string, float> to in Expressions.Values) {

                if (from.Keys.Concat(to.Keys).Concat(BlinkMorph).Distinct().Count() > 8) {

                    throw new InvalidDataException(path + ": expression transitions require at most 8 morph targets including blink.");

                }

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

            throw new InvalidDataException(path + ": expression not found: " + expression + ". Available: " + string.Join(", ", Expressions.Keys));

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

                throw new InvalidDataException(path + ": Morph not found: " + morph + ". Available: " + string.Join(", ", names));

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

