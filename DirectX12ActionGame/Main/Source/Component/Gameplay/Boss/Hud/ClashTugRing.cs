using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいのゲージを、ボタンの周りの円環で示す。全周の下地（ボス側の色）の上に、Playerの側の割合だけ扇形に塗る。
/// 12時の位置から時計回りにPlayerの側が伸びる。画像と表示部品はこの円環だけが所有し、いつ表示するかは呼び出し側が決める。
/// </summary>
internal sealed class ClashTugRing {

    // 円環の内半径の比率（画像幅に対する値）。画像の内側の縁をボタンの外側へ合わせるために使う。
    private const float InnerRadiusRatio = 0.35f;
    // 下地の全周の円環の表示順。
    private const float TrackLayer = 32.0f;
    // Player側の扇形の円環の表示順。下地より上に出す。
    private const float ArcLayer = 33.0f;
    /// <summary>
    /// 全周の下地（ボス側）の表示部品を保持する。
    /// </summary>
    private readonly SpriteRenderer _track;
    /// <summary>
    /// Player側の扇形の表示部品を保持する。
    /// </summary>
    private readonly SpriteRenderer _arc;
    /// <summary>
    /// ボタンの縁から円環の内側までの間隔（UIの基準解像度でのPixel）を保持する。
    /// </summary>
    private readonly float _ringGap;

    /// <summary>
    /// 下地と扇形の表示部品を作り、すべて隠した状態にする。
    /// </summary>
    /// <param name="scene">表示先のScene</param>
    /// <param name="texturePrefix">円環の画像を置くTexture Asset Pathの接頭辞（末尾は/）</param>
    /// <param name="ringGap">ボタンの縁から円環の内側までの間隔（UIの基準解像度でのPixel）</param>
    /// <param name="trackColor">下地（ボス側）の色（RGBA）</param>
    /// <param name="gaugeColor">扇形（Player側）の色（RGBA）</param>
    internal ClashTugRing(Scene scene, string texturePrefix, float ringGap, Vector4 trackColor, Vector4 gaugeColor) {

        _ringGap = ringGap;

        // 全周の下地はボス側の色で、常にボタンの周りへ出す。
        GameObject trackHolder = scene.CreateGameObject("ClashTugTrack");
        _track = trackHolder.AddComponent<SpriteRenderer>(sprite => sprite.Configure(texturePrefix + "track.png", UIAnchor.Center, TrackLayer));
        _track.Color = trackColor;
        _track.Visible = false;

        // 扇形は全周の円環の画像1枚を、Player側の割合だけ切り取って表示する。
        GameObject arcHolder = scene.CreateGameObject("ClashTugArc");
        _arc = arcHolder.AddComponent<SpriteRenderer>(sprite => sprite.Configure(texturePrefix + "ring.png", UIAnchor.Center, ArcLayer));
        _arc.RadialFillEnabled = true;
        _arc.RadialFill = 0.0f;
        _arc.Color = gaugeColor;
        _arc.Visible = false;

    }
    /// <summary>
    /// ボタンの大きさに合う円環の画像の一辺の長さを返す。内側の縁がボタンの縁から間隔だけ外に来る大きさになる。
    /// </summary>
    /// <param name="buttonSize">円環の内側に入れるボタンの直径（UIの基準解像度でのPixel）</param>
    /// <param name="ringGap">ボタンの縁から円環の内側までの間隔（UIの基準解像度でのPixel）</param>
    /// <returns>画像の一辺の長さ（UIの基準解像度でのPixel）</returns>
    internal static float ImageSizeFor(float buttonSize, float ringGap) => (buttonSize * 0.5f + ringGap) / InnerRadiusRatio;
    /// <summary>
    /// Playerの側の割合を扇形に反映し、現在のボタンの中心を基準に下地と扇形を置く。
    /// </summary>
    /// <param name="center">現在のボタンの中心（UIの基準座標）</param>
    /// <param name="buttonSize">現在のボタンの直径（UIの基準解像度でのPixel）</param>
    /// <param name="progress">Playerの側の割合（0から1）</param>
    internal void Update(Vector2 center, float buttonSize, float progress) {

        // 計算できない値は0として扱い、扇形を消す。
        float clamped = float.IsFinite(progress) ? Math.Clamp(progress, 0.0f, 1.0f) : 0.0f;
        float size = ImageSizeFor(buttonSize, _ringGap);
        Vector2 position = center - new Vector2(size * 0.5f);
        _track.Size = new Vector2(size);
        _track.Position = position;
        _track.Visible = true;
        _arc.Size = new Vector2(size);
        _arc.Position = position;
        _arc.RadialFill = clamped;
        _arc.Visible = true;

    }
    /// <summary>
    /// 下地と扇形を隠す。
    /// </summary>
    internal void Hide() {

        _track.Visible = false;
        _arc.Visible = false;

    }

}
