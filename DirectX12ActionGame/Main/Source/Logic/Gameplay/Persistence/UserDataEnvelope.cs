using System.Security.Cryptography;
using System.Text;

namespace Seisei3DActionGame.Data;

/// <summary>
/// 保存バイナリへXOR難読化と整合性検査を加える。暗号化や不正対策の境界には使わない。
/// </summary>
internal static class UserDataEnvelope {

    /// <summary>
    /// 保存形式を識別する固定値を保持する。
    /// </summary>
    private const uint Magic = 0x31444345;
    /// <summary>
    /// このEnvelopeが読み書きする形式番号を保持する。
    /// </summary>
    private const byte Version = 1;
    /// <summary>
    /// 一回の保存で受け付ける最大バイト数を保持する。
    /// </summary>
    private const int MaximumPayloadBytes = 4 * 1024 * 1024;
    /// <summary>
    /// 保存ごとのXORの並びを変えるNonceの長さを保持する。
    /// </summary>
    private const int NonceBytes = 16;
    /// <summary>
    /// HMAC-SHA256の検査値の長さを保持する。
    /// </summary>
    private const int TagBytes = 32;
    /// <summary>
    /// アプリへ組み込む難読化用の鍵を保持する。利用者の秘密情報には使用しない。
    /// </summary>
    private static readonly byte[] Key = SHA256.HashData(Encoding.UTF8.GetBytes("ECREVIA/UserData/Format1"));

    /// <summary>
    /// 保存項目のバイナリを難読化し、保存値名を含めた検査値を付ける。
    /// </summary>
    /// <param name="name">保存値名</param>
    /// <param name="payload">型別に直列化したバイナリ</param>
    /// <returns>レジストリへ書くバイナリ</returns>
    internal static byte[] Encode(string name, byte[] payload) {

        if (payload.Length > MaximumPayloadBytes) {

            throw new InvalidDataException("保存データが大きすぎます。");

        }
        byte[] nonce = RandomNumberGenerator.GetBytes(NonceBytes);
        byte[] body = BinaryDataSerializer.Serialize(writer => {

            writer.Write(Magic);
            writer.Write(Version);
            writer.Write(nonce);
            writer.Write(payload.Length);
            writer.Write(Xor(payload, nonce));

        });
        return [.. body, .. Tag(name, body)];

    }
    /// <summary>
    /// 整合性と形式を検証してから、元の保存バイナリを取り出す。
    /// </summary>
    /// <param name="name">読込先の保存値名</param>
    /// <param name="envelope">レジストリに保存されたバイナリ</param>
    /// <returns>型別の読込へ渡すバイナリ</returns>
    internal static byte[] Decode(string name, byte[] envelope) {

        const int headerBytes = sizeof(uint) + sizeof(byte) + NonceBytes + sizeof(int);
        if (envelope.Length < headerBytes + TagBytes || envelope.Length > headerBytes + MaximumPayloadBytes + TagBytes) {

            throw new InvalidDataException("保存データの外枠の長さが不正です。");

        }
        byte[] body = envelope[..^TagBytes];
        if (!CryptographicOperations.FixedTimeEquals(Tag(name, body), envelope.AsSpan(envelope.Length - TagBytes))) {

            throw new InvalidDataException("保存データの整合性を確認できませんでした。");

        }
        return BinaryDataSerializer.Deserialize(body, reader => {

            if (reader.ReadUInt32() != Magic || reader.ReadByte() != Version) {

                throw new InvalidDataException("保存データの形式に対応していません。");

            }
            byte[] nonce = reader.ReadBytes(NonceBytes);
            int length = reader.ReadInt32();
            if (length < 0 || length > MaximumPayloadBytes || length != body.Length - headerBytes) {

                throw new InvalidDataException("保存内容の長さが不正です。");

            }
            return Xor(reader.ReadBytes(length), nonce);

        });

    }
    /// <summary>
    /// 固定鍵と保存ごとのNonceで、各バイトへ同じXOR操作を行う。
    /// </summary>
    /// <param name="data">変換するバイナリ</param>
    /// <param name="nonce">保存ごとの並びを変える値</param>
    /// <returns>XOR後のバイナリ</returns>
    private static byte[] Xor(byte[] data, byte[] nonce) {

        byte[] result = new byte[data.Length];
        for (int index = 0; index < result.Length; ++index) {

            result[index] = (byte)(data[index] ^ Key[index % Key.Length] ^ nonce[index % nonce.Length]);

        }
        return result;

    }
    /// <summary>
    /// 別の保存値への取り違えとデータの変更を検出する検査値を作る。
    /// </summary>
    /// <param name="name">保存値名</param>
    /// <param name="body">形式情報と難読化済みの保存内容</param>
    /// <returns>整合性検査値</returns>
    private static byte[] Tag(string name, byte[] body) => HMACSHA256.HashData(Key, (byte[])[.. Encoding.UTF8.GetBytes(name), 0, .. body]);

}
