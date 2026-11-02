using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 設定を安定した項目IDで保存し、欠けた項目だけを既定値で補う。
/// </summary>
internal static class SettingsBinaryCodec {

    /// <summary>
    /// 項目ID付きの保存形式番号を保持する。項目追加では変更しない。
    /// </summary>
    private const byte Version = 2;

    /// <summary>
    /// 設定の各項目を、C#の名前変更から独立したIDで保存する。
    /// </summary>
    /// <param name="value">検証済みの設定</param>
    /// <returns>直列化した設定</returns>
    internal static byte[] Encode(UserSettings value) => BinaryDataSerializer.Serialize(writer => {

        BinaryFieldSet fields = new();
        fields.Add("window.width", field => field.Write(value.Width));
        fields.Add("window.height", field => field.Write(value.Height));
        fields.Add("window.fullscreen", field => field.Write(value.Fullscreen));
        fields.Add("display.vSync", field => field.Write(value.VSync));
        fields.Add("display.showFps", field => field.Write(value.ShowFps));
        fields.Add("input.device", field => field.Write(value.InputDevice));
        fields.Add("audio.output", field => field.Write(value.AudioOutputDevice));
        fields.Add("audio.music", field => field.Write(value.Music));
        fields.Add("audio.effects", field => field.Write(value.Effects));
        writer.Write(Version);
        fields.WriteTo(writer);

    });
    /// <summary>
    /// 項目ID付きの設定を読み、欠けた項目だけを既定値で補う。
    /// </summary>
    /// <param name="data">直列化した設定</param>
    /// <returns>復元した設定。適用前の値検証はStoreが行う</returns>
    internal static UserSettings Decode(byte[] data) => BinaryDataSerializer.Deserialize(data, reader => {

        if (reader.ReadByte() != Version) {

            throw new InvalidDataException("設定のバージョンに対応していません。");

        }
        return ReadFields(BinaryFieldSet.ReadFrom(reader));

    });

    /// <summary>
    /// 存在する設定を読み、未知項目を無視して追加項目の既定値を保つ。
    /// </summary>
    /// <param name="fields">保存されている項目</param>
    /// <returns>現在の設定</returns>
    private static UserSettings ReadFields(BinaryFieldSet fields) {

        UserSettings defaults = new();
        return defaults with {

            Width = fields.Read("window.width", defaults.Width, reader => reader.ReadUInt32()),
            Height = fields.Read("window.height", defaults.Height, reader => reader.ReadUInt32()),
            Fullscreen = fields.Read("window.fullscreen", defaults.Fullscreen, reader => reader.ReadBoolean()),
            VSync = fields.Read("display.vSync", defaults.VSync, reader => reader.ReadBoolean()),
            ShowFps = fields.Read("display.showFps", defaults.ShowFps, reader => reader.ReadBoolean()),
            InputDevice = fields.Read("input.device", defaults.InputDevice, reader => reader.ReadString()),
            AudioOutputDevice = fields.Read("audio.output", defaults.AudioOutputDevice, reader => reader.ReadString()),
            Music = fields.Read("audio.music", defaults.Music, reader => reader.ReadSingle()),
            Effects = fields.Read("audio.effects", defaults.Effects, reader => reader.ReadSingle())

        };

    }

}
