namespace Seisei3DActionGame.Data;

/// <summary>
/// 項目IDと長さ付きの値を保存し、必要な項目だけを型別に読み込む。
/// </summary>
internal sealed class BinaryFieldSet {

    /// <summary>
    /// 一組で受け付ける最大項目数を保持する。
    /// </summary>
    private const int MaximumFields = 10000;
    /// <summary>
    /// 一つの値が占有できる最大バイト数を保持する。
    /// </summary>
    private const int MaximumValueBytes = 4 * 1024 * 1024;
    /// <summary>
    /// 項目IDに使える最大文字数を保持する。
    /// </summary>
    private const int MaximumIdLength = MaximumValueBytes;
    /// <summary>
    /// 項目IDごとの未解釈の値を保持する。
    /// </summary>
    private readonly Dictionary<string, byte[]> values = new(StringComparer.Ordinal);

    /// <summary>
    /// 保存されている項目IDの一覧を取得する。
    /// </summary>
    internal IEnumerable<string> Ids => values.Keys;

    /// <summary>
    /// 型別の書込処理で値を作り、重複しない項目IDへ登録する。
    /// </summary>
    /// <param name="id">追加後も変更しない項目ID</param>
    /// <param name="write">値を書き込む処理</param>
    internal void Add(string id, Action<BinaryWriter> write) {

        AddValue(id, BinaryDataSerializer.Serialize(write));

    }
    /// <summary>
    /// 指定した項目だけを解釈し、項目がなければ既定値を返す。
    /// </summary>
    /// <typeparam name="T">項目の型</typeparam>
    /// <param name="id">読み込む項目ID</param>
    /// <param name="fallback">項目がない場合の値</param>
    /// <param name="read">値を読み込む処理</param>
    /// <returns>保存値または既定値</returns>
    internal T Read<T>(string id, T fallback, Func<BinaryReader, T> read) =>
        values.TryGetValue(id, out byte[]? value) ? BinaryDataSerializer.Deserialize(value, read) : fallback;
    /// <summary>
    /// 必須項目の値を解釈し、欠落していれば拒否する。
    /// </summary>
    /// <typeparam name="T">項目の型</typeparam>
    /// <param name="id">読み込む項目ID</param>
    /// <param name="read">値を読み込む処理</param>
    /// <returns>復元した値</returns>
    internal T Read<T>(string id, Func<BinaryReader, T> read) => values.TryGetValue(id, out byte[]? value)
        ? BinaryDataSerializer.Deserialize(value, read) : throw new InvalidDataException($"保存項目がありません: {id}");
    /// <summary>
    /// 項目ID順に件数とID、値の長さ、値を出力する。
    /// </summary>
    /// <param name="writer">出力先</param>
    internal void WriteTo(BinaryWriter writer) {

        writer.Write(values.Count);
        foreach (var field in values.OrderBy(item => item.Key, StringComparer.Ordinal)) {

            writer.Write(field.Key);
            writer.Write(field.Value.Length);
            writer.Write(field.Value);

        }

    }
    /// <summary>
    /// 件数と長さを検証し、未知の値も解釈せずに項目単位で読み込む。
    /// </summary>
    /// <param name="reader">入力元</param>
    /// <returns>IDで参照できる項目の組</returns>
    internal static BinaryFieldSet ReadFrom(BinaryReader reader) {

        int count = reader.ReadInt32();
        if (count is < 0 or > MaximumFields) {

            throw new InvalidDataException("保存項目の数が不正です。");

        }
        BinaryFieldSet fields = new();
        for (int index = 0; index < count; ++index) {

            string id = reader.ReadString();
            int length = reader.ReadInt32();
            if (length < 0 || length > MaximumValueBytes || length > reader.BaseStream.Length - reader.BaseStream.Position) {

                throw new InvalidDataException("保存項目の長さが不正です。");

            }
            fields.AddValue(id, reader.ReadBytes(length));

        }
        return fields;

    }

    /// <summary>
    /// IDと値の上限を検証し、重複する項目を拒否する。
    /// </summary>
    /// <param name="id">保存項目ID</param>
    /// <param name="value">項目のバイナリ</param>
    private void AddValue(string id, byte[] value) {

        if (string.IsNullOrWhiteSpace(id) || id.Length > MaximumIdLength || value.Length > MaximumValueBytes || values.Count >= MaximumFields || !values.TryAdd(id,
            value)) {

            throw new InvalidDataException("保存項目が不正か、識別子が重複しています。");

        }

    }

}
