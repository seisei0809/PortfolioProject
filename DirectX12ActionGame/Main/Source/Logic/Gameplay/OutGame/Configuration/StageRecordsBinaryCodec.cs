using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Application;

/// <summary>
/// ステージ・属性・記録項目をIDで保存し、追加前の記録も復元する。
/// </summary>
internal static class StageRecordsBinaryCodec {

    /// <summary>
    /// 項目ID付きの保存形式番号を保持する。ステージや記録項目の追加では変更しない。
    /// </summary>
    private const byte Version = 2;

    /// <summary>
    /// ステージと属性のID配下へ、記録の各項目を保存する。
    /// </summary>
    /// <param name="records">確定する記録の一覧</param>
    /// <returns>直列化した記録</returns>
    internal static byte[] Encode(Dictionary<string, Dictionary<string, StageClearRecord>> records) => BinaryDataSerializer.Serialize(writer => {

        BinaryFieldSet root = new();
        root.Add("stages", field => WriteStages(field, records));
        writer.Write(Version);
        root.WriteTo(writer);

    });
    /// <summary>
    /// 項目ID付きの保存値から、ステージと属性ごとの記録を復元する。
    /// </summary>
    /// <param name="data">直列化した記録</param>
    /// <returns>復元した記録</returns>
    internal static Dictionary<string, Dictionary<string, StageClearRecord>> Decode(byte[] data) => BinaryDataSerializer.Deserialize(data,
        reader => {

        if (reader.ReadByte() != Version) {

            throw new InvalidDataException("クリア記録のバージョンに対応していません。");

        }
        return BinaryFieldSet.ReadFrom(reader).Read("stages", new Dictionary<string, Dictionary<string, StageClearRecord>>(), ReadStages);

    });

    /// <summary>
    /// ステージIDごとに、属性別の記録を出力する。
    /// </summary>
    /// <param name="writer">出力先</param>
    /// <param name="records">ステージ別の記録</param>
    private static void WriteStages(BinaryWriter writer, Dictionary<string, Dictionary<string, StageClearRecord>> records) {

        BinaryFieldSet stages = new();
        foreach (var stage in records) {

            stages.Add(stage.Key, field => WriteElements(field, stage.Value));

        }
        stages.WriteTo(writer);

    }
    /// <summary>
    /// 属性IDごとに、タイムと達成状態を独立した項目として出力する。
    /// </summary>
    /// <param name="writer">出力先</param>
    /// <param name="records">属性別の記録</param>
    private static void WriteElements(BinaryWriter writer, Dictionary<string, StageClearRecord> records) {

        BinaryFieldSet elements = new();
        foreach (var element in records) {

            elements.Add(element.Key, field => {

                BinaryFieldSet record = new();
                record.Add("seconds", value => value.Write(element.Value.Seconds));
                record.Add("noDamage", value => value.Write(element.Value.NoDamage));
                record.WriteTo(field);

            });

        }
        elements.WriteTo(writer);

    }
    /// <summary>
    /// 登録済みステージの一覧に依存せず、保存されたステージIDを復元する。
    /// </summary>
    /// <param name="reader">ステージ項目の入力</param>
    /// <returns>ステージごとの記録</returns>
    private static Dictionary<string, Dictionary<string, StageClearRecord>> ReadStages(BinaryReader reader) {

        BinaryFieldSet stages = BinaryFieldSet.ReadFrom(reader);
        Dictionary<string, Dictionary<string, StageClearRecord>> records = [];
        foreach (string id in stages.Ids) {

            records.Add(id, stages.Read(id, ReadElements));

        }
        return records;

    }
    /// <summary>
    /// 属性IDを復元し、記録に存在しない追加項目だけを既定値で補う。
    /// </summary>
    /// <param name="reader">属性項目の入力</param>
    /// <returns>属性ごとの記録</returns>
    private static Dictionary<string, StageClearRecord> ReadElements(BinaryReader reader) {

        BinaryFieldSet elements = BinaryFieldSet.ReadFrom(reader);
        Dictionary<string, StageClearRecord> records = [];
        foreach (string id in elements.Ids) {

            records.Add(id, elements.Read(id, field => {

                BinaryFieldSet record = BinaryFieldSet.ReadFrom(field);
                return new StageClearRecord(record.Read("seconds", value => value.ReadSingle()),
                    record.Read("noDamage", false, value => value.ReadBoolean()));

            }));

        }
        return records;

    }

}
