using System.Collections.Immutable;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// キャラクターに付いて回る装飾（効果と光）の一覧。キャラクターごとのJSONから読み、CharacterAdornmentsが使う。
/// </summary>
public sealed class CharacterAdornmentSettings : IValidatable {

    /// <summary>
    /// 付いて回る効果の一覧を取得する。
    /// </summary>
    public ImmutableList<AdornmentEffect> Effects { get; init; } = [];
    /// <summary>
    /// 付いて回る光の一覧を取得する。順番はSceneのlightsの参照と対応する。
    /// </summary>
    public ImmutableList<AdornmentLight> Lights { get; init; } = [];

    /// <summary>
    /// 効果か光が一つ以上あり、それぞれが正しいかを確認する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Require(Effects.Count + Lights.Count > 0, path, "効果か光を一つ以上指定してください。");
        for (int index = 0; index < Effects.Count; ++index) {

            Effects[index].Validate($"{path}.effects[{index}]");

        }
        for (int index = 0; index < Lights.Count; ++index) {

            Lights[index].Validate($"{path}.lights[{index}]");

        }

    }

}
