using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボタンを押した瞬間の白い輪の反応素材と時間の設定。
/// </summary>
/// <param name="RingTexture">輪の画像のTexture Asset Path</param>
/// <param name="BurstSeconds">輪が広がって消えるまでの秒数</param>
/// <param name="BurstScale">輪が広がり終わる時の、最初の大きさに対する倍率</param>
internal readonly record struct QteButtonFeedbackSettings(string RingTexture, float BurstSeconds, float BurstScale);

/// <summary>
/// 押したボタンの反応を担当する。衝撃波の拍ごとに白い輪を1つ広げて消す。輪は重なるよう小さなプールで使い回す。
/// </summary>
internal sealed class QteButtonFeedback {

    // 白い輪を同時に重ねられる数。高速の連打でも前の輪が消える前に次の輪を出せるようにする。
    private const int BurstPoolSize = 3;
    // 白い輪の表示順。ボタンと円環より上に出す。
    private const float BurstLayer = 34.0f;
    /// <summary>
    /// 反応の素材と時間の設定を保持する。
    /// </summary>
    private readonly QteButtonFeedbackSettings _settings;
    /// <summary>
    /// 白い輪の表示枠の配列を保持する。
    /// </summary>
    private readonly BurstView[] _bursts = new BurstView[BurstPoolSize];
    /// <summary>
    /// 次に使う白い輪の番号を保持する。
    /// </summary>
    private int _nextBurst;

    /// <summary>
    /// 白い輪の表示部品を作り、すべて隠した状態にする。
    /// </summary>
    /// <param name="scene">表示先のScene</param>
    /// <param name="settings">素材と時間の設定</param>
    internal QteButtonFeedback(Scene scene, QteButtonFeedbackSettings settings) {

        _settings = settings;
        for (int index = 0; index < _bursts.Length; ++index) {

            GameObject holder = scene.CreateGameObject($"ClashBurst{index}");
            SpriteRenderer ring = holder.AddComponent<SpriteRenderer>(sprite => sprite.Configure(settings.RingTexture, UIAnchor.Center, BurstLayer));
            ring.Visible = false;
            _bursts[index] = new BurstView(ring);

        }

    }
    /// <summary>
    /// 白い輪の広がりと消えるまでの時間を進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Advance(float deltaSeconds) {

        foreach (BurstView burst in _bursts) {

            if (!burst.Active) {

                continue;

            }

            burst.Age += deltaSeconds;
            if (burst.Age >= _settings.BurstSeconds) {

                burst.Active = false;
                burst.Ring.Visible = false;
                continue;

            }

            PlaceBurst(burst, burst.Age / _settings.BurstSeconds);

        }

    }
    /// <summary>
    /// 押したボタンの位置に、白い輪を広げて消す表示を出す。
    /// </summary>
    /// <param name="center">押したボタンの中心（UIの基準座標）</param>
    /// <param name="size">押したボタンの直径（UIの基準解像度でのPixel）</param>
    internal void ShowPress(Vector2 center, float size) {

        BurstView burst = _bursts[_nextBurst];
        _nextBurst = (_nextBurst + 1) % _bursts.Length;
        burst.Center = center;
        burst.StartSize = size;
        burst.Age = 0.0f;
        burst.Active = true;
        burst.Ring.Visible = true;
        PlaceBurst(burst, 0.0f);

    }
    /// <summary>
    /// 白い輪を、経過の割合に応じた大きさと透明度で配置する。
    /// </summary>
    /// <param name="burst">配置する輪</param>
    /// <param name="t">表示してからの割合（0から1）</param>
    private void PlaceBurst(BurstView burst, float t) {

        float size = burst.StartSize * (1.0f + (_settings.BurstScale - 1.0f) * EaseOut(t));
        burst.Ring.Size = new Vector2(size);
        burst.Ring.Position = burst.Center - new Vector2(size * 0.5f);
        burst.Ring.Color = new Vector4(1.0f, 1.0f, 1.0f, 1.0f - t);

    }
    /// <summary>
    /// 最初は速く、終わりへ近づくほど緩やかになる補間の値を返す。
    /// </summary>
    /// <param name="t">進み具合（0から1）</param>
    /// <returns>補間後の値（0から1）</returns>
    private static float EaseOut(float t) => 1.0f - (1.0f - t) * (1.0f - t) * (1.0f - t);
    /// <summary>
    /// 白い輪1つ分の表示部品と、その状態。
    /// </summary>
    private sealed class BurstView(SpriteRenderer ring) {

        /// <summary>
        /// 輪の表示部品を取得する。
        /// </summary>
        internal SpriteRenderer Ring { get; } = ring;
        /// <summary>
        /// 表示中かを取得または設定する。
        /// </summary>
        internal bool Active { get; set; }
        /// <summary>
        /// 表示してからの秒数を取得または設定する。
        /// </summary>
        internal float Age { get; set; }
        /// <summary>
        /// 輪の中心（UIの基準座標）を取得または設定する。
        /// </summary>
        internal Vector2 Center { get; set; }
        /// <summary>
        /// 広がり始める時の直径を取得または設定する。
        /// </summary>
        internal float StartSize { get; set; }

    }

}
