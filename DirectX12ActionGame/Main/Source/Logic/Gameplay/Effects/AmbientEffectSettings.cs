using System.Collections.Immutable;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ステージに常時置く効果の一覧。ステージごとのJSONから読み、AmbientEffectsが並べる。
/// </summary>
public sealed class AmbientEffectSettings : IValidatable {

    /// <summary>
    /// 効果と倍率ごとの位置の組を取得する。
    /// </summary>
    public ImmutableList<AmbientEffectGroup> Groups { get; init; } = [];

    /// <summary>
    /// 組が一つ以上あり、それぞれが正しいかを確認する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Require(Groups.Count > 0, path + ".groups", "効果の組を一つ以上指定してください。");
        for (int index = 0; index < Groups.Count; ++index) {

            Groups[index].Validate($"{path}.groups[{index}]");

        }

    }

}
