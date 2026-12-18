using Microsoft.CodeAnalysis;

namespace Seisei3DAction.Build;

/// <summary>
/// SceneComponent属性の検証で通知する診断のID・文面・重要度を定義する。
/// </summary>
internal static class SceneComponentDiagnostics {

    /// <summary>
    /// 登録名が空の場合の診断を保持する。
    /// </summary>
    internal static readonly DiagnosticDescriptor InvalidName = new(
        "S3D001",
        "Scene Component名が空です",
        "'{0}' のSceneComponent名には空でない文字列を指定してください",
        "SceneComponent",
        DiagnosticSeverity.Error,
        true);
    /// <summary>
    /// Sceneから生成できない型に属性を付けた場合の診断を保持する。
    /// </summary>
    internal static readonly DiagnosticDescriptor InvalidType = new(
        "S3D002",
        "Scene Component型が不正です",
        "'{0}' は参照可能な非抽象・非ジェネリックのComponent派生クラスにしてください",
        "SceneComponent",
        DiagnosticSeverity.Error,
        true);
    /// <summary>
    /// 大文字・小文字を区別せず登録名が重複した場合の診断を保持する。
    /// </summary>
    internal static readonly DiagnosticDescriptor DuplicateName = new(
        "S3D003",
        "Scene Component名が重複しています",
        "SceneComponent名 '{0}' は '{1}' と '{2}' で重複しています（大文字・小文字を区別しません）",
        "SceneComponent",
        DiagnosticSeverity.Error,
        true);
    /// <summary>
    /// publicで引数なしのコンストラクターがない場合の診断を保持する。
    /// </summary>
    internal static readonly DiagnosticDescriptor MissingConstructor = new(
        "S3D004",
        "Scene Componentを生成できません",
        "'{0}' にはpublicで引数なしのコンストラクタが必要です",
        "SceneComponent",
        DiagnosticSeverity.Error,
        true);

}
