namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Player内でJSONの名前や取消窓、描画部品の名前を参照する文字列を1か所にまとめる。
/// </summary>
internal static class PlayerKeys {

    /// <summary>
    /// Timelineの取消窓の名前を定義する。
    /// </summary>
    internal static class Cancel {

        /// <summary>
        /// 回避へ移れる取消窓の名前。
        /// </summary>
        internal const string Dodge = "dodge";
        /// <summary>
        /// 通常攻撃へ移れる取消窓の名前。
        /// </summary>
        internal const string Attack = "attack";
        /// <summary>
        /// 移動へ移れる取消窓の名前。
        /// </summary>
        internal const string Move = "move";

    }
    /// <summary>
    /// Profileのstates.<State>.variantsに置く、Phase別の表示の名前を定義する。
    /// </summary>
    internal static class Variant {

        /// <summary>
        /// 空中の踏み切り（一段目の予備動作と起動）の表示名。
        /// </summary>
        internal const string AirStart = "Start";
        /// <summary>
        /// 空中の上昇・落下の表示名。
        /// </summary>
        internal const string Air = "Air";
        /// <summary>
        /// 空中の二段目の表示名。
        /// </summary>
        internal const string Double = "Double";
        /// <summary>
        /// 接地直後の着地の表示名。
        /// </summary>
        internal const string Land = "Land";
        /// <summary>
        /// 強攻撃の構えの表示名。
        /// </summary>
        internal const string WindUp = "WindUp";
        /// <summary>
        /// 強攻撃の溜めの表示名。
        /// </summary>
        internal const string Hold = "Hold";
        /// <summary>
        /// 移動の走りの表示名。
        /// </summary>
        internal const string Run = "Run";
        /// <summary>
        /// 死亡Clipの終了後の表示名。
        /// </summary>
        internal const string Finished = "Finished";
        /// <summary>
        /// 蒼球を投げる動作の表示名。
        /// </summary>
        internal const string Throwing = "Throwing";

    }
    /// <summary>
    /// スキルの描画部品を選ぶVisualGroupの名前を定義する。
    /// </summary>
    internal static class VisualGroup {

        /// <summary>
        /// スキルの中心の描画部品の名前。
        /// </summary>
        internal const string Main = "main";
        /// <summary>
        /// 閃光の妖精の群れの描画部品の名前。
        /// </summary>
        internal const string Projectiles = "projectiles";
        /// <summary>
        /// 閃光の反撃の描画部品の名前。
        /// </summary>
        internal const string Counter = "counter";
        /// <summary>
        /// 重力拘束の床の描画部品の名前。
        /// </summary>
        internal const string Gravity = "gravity";
        /// <summary>
        /// 重力拘束の圧の描画部品の名前。
        /// </summary>
        internal const string GravityPressure = "gravityPressure";
        /// <summary>
        /// 重力拘束の天井の描画部品の名前。
        /// </summary>
        internal const string GravityCeiling = "gravityCeiling";

    }

}
