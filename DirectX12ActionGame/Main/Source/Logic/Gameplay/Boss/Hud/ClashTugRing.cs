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
    /// 所有する円環のObjectを取得する。
    /// </summary>
    internal IEnumerable<GameObject> Objects => [_track.GameObject, _arc.GameObject];

    /// <summary>
    /// 配置済みの下地と扇形を参照し、隠した状態にする。
    /// </summary>
    /// <param name="track">Scene配置済みの全周の下地</param>
    /// <param name="arc">Scene配置済みの扇形</param>
    /// <param name="ringGap">ボタンの縁から円環の内側までの間隔（UIの基準解像度でのPixel）</param>
    /// <param name="trackColor">下地（ボス側）の色（RGBA）</param>
    /// <param name="gaugeColor">扇形（Player側）の色（RGBA）</param>
    internal ClashTugRing(SpriteRenderer track, SpriteRenderer arc, float ringGap, Vector4 trackColor, Vector4 gaugeColor) {

        _ringGap = ringGap;

        _track = track;
        _track.Color = trackColor;
        _track.Visible = false;
        _arc = arc;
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
    /// 親にしたボタンの中心へ円環を置き、Playerの側の割合を扇形に反映する。
    /// </summary>
    /// <param name="buttonSize">現在のボタンの直径（UIの基準解像度でのPixel）</param>
    /// <param name="progress">Playerの側の割合（0から1）</param>
    internal void Update(float buttonSize, float progress) {

        // 計算できない値は0として扱い、扇形を消す。
        float clamped = float.IsFinite(progress) ? Math.Clamp(progress, 0.0f, 1.0f) : 0.0f;
        float size = ImageSizeFor(buttonSize, _ringGap);
        Vector2 position = Vector2.Zero;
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
