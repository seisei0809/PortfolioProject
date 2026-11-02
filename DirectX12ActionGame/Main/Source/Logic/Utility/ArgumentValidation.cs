using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Seisei3DActionGame;

/// <summary>
/// 公開操作の引数と生存状態を検証し、日本語の理由を持つ標準例外を送出する。
/// </summary>
internal static class ArgumentValidation {

    /// <summary>
    /// 必須の参照を検証し、呼び出し元でも非nullとして扱えるようにする。
    /// </summary>
    /// <param name="value">検証する参照</param>
    /// <param name="paramName">呼び出し元の引数名</param>
    internal static void NotNull([NotNull] object? value, [CallerArgumentExpression(nameof(value))] string? paramName = null) {

        if (value is null) {

            throw new ArgumentNullException(paramName, "参照にはnullを指定できません。");

        }

    }
    /// <summary>
    /// 負の値を受け付けない引数を検証する。
    /// </summary>
    /// <param name="value">検証する数値</param>
    /// <param name="paramName">呼び出し元の引数名</param>
    internal static void Nonnegative<T>(T value, [CallerArgumentExpression(nameof(value))] string? paramName = null) where T : INumberBase<T> {

        if (T.IsNegative(value)) {

            throw new ArgumentOutOfRangeException(paramName, "0以上の値を指定してください。");

        }

    }
    /// <summary>
    /// 破棄済みのオブジェクトへの操作を拒否する。
    /// </summary>
    /// <param name="condition">破棄されている場合はtrue</param>
    /// <param name="instance">操作しようとしているオブジェクト</param>
    internal static void NotDisposed([DoesNotReturnIf(true)] bool condition, object instance) {

        if (condition) {

            throw new ObjectDisposedException(instance.GetType().FullName, "このオブジェクトはすでに破棄されています。");

        }

    }

}
