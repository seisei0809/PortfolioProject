using System.Collections.Immutable;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスの飛び道具（火球・炎の息・追尾弾・隕石）の型付きデータ。見た目はループするEffekseerのエフェクトを毎Frame動かして出す。
/// 1回の発火でcount発をinterval秒ごとに撃ち、sweepDegreesの扇へ左右に振り分ける。爆発の位置に円の判定を置いてダメージを与える。
/// </summary>
public sealed class ProjectileTimelineEvent : TimelineEvent {

    /// <summary>
    /// aimの名前から引いた狙い方を保持する。最初に使う時に決まる。
    /// </summary>
    private ProjectileAim? _aimMethod;

    /// <summary>
    /// 飛んでいる間に動かすループのEffekseerエフェクト（.efkefc）のPathを取得する。
    /// </summary>
    public string Effect { get; init; } = string.Empty;
    /// <summary>
    /// 飛んでいる間のエフェクトの拡大率を取得する。
    /// </summary>
    public float EffectScale { get; init; } = 1.0f;
    /// <summary>
    /// 撃ち出す位置の骨の名前を取得する。空ならボスの足元を基準にする。
    /// </summary>
    public string Bone { get; init; } = string.Empty;
    /// <summary>
    /// 骨（または足元）からのずれ（右・上・前、m）を取得する。
    /// </summary>
    public ImmutableList<float> Offset { get; init; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// 撃つ数を取得する。
    /// </summary>
    public int Count { get; init; } = 1;
    /// <summary>
    /// 1発ごとの間隔（ボスの行動秒）を取得する。0なら同時に撃つ。
    /// </summary>
    public float Interval { get; init; }
    /// <summary>
    /// 撃つ数が複数の時に、狙いを左右へ振り分ける扇の角度（度）を取得する。最初の弾が左端、最後の弾が右端。
    /// </summary>
    public float SweepDegrees { get; init; }
    /// <summary>
    /// 狙う向きの限界（度）を取得する。ボスの正面から左右へこの角度（扇の振り分けの角度を足した分）を超えて撃たず、限界の向きへ撃つ。
    /// 0なら限界なし。背後の相手へ振り向かずに撃つのを防ぐ。
    /// </summary>
    public float MaxAimDegrees { get; init; }
    /// <summary>
    /// 狙い方を取得する。targetは相手の足元、launchは指定方向、boneは現在の骨2点を結ぶ方向へ撃つ。
    /// </summary>
    public string Aim { get; init; } = "target";
    /// <summary>
    /// aimの名前に対応する狙い方を取得する。初回に登録表から引き、以後は同じものを使う。
    /// </summary>
    internal ProjectileAim AimMethod => _aimMethod ??= ProjectileAim.Get(Aim);
    /// <summary>
    /// bone照準の方向の始点に使う骨を取得する。
    /// </summary>
    public string DirectionFromBone { get; init; } = string.Empty;
    /// <summary>
    /// bone照準の方向の終点に使う骨を取得する。
    /// </summary>
    public string DirectionToBone { get; init; } = string.Empty;
    /// <summary>
    /// 相手の足元を狙う時、相手の移動の向きへ先読みする秒数を取得する。
    /// </summary>
    public float LeadSeconds { get; init; }
    /// <summary>
    /// 相手の足元を狙う時、狙う点をボスから見て相手の手前（負）・奥（正）へずらす距離（m）を取得する。
    /// </summary>
    public float AimForward { get; init; }
    /// <summary>
    /// aimがlaunchの時の撃ち出す向き（右・上・前）を取得する。長さは問わない。
    /// </summary>
    public ImmutableList<float> LaunchDirection { get; init; } = [0.0f, 1.0f, 0.0f];
    /// <summary>
    /// 撃ち出す速さ（m/秒）を取得する。
    /// </summary>
    public float Speed { get; init; } = 20.0f;
    /// <summary>
    /// 弾に掛かる重力（m/秒²）を取得する。相手を狙う時は、この重力で同じ点に届く山なりの初速にする。
    /// </summary>
    public float Gravity { get; init; }
    /// <summary>
    /// 追い始めるまでの秒数を取得する。
    /// </summary>
    public float HomingDelay { get; init; }
    /// <summary>
    /// 相手を追い続ける秒数を取得する。0なら追わない。
    /// </summary>
    public float HomingSeconds { get; init; }
    /// <summary>
    /// 追う間に1秒で曲がれる角度（度）を取得する。
    /// </summary>
    public float HomingTurnDegrees { get; init; }
    /// <summary>
    /// 追う間の速さ（m/秒）を取得する。0なら撃ち出した速さのまま。
    /// </summary>
    public float HomingSpeed { get; init; }
    /// <summary>
    /// 消えるまでの秒数の上限を取得する。尽きたらその場で爆発する。
    /// </summary>
    public float Lifetime { get; init; } = 4.0f;
    /// <summary>
    /// 相手の被弾形状にこの距離（m）まで近づいたら爆発する。
    /// </summary>
    public float Radius { get; init; } = 0.8f;
    /// <summary>
    /// 相手との当たりを、弾の中心を挟む縦の線（この長さ、m）で調べる長さを取得する。0なら中心の1点だけで調べる。
    /// 縦に長い飛ぶ斬撃のように、見た目が上下に伸びた弾に使う。
    /// </summary>
    public float HitHeight { get; init; }
    /// <summary>
    /// 地形（回廊・柱）に当たったら爆発するかを取得する。
    /// </summary>
    public bool Terrain { get; init; } = true;
    /// <summary>
    /// 爆発の円の判定の半径（m）を取得する。
    /// </summary>
    public float SplashRadius { get; init; } = 2.0f;
    /// <summary>
    /// 爆発の円の判定の高さ（m）を取得する。爆発の位置を高さの中央にする。
    /// </summary>
    public float SplashHeight { get; init; } = 3.0f;
    /// <summary>
    /// 爆発の円の判定が残る秒数を取得する。0なら着弾した瞬間だけ、正なら燃え残りの判定を維持する。
    /// </summary>
    public float SplashDuration { get; init; } = 0.12f;
    /// <summary>
    /// Damage表のキーを取得する。
    /// </summary>
    public string DamageKey { get; init; } = string.Empty;
    /// <summary>
    /// 爆発で相手を押す強さを取得する。
    /// </summary>
    public float Knockback { get; init; }
    /// <summary>
    /// 命中時に相手を止める秒数を取得する。
    /// </summary>
    public float HitStop { get; init; }
    /// <summary>
    /// 爆発のEffekseerエフェクトのPathを取得する。空なら出さない。
    /// </summary>
    public string ImpactEffect { get; init; } = string.Empty;
    /// <summary>
    /// 爆発のエフェクトの拡大率を取得する。
    /// </summary>
    public float ImpactScale { get; init; } = 1.0f;
    /// <summary>
    /// 爆発の音の識別子を取得する。空なら鳴らさない。
    /// </summary>
    public string ImpactSound { get; init; } = string.Empty;
    /// <summary>
    /// 撃った瞬間に撃ち出す位置で出すEffekseerエフェクトのPathを取得する。空なら出さない。
    /// </summary>
    public string LaunchEffect { get; init; } = string.Empty;
    /// <summary>
    /// 撃った瞬間の音の識別子を取得する。空なら鳴らさない。
    /// </summary>
    public string LaunchSound { get; init; } = string.Empty;
    /// <summary>
    /// 着弾点に床の予告（円）を出すかを取得する。モーションから着弾点が読めない弾（隕石）だけに使う。
    /// </summary>
    public bool Telegraph { get; init; }
    /// <summary>
    /// 追うのをやめて向きが決まった時に、その向きの先の地形の着弾点へ床の予告（円）を出すかを取得する。
    /// 一度画面の外へ出てから落ちてくる追尾弾に使う。地形に当たらない向きなら出さない。
    /// </summary>
    public bool HomingEndTelegraph { get; init; }
    /// <summary>
    /// 弾の真下の地形へ落とす丸い影の半径（m）を取得する。0なら出さない。着弾点の予告ではなく、今どこを飛んでいるかを示す。
    /// </summary>
    public float ShadowRadius { get; init; }
    /// <summary>
    /// 丸い影に使う床の投影MaterialのPack内参照を取得する。影の半径が0より大きい時は必須。
    /// </summary>
    public string ShadowMaterial { get; init; } = string.Empty;
    /// <summary>
    /// 爆発した時に、命中の有無と関係なく実行するイベント（カメラの揺れなど）を取得する。
    /// </summary>
    public ImmutableList<TimelineEvent> ImpactEvents { get; init; } = [];

    /// <summary>
    /// イベントの種類を初期化する。
    /// </summary>
    public ProjectileTimelineEvent() {

        Type = "projectile";

    }

}
