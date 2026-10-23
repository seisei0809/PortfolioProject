namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Stateの表示名と表情をJSONから供給する。
/// </summary>
public sealed class PlayerStatePresentation {

    /// <summary>
    /// 表示名を取得または設定する。段数は{0}で埋め込む。
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
    /// <summary>
    /// face.statesの参照キーを取得または設定する。
    /// </summary>
    public string Expression { get; set; } = string.Empty;
    /// <summary>
    /// 表情の優先度を取得または設定する。
    /// </summary>
    public int Priority { get; set; }
    /// <summary>
    /// 行動内のPhase別の表示を取得または設定する。
    /// </summary>
    public Dictionary<string, PlayerStatePresentation> Variants { get; set; } = [];

    /// <summary>
    /// 設定されたPhaseを取得する。未設定なら既定値を使う。
    /// </summary>
    /// <param name = "phase">Phase名</param>
    /// <returns>Phaseの表示設定</returns>
    internal PlayerStatePresentation For(string phase) => Variants.GetValueOrDefault(phase, this);
    /// <summary>
    /// 表示と表情の参照を読み込み時に検証する。
    /// </summary>
    /// <param name = "face">表情設定</param>
    /// <param name = "path">設定Path</param>
    internal void Validate(FaceSettings face, string path) {

        SettingsValidation.Text(DisplayName, path + ".displayName");
        SettingsValidation.Text(Expression, path + ".expression");
        SettingsValidation.Require(Priority >= 0, path + ".priority", "non-negative priority required");
        SettingsValidation.Require(face.States.ContainsKey(Expression), path + ".expression", "registered face.states key required");
        SettingsValidation.NotNull(Variants, path + ".variants", "variant table required");
        foreach ((string key, PlayerStatePresentation variant) in Variants) {

            SettingsValidation.NotNull(variant, path + ".variants", "named presentation required");
            SettingsValidation.Require(!string.IsNullOrWhiteSpace(key), path + ".variants", "named presentation required");
            variant.Validate(face, path + ".variants." + key);

        }

    }

}

