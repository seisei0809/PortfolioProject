using System.Text.Json.Serialization;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Gameplayの種類表を使うJSON Converterを作り、データ読込の窓口へ渡す。
/// </summary>
internal static class GameplayJsonConverters {

    /// <summary>
    /// スキル設定とTimelineイベントの種類表を使うConverterを作る。
    /// </summary>
    /// <returns>データ読込の窓口へ渡すConverterの一覧</returns>
    internal static JsonConverter[] Create() => [
        new RegistryJsonConverter<SkillSettings>(SkillFactory.SettingsType, "Skill", disallowUnmappedMembers: false),
        new RegistryJsonConverter<TimelineEvent>(type => TimelineEventRegistry.Get(type).DataType, "Timeline event",
            disallowUnmappedMembers: true)
    ];

}
