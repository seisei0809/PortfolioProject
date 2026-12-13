namespace Seisei3DActionGame.Framework;

/// <summary>
/// 飛ばしてよい演出の間だけスキップを受け付け、スキップ中はFrameの経過時間を早送りする。
/// 演出は飛ばせる間だけ毎Frame Offerを呼ぶ。入力待ちの間や終わった後は呼ばない。
/// 早送りは通常の更新をそのまま速く進めるので、途中の合図や状態の切り替えを飛ばさない。
/// </summary>
public sealed class CinematicSkip {

    /// <summary>
    /// スキップ中にFrameの経過時間へ掛ける倍率を保持する。
    /// </summary>
    public const float FastForwardScale = 8.0f;

    /// <summary>
    /// このFrameで飛ばしてよいと申し出た演出があるかを保持する。
    /// </summary>
    private bool _offeredThisFrame;
    /// <summary>
    /// 申し出が途切れてから続いたFrame数を保持する。演出が次の演出へ切り替わる間の数Frameでスキップを終えないために使う。
    /// </summary>
    private int _framesWithoutOffer;
    /// <summary>
    /// 申し出が途切れてもスキップを続けるFrame数。次の演出が始まるまでの切り替えの間を越える。
    /// </summary>
    private const int ContinueFrames = 2;

    /// <summary>
    /// 前のFrameで飛ばしてよい演出があったかを取得する。案内の表示とスキップの受付に使う。
    /// </summary>
    public bool Available { get; private set; }
    /// <summary>
    /// スキップ中（早送り中）かを取得する。
    /// </summary>
    public bool Skipping { get; private set; }
    /// <summary>
    /// このFrameの経過時間へ掛ける倍率を取得する。スキップ中以外と、演出の切り替えの間（申し出が無いFrame）は1。
    /// </summary>
    public float TimeScale => Skipping && Available ? FastForwardScale : 1.0f;
    /// <summary>
    /// スキップを始めた時に通知する。鳴っている単発の効果音を止めるなどに使う。
    /// </summary>
    public event Action? Started;

    /// <summary>
    /// このFrameは飛ばしてよい演出を再生していると申し出る。
    /// </summary>
    public void Offer() => _offeredThisFrame = true;
    /// <summary>
    /// 飛ばしてよい演出があれば、終わるまで早送りを始める。
    /// </summary>
    /// <returns>始めたならtrue</returns>
    public bool Request() {

        if (!Available || Skipping) {

            return false;

        }
        Skipping = true;
        Started?.Invoke();
        return true;

    }
    /// <summary>
    /// Frameの始めに前のFrameの申し出を確定する。申し出が無くなったらスキップを終える。
    /// </summary>
    internal void BeginFrame() {

        Available = _offeredThisFrame;
        _offeredThisFrame = false;
        _framesWithoutOffer = Available ? 0 : _framesWithoutOffer + 1;
        if (_framesWithoutOffer > ContinueFrames) {

            Skipping = false;

        }

    }

}
