using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// PlayerInputReaderの設定を名前付きで構築する。
/// </summary>
internal sealed class PlayerInputBuilder {

    /// <summary>
    /// 検証済み入力と属性の設定を保持する。
    /// </summary>
    private PlayerProfile? _profile;
    /// <summary>
    /// Action Mapを読み取る入力サービスを保持する。
    /// </summary>
    private Input? _input;
    /// <summary>
    /// Gameplay Mouseを制御するScene Componentを保持する。
    /// </summary>
    private MouseController? _mouse;

    /// <summary>
    /// 検証済み入力と属性の設定を指定する。
    /// </summary>
    /// <param name = "value">検証済み入力と属性の設定</param>
    /// <returns>このBuilder</returns>
    internal PlayerInputBuilder WithProfile(PlayerProfile value) {

        _profile = value;
        return this;

    }
    /// <summary>
    /// Action Mapを読み取る入力サービスを指定する。
    /// </summary>
    /// <param name = "value">Action Mapを読み取る入力サービス</param>
    /// <returns>このBuilder</returns>
    internal PlayerInputBuilder WithInput(Input value) {

        _input = value;
        return this;

    }
    /// <summary>
    /// Gameplay Mouseを制御するScene Componentを指定する。
    /// </summary>
    /// <param name = "value">Gameplay Mouseを制御するScene Component</param>
    /// <returns>このBuilder</returns>
    internal PlayerInputBuilder WithMouse(MouseController? value) {

        _mouse = value;
        return this;

    }
    /// <summary>
    /// 必須項目をまとめて検証し、実行部品を生成する。
    /// </summary>
    /// <returns>完成した実行部品</returns>
    internal PlayerInputReader Build() {

        List<string> missing = [];
        if (_profile is null) {

            missing.Add("Profile");

        }

        if (_input is null) {

            missing.Add("Input");

        }

        if (missing.Count > 0) {

            throw new InvalidOperationException("PlayerInputBuilderの必須設定が不足しています: " + string.Join(", ", missing));

        }

        return new PlayerInputReader(BuilderValidation.Required(_profile, nameof(_profile)),
            BuilderValidation.Required(_input, nameof(_input)), _mouse);

    }

}
