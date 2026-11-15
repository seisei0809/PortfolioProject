using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 飛び道具の撃ち出す向きの決め方。種類ごとに派生し、projectileイベントのaimの名前で登録する。
/// </summary>
internal abstract class ProjectileAim {

    /// <summary>
    /// aimの名前ごとの狙い方を保持する。新しい狙い方は派生クラスと登録1行で足す。
    /// </summary>
    private static readonly Dictionary<string, ProjectileAim> s_aims = new(StringComparer.OrdinalIgnoreCase) {

        ["target"] = new TargetProjectileAim(),
        ["launch"] = new LaunchProjectileAim(),
        ["bone"] = new BoneProjectileAim(),
        ["boneReach"] = new BoneReachProjectileAim()

    };

    /// <summary>
    /// aimの名前から狙い方を返す。未登録の名前は例外にする。
    /// </summary>
    /// <param name="name">projectileイベントのaim</param>
    /// <returns>登録済みの狙い方</returns>
    internal static ProjectileAim Get(string name) => s_aims.TryGetValue(name, out ProjectileAim? aim) ? aim
        : throw new InvalidDataException($"未登録の狙い方です: {name}。指定できる値: {string.Join(", ", s_aims.Keys)}");
    /// <summary>
    /// 新しい狙い方を登録する。
    /// </summary>
    /// <param name="name">aimの名前</param>
    /// <param name="aim">狙い方</param>
    internal static void Register(string name, ProjectileAim aim) => s_aims.Add(name, aim);
    /// <summary>
    /// この狙い方が必要とする項目を検証する。
    /// </summary>
    /// <param name="value">飛び道具の設定</param>
    /// <param name="path">設定元のPath</param>
    internal virtual void Validate(ProjectileTimelineEvent value, string path) {
    }
    /// <summary>
    /// 撃ち出す時の初速を求める。
    /// </summary>
    /// <param name="shot">撃つボス・設定・撃ち出す位置・扇の角度・相手の速度</param>
    /// <returns>初速（m/秒）</returns>
    internal abstract Vector3 InitialVelocity(in ProjectileShot shot);

    /// <summary>
    /// 撃ち出す位置から狙う点へ、速さで決まる時間で届く初速を返す。重力で落ちる分は上向きの初速で打ち消す。
    /// </summary>
    /// <param name="origin">撃ち出す位置</param>
    /// <param name="aim">狙う点</param>
    /// <param name="speed">狙う点までの距離を進む速さ（m/秒）</param>
    /// <param name="gravity">下向きの重力（m/秒²）</param>
    /// <returns>初速（m/秒）。狙う点が撃ち出す位置と重なる時はnull</returns>
    protected static Vector3? BallisticVelocity(Vector3 origin, Vector3 aim, float speed, float gravity) {

        Vector3 delta = aim - origin;
        float distance = delta.Length();
        if (distance < 1.0e-3f) {

            return null;

        }
        float time = distance / speed;
        return delta / time + Vector3.UnitY * (0.5f * gravity * time);

    }

}
