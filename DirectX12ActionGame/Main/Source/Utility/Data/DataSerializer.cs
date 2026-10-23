using Seisei3DActionGame.Data;
using System.Text.Json;
using System.Text.Json.Serialization;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Data;

/// <summary>
/// ゲームのデータ（Profile、Timeline、Effect設定、Sceneなど）を読み書きする窓口。 JSON Libraryの差し替えに備え、Data層の外ではSystem.Text.Jsonを直接使わない。 設定は1か所に集め、名前の大文字小文字を区別せず、列挙値は文字列、コメントと末尾のカンマを許可する。
/// </summary>
public static class DataSerializer {

    /// <summary>
    /// 読み込み用の共通設定を保持する。
    /// </summary>
    private static JsonSerializerOptions? s_options;
    /// <summary>
    /// 書き出し用の共通設定を保持する。読みやすいように字下げする。
    /// </summary>
    private static JsonSerializerOptions? s_writeOptions;
    /// <summary>
    /// 起動時に登録された型付きConverterを保持する。Optionsを作った後は変更できない。
    /// </summary>
    private static readonly List<JsonConverter> s_extraConverters = [];

    /// <summary>
    /// 木として読む時の設定を取得する。
    /// </summary>
    internal static JsonDocumentOptions DocumentOptions { get; } = new() {

        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true

    };

    /// <summary>
    /// 読み込み用の共通設定を取得する。最初の利用時に作る。
    /// </summary>
    private static JsonSerializerOptions ReadOptions => s_options ??= CreateOptions(indented: false);
    /// <summary>
    /// 書き出し用の共通設定を取得する。最初の利用時に作る。
    /// </summary>
    private static JsonSerializerOptions WriteOptions => s_writeOptions ??= CreateOptions(indented: true);

    /// <summary>
    /// 読み込み・書き出しを始める前に、種類表を使うConverterを登録する。
    /// </summary>
    /// <param name = "converters">データ読込の窓口へ追加するConverter</param>
    public static void ConfigureConverters(IEnumerable<JsonConverter> converters) {

        if (s_options is not null || s_writeOptions is not null) {

            throw new InvalidOperationException("DataSerializer converters must be configured before the first read or write.");

        }

        s_extraConverters.AddRange(converters);

    }
    /// <summary>
    /// Pack内PathのデータをT型として読み込む。空のデータや解析できないデータは、Pathつきの例外にする。
    /// </summary>
    /// <param name = "assets">Pack内のAssetと描画Resourceの取得口</param>
    /// <param name = "packPath">Asset PackのFile Path</param>
    /// <returns>読み込んだ値</returns>
    public static T Load<T>(AssetManager assets, string packPath) {

        ArgumentNullException.ThrowIfNull(assets);
        return Deserialize<T>(assets.ReadText(packPath), packPath);

    }
    /// <summary>
    /// Pack内PathのデータをT型として読み込む。
    /// </summary>
    /// <param name = "assets">Pack内のAssetと描画Resourceの取得口</param>
    /// <param name = "packPath">Asset PackのFile Path</param>
    /// <returns>読み込んだ値</returns>
    public static T Load<T>(CoreAssetReader assets, string packPath) {

        ArgumentNullException.ThrowIfNull(assets);
        return Deserialize<T>(assets.ReadText(packPath), packPath);

    }
    /// <summary>
    /// Pack内Pathのデータを木として読み込む。
    /// </summary>
    /// <param name = "assets">Pack内のAssetと描画Resourceの取得口</param>
    /// <param name = "packPath">Asset PackのFile Path</param>
    /// <returns>木の根</returns>
    public static DataNode LoadNode(AssetManager assets, string packPath) {

        ArgumentNullException.ThrowIfNull(assets);
        return ParseNode(assets.ReadText(packPath), packPath);

    }
    /// <summary>
    /// Pack内Pathのデータを木として読み込む。
    /// </summary>
    /// <param name = "assets">Pack内のAssetと描画Resourceの取得口</param>
    /// <param name = "packPath">Asset PackのFile Path</param>
    /// <returns>木の根</returns>
    public static DataNode LoadNode(CoreAssetReader assets, string packPath) {

        ArgumentNullException.ThrowIfNull(assets);
        return ParseNode(assets.ReadText(packPath), packPath);

    }
    /// <summary>
    /// 文字列をT型として読み込む。
    /// </summary>
    /// <param name = "text">解析または表示する文字列</param>
    /// <returns>読み込んだ値</returns>
    public static T Deserialize<T>(string text) => Deserialize<T>(text, "text");
    /// <summary>
    /// ストリームをT型として読み込む。
    /// </summary>
    /// <param name = "stream">JSONを読み取る入力Stream</param>
    /// <param name = "source">命中情報または描画Poseの取得元</param>
    /// <returns>読み込んだ値</returns>
    public static T Deserialize<T>(Stream stream, string source) {

        try {

            return DataValidation.Required(JsonSerializer.Deserialize<T>(stream, ReadOptions), $"Data is empty: {source}");

        }
        catch (JsonException exception) {

            throw new InvalidDataException($"Data is invalid: {source} ({exception.Message})", exception);

        }

    }
    /// <summary>
    /// 木をT型へ変換する。
    /// </summary>
    /// <param name = "node">Scene JSONの読み込み対象Node</param>
    /// <returns>変換した値。nullなら既定値</returns>
    public static T? Deserialize<T>(DataNode node) {

        try {

            return node.Element.Deserialize<T>(ReadOptions);

        }
        catch (JsonException exception) {

            throw new InvalidDataException($"Data is invalid ({exception.Message})", exception);

        }

    }
    /// <summary>
    /// 木を実行時に決まる型へ変換する。Componentの保存項目の読み込みに使う。
    /// </summary>
    /// <param name = "node">Scene JSONの読み込み対象Node</param>
    /// <param name = "type">変換先の型</param>
    /// <returns>変換した値</returns>
    public static object? Deserialize(DataNode node, Type type) {

        try {

            return node.Element.Deserialize(type, ReadOptions);

        }
        catch (JsonException exception) {

            throw new InvalidDataException($"Data is invalid ({exception.Message})", exception);

        }

    }
    /// <summary>
    /// 値を文字列へ書き出す。
    /// </summary>
    /// <param name = "value">変換する値</param>
    /// <returns>JSON文字列</returns>
    public static string Serialize<T>(T value) => JsonSerializer.Serialize(value, WriteOptions);
    /// <summary>
    /// 実行時の型で値を文字列へ書き出す。名前と値を持つ辞書や配列を入れ子にした値もそのまま書き出せる。
    /// </summary>
    /// <param name = "value">変換する値</param>
    /// <param name = "type">変換先の型</param>
    /// <returns>JSON文字列</returns>
    public static string Serialize(object? value, Type type) => JsonSerializer.Serialize(value, type, WriteOptions);
    /// <summary>
    /// 文字列を木として読み込む。
    /// </summary>
    /// <param name = "text">解析または表示する文字列</param>
    /// <returns>木の根</returns>
    public static DataNode Parse(string text) => DataNode.Parse(text);

    /// <summary>
    /// 共通の設定を作る。
    /// </summary>
    /// <param name = "indented">JSONを字下げして保存するか</param>
    /// <returns>設定</returns>
    private static JsonSerializerOptions CreateOptions(bool indented) {

        JsonSerializerOptions options = new() {

            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            WriteIndented = indented

        };
        options.Converters.Add(new JsonStringEnumConverter());
        foreach (JsonConverter converter in s_extraConverters) {

            options.Converters.Add(converter);

        }

        return options;

    }
    /// <summary>
    /// 文字列をT型として読み込む。解析に失敗した場合はPathつきの例外にする。
    /// </summary>
    /// <param name = "text">解析または表示する文字列</param>
    /// <param name = "source">命中情報または描画Poseの取得元</param>
    /// <returns>読み込んだ値</returns>
    private static T Deserialize<T>(string text, string source) {

        try {

            return DataValidation.Required(JsonSerializer.Deserialize<T>(text, ReadOptions), $"Data is empty: {source}");

        }
        catch (JsonException exception) {

            throw new InvalidDataException($"Data is invalid: {source} ({exception.Message})", exception);

        }

    }
    /// <summary>
    /// 文字列を木として読み込む。解析に失敗した場合はPathつきの例外にする。
    /// </summary>
    /// <param name = "text">解析または表示する文字列</param>
    /// <param name = "source">命中情報または描画Poseの取得元</param>
    /// <returns>木の根</returns>
    private static DataNode ParseNode(string text, string source) {

        try {

            return DataNode.Parse(text);

        }
        catch (JsonException exception) {

            throw new InvalidDataException($"Data is invalid: {source} ({exception.Message})", exception);

        }

    }

}
