using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 対象のModelの全Slotへ描き出し用のMaterialを付け、体が足元から頭へ現れる見た目を進める。
/// 境目の上は横縞だけのホログラム、境目のすぐ下はネオンの輪郭とノイズの欠片で光らせる。照明に使う元の質感はSlotから引き継ぐ。
/// </summary>
internal sealed class WarpForming {

    /// <summary>
    /// 見た目の設定を保持する。
    /// </summary>
    private readonly WarpFormingSettings _settings;
    /// <summary>
    /// 描き出す対象のModelを保持する。
    /// </summary>
    private readonly ModelRenderer _target;
    /// <summary>
    /// 描き出し用のMaterialを保持する。
    /// </summary>
    private readonly Material _material;

    /// <summary>
    /// 描き出し用のMaterialを読み、PSOをロード中に用意する。
    /// </summary>
    /// <param name="core">描画Core</param>
    /// <param name="assets">Materialの読込元</param>
    /// <param name="settings">見た目の設定</param>
    /// <param name="target">描き出す対象のModel</param>
    internal WarpForming(CoreRuntime core, AssetManager assets, WarpFormingSettings settings, ModelRenderer target) {

        _settings = settings;
        _target = target;
        _material = assets.LoadMaterial(settings.Material);
        _material.PrepareForModel(core, true);
        _material.SetVector4(MaterialParameterNames.CustomVector2, new Vector4(settings.GlowColor[0], settings.GlowColor[1], settings.GlowColor[2],
            settings.GlowColor[3]));
        _material.SetVector4(MaterialParameterNames.CustomVector3, new Vector4(settings.NoiseColor[0], settings.NoiseColor[1], settings.NoiseColor[2],
            settings.NoiseColor[3]));

    }

    /// <summary>
    /// 体を消した状態から描き出しを始める。
    /// </summary>
    /// <param name="feet">対象の足元</param>
    internal void Begin(Vector3 feet) {

        Update(0.0f, feet, 0.0f);
        _target.Passes.Main.Material = _material;

    }
    /// <summary>
    /// 進みに合わせて境目の高さを動かす。
    /// </summary>
    /// <param name="progress">足元から頭までの進み（0から1）</param>
    /// <param name="feet">対象の足元</param>
    /// <param name="seconds">横縞とノイズを動かす経過秒</param>
    internal void Update(float progress, Vector3 feet, float seconds) {

        float front = feet.Y + _settings.Height * Math.Clamp(progress, 0.0f, 1.0f);
        _material.SetVector4(MaterialParameterNames.CustomVector0, new Vector4(front, _settings.GlowWidth, 0.0f, 0.0f));

        // 描き出しが始まるまではホログラムも出さない。
        float ghost = progress > 0.0f ? _settings.GhostHeight : 0.0001f;
        _material.SetVector4(MaterialParameterNames.CustomVector1, new Vector4(ghost, _settings.StripeSpacing, _settings.StripeSpeed, seconds));

    }
    /// <summary>
    /// 体を元のMaterialへ戻す。
    /// </summary>
    internal void End() => _target.Passes.Main.Material = null;
    /// <summary>
    /// 描き出しの境目が届く、足元からの高さ（m）を取得する。
    /// </summary>
    internal float Height => _settings.Height;

}
