using System.Globalization;
using System.Text;
using Musoq.Evaluator.IR.Planning;
using Musoq.Parser.Nodes.InterpretationSchema;

namespace Musoq.Evaluator.Visitors;

internal static class BinaryBatchCodeEmitter
{
    internal static void AppendRecordCount(StringBuilder builder, BinaryBatchLayout layout, int maximum)
    {
        builder.AppendLine("    private static int __MusoqCountRecords(ReadOnlySpan<byte> bytes)");
        builder.AppendLine("    {");
        if (layout.LengthOffset is int length)
        {
            builder.AppendLine("        var count = 0;");
            builder.AppendLine("        while (!bytes.IsEmpty)");
            builder.AppendLine("        {");
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"            if (bytes.Length < {layout.PrefixBytes} || count >= {maximum}) return -1;"
            );
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"            var size = {layout.PrefixBytes} + bytes[{length}];"
            );
            builder.AppendLine("            if (size > bytes.Length) return -1;");
            builder.AppendLine("            bytes = bytes.Slice(size);");
            builder.AppendLine("            count++;");
            builder.AppendLine("        }");
            builder.AppendLine("        return count;");
        }
        else
        {
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"        var count = bytes.Length / {layout.PrefixBytes};"
            );
            builder.AppendLine(
                CultureInfo.InvariantCulture,
                $"        return count <= {maximum} && bytes.Length % {layout.PrefixBytes} == 0 ? count : -1;"
            );
        }
        builder.AppendLine("    }");
    }

    internal static void AppendRead(StringBuilder builder, string fullClassName, BinaryBatchLayout layout)
    {
        // On malformed input the normal status path below supplies the original
        // failure location, field name, nested schema and repeat-limit diagnostics.
        builder.AppendLine("        var __recordCount = __MusoqCountRecords(data.Slice(offset));");
        builder.AppendLine("        if (__recordCount >= 0)");
        builder.AppendLine("        {");
        if (layout.Materialize)
            AppendItems(builder, fullClassName, layout);
        builder.AppendLine(
            CultureInfo.InvariantCulture,
            $"            return global::Musoq.Schema.Interpreters.ParseAttempt<{fullClassName}>.Success(({fullClassName})this);"
        );
        builder.AppendLine("        }");
    }

    private static void AppendItems(StringBuilder builder, string fullClassName, BinaryBatchLayout layout)
    {
        var item = "global::" + InterpretationCSharpNames.Qualified(layout.ItemType);
        var property = InterpretationCSharpNames.Identifier(layout.Field);
        builder.AppendLine("            var __remaining = data.Slice(offset);");
        builder.AppendLine(CultureInfo.InvariantCulture, $"            var __records = new {item}[__recordCount];");
        builder.AppendLine("            for (var __index = 0; __index < __recordCount; __index++)");
        builder.AppendLine("            {");
        builder.AppendLine(CultureInfo.InvariantCulture, $"                var __item = new {item}();");
        if (layout.LengthOffset is int length)
            builder.AppendLine(CultureInfo.InvariantCulture, $"                var __tail = __remaining[{length}];");
        foreach (var field in layout.Fields)
        {
            var name = InterpretationCSharpNames.Identifier(field.Name);
            if (field.Nested is not { } child)
            {
                builder.AppendLine(CultureInfo.InvariantCulture, $"                __item.{name} = {Read(field)};");
                continue;
            }

            var nested = "global::" + InterpretationCSharpNames.Qualified(child.ItemType);
            builder.AppendLine(CultureInfo.InvariantCulture, $"                __item.{name} = new {nested}();");
            foreach (var member in child.Fields)
            {
                var propertyName = InterpretationCSharpNames.Identifier(member.Name);
                var value = Read(member with { Offset = field.Offset + member.Offset });
                builder.AppendLine(
                    CultureInfo.InvariantCulture,
                    $"                __item.{name}.{propertyName} = {value};"
                );
            }
        }
        var tail = layout.LengthOffset.HasValue ? " + __tail" : string.Empty;
        builder.AppendLine("                __records[__index] = __item;");
        builder.AppendLine(
            CultureInfo.InvariantCulture,
            $"                __remaining = __remaining.Slice({layout.PrefixBytes}{tail});"
        );
        builder.AppendLine("            }");
        builder.AppendLine(
            CultureInfo.InvariantCulture,
            $"            (({fullClassName})this).{property} = __records;"
        );
    }

    private static string Read(BinaryBatchField field) =>
        field.Type switch
        {
            PrimitiveTypeNode primitive => BinaryPrimitiveCodeEmitter.Read(
                primitive,
                $"__remaining.Slice({field.Offset}, {primitive.FixedSizeBytes})"
            ),
            BitsTypeNode packed =>
                $"(byte)((__remaining[{field.Offset}] >> {field.BitOffset}) & {(1 << packed.BitCount) - 1})",
            ByteArrayTypeNode => $"__remaining.Slice({field.Offset}, __tail).ToArray()",
            _ => throw new InvalidOperationException("Unsupported batch field."),
        };
}
