using Microsoft.CodeAnalysis;
using System.Collections.Generic;

namespace SourceAnalyzers.Sample.Analyzers;

internal static class PermissionVocabulary
{
    public const int FlagCreate = 1 << 0;
    public const int FlagRead = 1 << 1;
    public const int FlagUpdate = 1 << 2;
    public const int FlagDelete = 1 << 3;
    public const int FlagAdmin = 1 << 4;
    private const int FlagCrud = FlagCreate | FlagRead | FlagUpdate | FlagDelete;
    private const int FlagAll = FlagCrud | FlagAdmin;

    public static readonly (string Name, string Suffix, int Flag)[] PermissionKinds =
    {
        ("Create", "create", FlagCreate),
        ("Read", "read", FlagRead),
        ("Update", "update", FlagUpdate),
        ("Delete", "delete", FlagDelete),
        ("Admin", "admin", FlagAdmin)
    };

    internal static string? ReadModuleName(AttributeData attribute)
    {
        foreach (var argument in attribute.ConstructorArguments)
        {
            if (argument is { Kind: TypedConstantKind.Primitive, Value: string name }
                && !string.IsNullOrWhiteSpace(name))
                return name;
        }

        return null;
    }
    internal static int ReadPermissions(AttributeData attribute)
    {
        foreach (var argument in attribute.ConstructorArguments)
        {
            if (argument is { Kind: TypedConstantKind.Enum, Value: int raw })
                return raw & FlagAll;
        }

        return FlagCrud;
    }
    internal static IEnumerable<string> DeriveKeys(AttributeData attributeData)
    {
        if (attributeData.AttributeClass?.TypeArguments is not [var moduleType])
            yield break;

        var moduleKey = ReadModuleName(attributeData) ?? moduleType.Name.ToLowerInvariant();
        var permissions = ReadPermissions(attributeData);

        foreach (var (_, suffix, flag) in PermissionKinds)
        {
            if ((permissions & flag) != 0)
                yield return $"{moduleKey}.{suffix}";
        }
    }
}