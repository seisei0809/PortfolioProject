namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃の抽選を、選ばずに見るための写し。開発用のAIパネルで使う。
/// </summary>
/// <param name="Band">今の距離の帯</param>
/// <param name="Weights">抽選の候補と重み（直前の攻撃の減衰・連続の上限・待ち時間を反映済み）</param>
/// <param name="Override">表より先に選ばれる理由。無ければ空</param>
/// <param name="History">最近選んだ攻撃（新しい順）</param>
/// <param name="Cooldowns">再使用待ちの攻撃と残り秒数</param>
/// <param name="ClingSeconds">背後に張り付かれている秒数</param>
/// <param name="FarSeconds">遠くに居続けている秒数</param>
/// <param name="SinceHitSeconds">最後に攻撃を当ててからの秒数</param>
internal readonly record struct BossSelectionPreview(BossDistanceBand Band, IReadOnlyList<KeyValuePair<string, float>> Weights,
    string Override, IReadOnlyList<string> History, IReadOnlyList<KeyValuePair<string, float>> Cooldowns, float ClingSeconds,
    float FarSeconds, float SinceHitSeconds);
