namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// PlayerSkillsの設定を名前付きで構築する。
/// </summary>
internal sealed class PlayerSkillsBuilder {

    /// <summary>
    /// スキルが使う狭い実行契約を保持する。
    /// </summary>
    private PlayerSkillContext? _context;
    /// <summary>
    /// 検証済みスキルの一覧を保持する。
    /// </summary>
    private IReadOnlyList<SkillSettings>? _settings;
    /// <summary>
    /// 属性とスキルIDの対応表を保持する。
    /// </summary>
    private ElementRegistry? _elements;

    /// <summary>
    /// スキルが使う狭い実行契約を指定する。
    /// </summary>
    /// <param name = "value">スキルが使う狭い実行契約</param>
    /// <returns>このBuilder</returns>
    internal PlayerSkillsBuilder WithContext(PlayerSkillContext value) {

        _context = value;
        return this;

    }
    /// <summary>
    /// 検証済みスキルの一覧を指定する。
    /// </summary>
    /// <param name = "value">検証済みスキルの一覧</param>
    /// <returns>このBuilder</returns>
    internal PlayerSkillsBuilder WithSettings(IReadOnlyList<SkillSettings> value) {

        _settings = value;
        return this;

    }
    /// <summary>
    /// 属性とスキルIDの対応表を指定する。
    /// </summary>
    /// <param name = "value">属性とスキルIDの対応表</param>
    /// <returns>このBuilder</returns>
    internal PlayerSkillsBuilder WithElements(ElementRegistry value) {

        _elements = value;
        return this;

    }
    /// <summary>
    /// 必須項目をまとめて検証し、実行部品を生成する。
    /// </summary>
    /// <returns>完成した実行部品</returns>
    internal PlayerSkills Build() {

        List<string> missing = [];
        if (_context is null) {

            missing.Add("Context");

        }

        if (_settings is null) {

            missing.Add("Settings");

        }

        if (_elements is null) {

            missing.Add("Elements");

        }

        if (missing.Count > 0) {

            throw new InvalidOperationException("PlayerSkillsBuilderの必須設定が不足しています: " + string.Join(", ", missing));

        }

        return new PlayerSkills(BuilderValidation.Required(_context, nameof(_context)),
            BuilderValidation.Required(_settings, nameof(_settings)), BuilderValidation.Required(_elements, nameof(_elements)));

    }

}
