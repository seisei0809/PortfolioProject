namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 最終の区切りに残すHPと、そこから始めるQTEを提供する。
/// </summary>
internal interface IBossQteSequence : IBossSequence {

    /// <summary>
    /// QTE中にボスを生かしておくHPを取得する。
    /// </summary>
    float FinalHealth { get; }

}
