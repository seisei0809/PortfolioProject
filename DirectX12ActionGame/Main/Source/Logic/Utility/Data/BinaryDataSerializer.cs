using System.Text;

namespace Seisei3DActionGame.Data;

/// <summary>
/// 型別の保存処理へBinaryReaderとBinaryWriterを渡し、欠損や余剰データを検出する。
/// </summary>
internal static class BinaryDataSerializer {

    /// <summary>
    /// 不正なUTF-8を既定文字へ置き換えず検出する文字コードを保持する。
    /// </summary>
    private static readonly UTF8Encoding Encoding = new(false, true);

    /// <summary>
    /// 型別の書き込み処理からバイナリを作る。
    /// </summary>
    /// <param name="write">保存する項目を順に書く処理</param>
    /// <returns>保存項目を格納したバイナリ</returns>
    internal static byte[] Serialize(Action<BinaryWriter> write) {

        using MemoryStream stream = new();
        using (BinaryWriter writer = new(stream, Encoding, leaveOpen: true)) {

            write(writer);

        }
        return stream.ToArray();

    }
    /// <summary>
    /// 型別の読込処理を呼び、途中欠損や未解釈の末尾を拒否する。
    /// </summary>
    /// <typeparam name="T">読込結果の型</typeparam>
    /// <param name="data">保存されたバイナリ</param>
    /// <param name="read">保存項目を順に読む処理</param>
    /// <returns>読み込んだ値</returns>
    internal static T Deserialize<T>(byte[] data, Func<BinaryReader, T> read) {

        try {

            using MemoryStream stream = new(data, writable: false);
            using BinaryReader reader = new(stream, Encoding);
            T value = read(reader);
            if (stream.Position != stream.Length) {

                throw new InvalidDataException("保存項目の末尾に想定外のデータがあります。");

            }
            return value;

        }
        catch (Exception exception) when (exception is DecoderFallbackException or FormatException or ArgumentException) {

            throw new InvalidDataException("保存されたバイナリデータが不正です。", exception);

        }

    }

}
