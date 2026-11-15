using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 始点から終点へ進む区間の補間。位置拘束などで外から動かされた後は、その位置から残りの進み具合で同じ終点へ着く。
/// 進み具合（0〜1）は呼出し側が時間とEaseから決め、到着の時刻は変えない。
/// </summary>
internal struct ResumableSegment {

    /// <summary>
    /// 今の補間の始点。再開した時は再開した位置になる。
    /// </summary>
    private Vector3 _from;
    /// <summary>
    /// 今の補間を始めた時の進み具合（0〜1）。最初の開始では0。
    /// </summary>
    private float _startProgress;

    /// <summary>
    /// 区間の終点を取得・設定する。動く床へ合わせる場合は毎Frame更新してよい。
    /// </summary>
    internal Vector3 To { get; set; }

    /// <summary>
    /// 区間を最初から始める。
    /// </summary>
    /// <param name="from">始点</param>
    /// <param name="to">終点</param>
    internal void Begin(Vector3 from, Vector3 to) {

        _from = from;
        To = to;
        _startProgress = 0.0f;

    }
    /// <summary>
    /// 外から動かされた今の位置を始点にし、残りの進み具合で終点へ着くようにする。終点へ着いた後は何もしない。
    /// </summary>
    /// <param name="current">今の位置</param>
    /// <param name="progress">今の進み具合（0〜1）</param>
    internal void ResumeFrom(Vector3 current, float progress) {

        if (progress >= 1.0f) {

            return;

        }
        _from = current;
        _startProgress = Math.Clamp(progress, 0.0f, 1.0f);

    }
    /// <summary>
    /// 進み具合に対応する位置を返す。
    /// </summary>
    /// <param name="progress">今の進み具合（0〜1）</param>
    /// <returns>区間上の位置</returns>
    internal readonly Vector3 At(float progress) {

        float remaining = 1.0f - _startProgress;
        float t = remaining <= 0.0f ? 1.0f : Math.Clamp((progress - _startProgress) / remaining, 0.0f, 1.0f);
        return Vector3.Lerp(_from, To, t);

    }

}
