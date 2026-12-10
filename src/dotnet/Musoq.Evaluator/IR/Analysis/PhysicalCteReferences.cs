using System.Collections.Generic;
using Musoq.Evaluator.IR.Expressions;
using Musoq.Evaluator.IR.Physical;
using Musoq.Evaluator.IR.Physical.Nodes;

namespace Musoq.Evaluator.IR.Analysis;

internal static class PhysicalCteReferences
{
    internal static void Count(PhysicalNode node, IDictionary<string, int> counts)
    {
        switch (node)
        {
            case PhysicalCteRefNode reference:
                Add(reference.CteName);
                return;
            case PhysicalSchemaScanNode scan:
                foreach (var argument in scan.Arguments)
                    if (argument is CteCollectionInput relation)
                        Add(relation.CteName);
                return;
        }

        foreach (var child in node.Children)
            Count(child, counts);

        void Add(string name)
        {
            counts.TryGetValue(name, out var current);
            counts[name] = current + 1;
        }
    }
}
