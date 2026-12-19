// === Parsed Query ===
/*
with recursive edges (SourceId, TargetId) as (select SourceId, TargetId from values {( SourceId: 1, TargetId: 2 ), ( SourceId: 2, TargetId: 3 )} e), reachable (Id, Depth) as (select Id, 0 from values {( Id: 1 )} seed union (Id) select e.TargetId, r.Depth + 1 from reachable r inner join edges e on e.SourceId = r.Id) select Id, Depth from reachable order by Id
*/

// === Logical Plan ===
/*
Cte
  Definition [edges]
    MultiStatement
      Project [e.SourceId as SourceId, e.TargetId as TargetId]
        ValuesScan [2 rows as e]
  Definition [reachable]
    RecursiveCte [reachable] [Keyed: Id]
      Anchor
        MultiStatement
          Project [seed.Id as Id, 0 as Depth]
            ValuesScan [1 rows as seed]
      RecursiveMember
        MultiStatement
          Project [r.Id as r.Id, r.Depth as r.Depth, e.SourceId as e.SourceId, e.TargetId as e.TargetId]
            Join [Inner] [(e.SourceId = r.Id)]
              CteRef [reachable as r]
              CteRef [edges as e]
          Project [e.TargetId as TargetId, (r.Depth + 1) as r.Depth + 1]
            CteRef [re as re]
  Query
    MultiStatement
      Sort [reachable.Id]
        Project [reachable.Id as Id, reachable.Depth as Depth]
          CteRef [reachable as reachable]
*/

// === Physical Plan ===
/*
PhysicalCte
  Definition [edges]
    PhysicalMultiStatement
      PhysicalProject [e.SourceId as SourceId, e.TargetId as TargetId]
        PhysicalValuesScan [2 rows as e]
  Definition [reachable]
    PhysicalRecursiveCte [reachable] [Keyed: Id]
      Anchor
        PhysicalMultiStatement
          PhysicalProject [seed.Id as Id, 0 as Depth]
            PhysicalValuesScan [1 rows as seed]
      Invariant [__recursive_reachable_invariant_0; ExistingHashIndex; fields SourceId, TargetId]
        PhysicalCteRef [edges as e]
      RecursiveMember
        PhysicalMultiStatement
          PhysicalProject [r.Id as r.Id, r.Depth as r.Depth, e.TargetId as e.TargetId]
            PhysicalHashJoin [Inner] [build: e.SourceId] [probe: r.Id]
              PhysicalCteRef [reachable as r]
              PhysicalCteRef [__recursive_reachable_invariant_0 as e]
          PhysicalProject [e.TargetId as TargetId, (r.Depth + 1) as r.Depth + 1]
            PhysicalCteRef [re as re]
  Query
    PhysicalMultiStatement
      PhysicalSort [reachable.Id]
        PhysicalProject [reachable.Id as Id, reachable.Depth as Depth]
          PhysicalCteRef [reachable as reachable]
*/

// === Execution Plan ===
/*
ExecutionPlan [compiled]
  Shapes
    UnknownShape [ValuesRowShape]
      SourceId: int <- field SourceId
      TargetId: int <- field TargetId
    Generated [Cte0Row0]
      SourceId: int <- field SourceId
      TargetId: int <- field TargetId
    HashPayload [Cte0HashPayload0]
      SourceId: int <- field SourceId
      TargetId: int <- field TargetId
    UnknownShape [ValuesRowShape]
      Id: int <- field Id
    Generated [Cte1Row0]
      Id: int <- field Id
      Depth: int <- field Depth
    TableRow [r]
      Id: int <- field Id
      Depth: int <- field Depth
    TableRow [e]
      SourceId: int <- field SourceId
      TargetId: int <- field TargetId
    TableRow [reachable]
      Id: int <- field Id
      Depth: int <- field Depth
    Generated [ResultRow0]
      Id: int <- field Id
      Depth: int <- field Depth

  Body
    PhaseBoundary [Begin]
    PhaseBoundary [From]
    PhaseBoundary [Begin:cte0]
    PhaseBoundary [Select]
    PhaseBoundary [From:cte0]
    CreateValuesRows [cte0_eRows: eValuesB352CAC4Row0 x 2]
    CreateTable [cte0: Cte0Row0]
    CreateHash [cte0HashSidecar0Sourceid: int -> Row]
    ForEach [e in cte0_eRows]
      CreateGeneratedRow [cte0SidecarRow0 <- Cte0Row0(SourceId: e.SourceId, TargetId: e.TargetId)]
      AppendExistingRow [cte0 <- cte0SidecarRow0]
      CreateHashPayload [cte0SidecarPayload0 <- Cte0HashPayload0(SourceId: e.SourceId, TargetId: e.TargetId)]
      HashAdd [cte0HashSidecar0Sourceid[e.SourceId] += cte0SidecarPayload0]
    StoreCteIndex [cte0HashSidecar0Sourceid -> _cteIndexResults.Slot0 Hash]
    PhaseBoundary [Select:cte0]
    StoreTable [cte0 -> _cteRowResults.Slot0: List<Cte0Row0>]
    PhaseBoundary [End:cte0]
    PhaseBoundary [Begin:cte1]
    PhaseBoundary [From:cte1]
    RecursiveCte [reachable; result cte1; frontiers cte1CurrentFrontier, cte1NextFrontier; identity Keyed via cte1Seen (Id); max iterations 1000; max rows 10000000; max snapshot rows 10000000]
      Anchor
        CreateValuesRows [cte1CurrentFrontier_seedRows: seedValues0C8F87F6Row0 x 1]
        ForEach [seed in cte1CurrentFrontier_seedRows]
          RecursiveAppend [cte1CurrentFrontier <- Cte1Row0(Id: seed.Id, Depth: 0); identity cte1Seen (Id); guard cte1.Count + cte1CurrentFrontier.Count < 10000000]
      InvariantSetup
        LoadCteIndex [cte1Invariant0Hash <- _cteIndexResults.Slot0 Hash: int]
      RecursiveMember
        ForEach [r in cte1CurrentFrontier]
          HashProbe [cte1Invariant0Hash[r.Id] -> cte1Invariant0HashMatches]
            ForEach [e in cte1Invariant0HashMatches]
              RecursiveAppend [cte1NextFrontier <- Cte1Row0(Id: e.TargetId, Depth: (r.Depth + 1)); identity cte1Seen (Id); guard cte1.Count + cte1NextFrontier.Count < 10000000]
    PhaseBoundary [Select:cte1]
    StoreTable [cte1 -> _cteRowResults.Slot1: List<Cte1Row0>]
    PhaseBoundary [End:cte1]
    CreateShapeRows [result: ResultShape0 from ResultRow0]
    ForEach [reachable in _cteRowResults.Slot1]
      AppendShape [result <- ResultShape0(Id: reachable.Id, Depth: reachable.Depth)]
    SortOwnedBuffer [result by Id ASC, stable sequence __musoqSequence]
    ReturnRows [resultSorted: ResultShape0 from owned buffer result]
*/

// === Generated C# ===

// === SyntaxTree:  ===
namespace GeneratedSample_Q204_RecursivePriorValuesCteEdges
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.Extensions.Logging;
    using Musoq.Schema;
    using Musoq.Schema.Optimization;
    using Musoq.Runtime;
    using Musoq.Runtime.Tables;
    using Musoq.Runtime.Helpers;
    using Musoq.Schema.DataSources;
    using System.Linq;

    public sealed class CompiledQuery : BaseOperations, IRowRunnable, IQueryProgressSource, IParameterizedRunnable, ITypedParameterizedRunnable
    {
        private static readonly Column[] __columns_compiled_cte0_0 = new Column[]
        {
            new Column("SourceId", typeof(int), 0),
            new Column("TargetId", typeof(int), 1)
        };
        private static readonly Column[] __columns_compiled_result_1 = new Column[]
        {
            new Column("Id", typeof(int), 0),
            new Column("Depth", typeof(int), 1)
        };
        public ILogger Logger { get; set; }
        public IReadOnlyList<ScriptParameterContract> ParameterContracts { get; } = Array.Empty<ScriptParameterContract>();
        public IReadOnlyList<ScriptParameterDefinition> ParameterDefinitions { get; } = Array.Empty<ScriptParameterDefinition>();
        public ISchemaProvider Provider { get; set; }
        public ResultColumns ResultColumns { get; } = new ResultColumns(__columns_compiled_result_1);
        public IReadOnlyDictionary<string, SourceExecutionPlan> SourceExecutionPlans { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyList<SourceRuntimeSettingDescription>> SourceRuntimeSettingDescriptionsBySourceContextId { get; set; }
        public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> SourceRuntimeSettingsBySourceContextId { get; set; }
        public TypedParameterSnapshot TypedParameters { get; set; } = TypedParameterSnapshot.Empty;

        public event DataSourceEventHandler DataSourceProgress;
        public event QueryPhaseEventHandler PhaseChanged;
        public event QueryProgressEventHandler QueryProgress;
        public IEnumerable<IReadOnlyRow> Stream(QueryRunContext queryContext)
        {
            return ComputeRows_compiled_0(queryContext.Provider!, queryContext.SourceRuntimeSettingsBySourceContextId, queryContext.SourceExecutionPlans, queryContext.Logger!, queryContext);
        }

        private IEnumerable<ResultShape0> ComputeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
        {
            foreach (var __musoqShapeRow in ComputeShapeRows_compiled_0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, queryContext))
            {
                yield return __musoqShapeRow;
            }
        }

        private IEnumerable<ResultShape0> ComputeShapeRows_compiled_0(ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, ILogger logger, QueryRunContext queryContext)
        {
            var token = queryContext.CancellationToken;
            var __musoqProgressContext = queryContext.QueryProgress == null ? null : queryContext;
            Action<string, QueryPhase> OnPhaseChanged = queryContext.NotifyPhaseChanged;
            DataSourceEventHandler OnDataSourceProgress = queryContext.NotifyDataSourceProgress;
            QueryProgressEventHandler OnQueryProgress = queryContext.QueryProgress;
            try
            {
                var _cteRowResults = new CteRowResults();
                var _cteIndexResults = new CteIndexResults();
                var __musoqExecutionState = ExecutionState.Capture(queryContext.TypedParameters);
                ScriptParameterBinder.ValidateNoUnknownParameters(__musoqExecutionState, Array.Empty<string>());
                OnPhaseChanged("compiled", QueryPhase.Begin);
                OnPhaseChanged("compiled", QueryPhase.From);
                OnPhaseChanged("compiled", QueryPhase.Select);
                _cteRowResults.Slot0 = BuildCte0(provider, sourceRuntimeSettingsBySourceContextId, sourceExecutionPlans, logger, token, __musoqProgressContext, OnDataSourceProgress, OnQueryProgress, OnPhaseChanged, _cteRowResults, _cteIndexResults);
                OnPhaseChanged("compiled:cte1", QueryPhase.Begin);
                try
                {
                    OnPhaseChanged("compiled:cte1", QueryPhase.From);
                    var cte1 = new List<Cte1Row0>();
                    var cte1CurrentFrontier = new List<Cte1Row0>();
                    var cte1NextFrontier = new List<Cte1Row0>();
                    var cte1Seen = new HashSet<int>();
                    int __cte1Iteration = 0;
                    int __cte1CancellationCounter = 0;
                    seedValues0C8F87F6Row0[] cte1CurrentFrontier_seedRows = new seedValues0C8F87F6Row0[]
                    {
                        new seedValues0C8F87F6Row0(1)
                    };
                    foreach (var seed in cte1CurrentFrontier_seedRows)
                    {
                        token.ThrowIfCancellationRequested();
                        var __cte1CurrentFrontierCandidate0 = seed.Id;
                        var __cte1CurrentFrontierCandidate1 = 0;
                        if (cte1Seen.Add(__cte1CurrentFrontierCandidate0))
                        {
                            if (cte1.Count + cte1CurrentFrontier.Count >= 10000000)
                            {
                                throw new global::Musoq.Runtime.Exceptions.RecursiveCteLimitExceededException("reachable", global::Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ7008_RecursiveCteRowLimitExceeded, 10000000);
                            }

                            cte1CurrentFrontier.Add(new Cte1Row0(__cte1CurrentFrontierCandidate0, __cte1CurrentFrontierCandidate1));
                        }
                    }

                    cte1.AddRange(cte1CurrentFrontier);
                    if (cte1CurrentFrontier.Count > 0)
                    {
                        var cte1Invariant0Hash = _cteIndexResults.Slot0;
                        while (cte1CurrentFrontier.Count > 0)
                        {
                            if ((__cte1Iteration & 63) == 0)
                            {
                                token.ThrowIfCancellationRequested();
                            }

                            if (__cte1Iteration >= 1000)
                            {
                                throw new global::Musoq.Runtime.Exceptions.RecursiveCteLimitExceededException("reachable", global::Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ7007_RecursiveCteIterationLimitExceeded, 1000);
                            }

                            __cte1Iteration++;
                            cte1NextFrontier.Clear();
                            for (int cte1CurrentFrontierIndex = 0; cte1CurrentFrontierIndex < cte1CurrentFrontier.Count; ++cte1CurrentFrontierIndex)
                            {
                                if (cte1CurrentFrontierIndex != 0 && (cte1CurrentFrontierIndex & 1023) == 0)
                                {
                                    token.ThrowIfCancellationRequested();
                                }

                                Cte1Row0 r = (Cte1Row0)cte1CurrentFrontier[cte1CurrentFrontierIndex];
                                int key = r.Id;
                                if (cte1Invariant0Hash.TryGetValue(key, out var cte1Invariant0HashMatches))
                                {
                                    foreach (var e in cte1Invariant0HashMatches)
                                    {
                                        ++__cte1CancellationCounter;
                                        if ((__cte1CancellationCounter & 1023) == 0)
                                        {
                                            token.ThrowIfCancellationRequested();
                                        }

                                        var __cte1NextFrontierCandidate0 = e.TargetId;
                                        var __cte1NextFrontierCandidate1 = (r.Depth + 1);
                                        if (cte1Seen.Add(__cte1NextFrontierCandidate0))
                                        {
                                            if (cte1.Count + cte1NextFrontier.Count >= 10000000)
                                            {
                                                throw new global::Musoq.Runtime.Exceptions.RecursiveCteLimitExceededException("reachable", global::Musoq.Abstractions.Diagnostics.DiagnosticCode.MQ7008_RecursiveCteRowLimitExceeded, 10000000);
                                            }

                                            cte1NextFrontier.Add(new Cte1Row0(__cte1NextFrontierCandidate0, __cte1NextFrontierCandidate1));
                                        }
                                    }
                                }
                            }

                            cte1.AddRange(cte1NextFrontier);
                            var __cte1FrontierSwap = cte1CurrentFrontier;
                            cte1CurrentFrontier = cte1NextFrontier;
                            cte1NextFrontier = __cte1FrontierSwap;
                        }
                    }

                    OnPhaseChanged("compiled:cte1", QueryPhase.Select);
                    _cteRowResults.Slot1 = cte1;
                }
                finally
                {
                    OnPhaseChanged("compiled:cte1", QueryPhase.End);
                }

                var result = new List<ResultShape0>();
                var __storedTable1Rows = _cteRowResults.Slot1;
                for (int __storedTable1Index = 0; __storedTable1Index < __storedTable1Rows.Count; ++__storedTable1Index)
                {
                    if ((__storedTable1Index & 1023) == 0)
                    {
                        token.ThrowIfCancellationRequested();
                    }

                    Cte1Row0 reachable = __storedTable1Rows[__storedTable1Index];
                    result.Add(new ResultShape0(reachable.Id, reachable.Depth) { __musoqSequence = result.Count });
                }

                result.Sort(Comparer<ResultShape0>.Create((left, right) =>
                {
                    var comparison = left.Id.CompareTo(right.Id);
                    if (comparison != 0)
                        return comparison;
                    return left.__musoqSequence.CompareTo(right.__musoqSequence);
                }));
                return result;
            }
            finally
            {
                try
                {
                    __musoqProgressContext?.CompleteQueryProgress();
                }
                finally
                {
                    OnPhaseChanged("compiled", QueryPhase.End);
                }
            }
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private void OnDataSourceProgress(object sender, DataSourceEventArgs e)
        {
            DataSourceProgress?.Invoke(this, e);
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private void OnPhaseChanged(string queryId, QueryPhase phase)
        {
            PhaseChanged?.Invoke(this, new QueryPhaseEventArgs(queryId, phase));
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static List<Cte0Row0> BuildCte0(Musoq.Schema.ISchemaProvider provider, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> sourceRuntimeSettingsBySourceContextId, IReadOnlyDictionary<string, SourceExecutionPlan> sourceExecutionPlans, Microsoft.Extensions.Logging.ILogger logger, CancellationToken token, QueryRunContext? __musoqProgressContext, Musoq.Schema.DataSourceEventHandler OnDataSourceProgress, Musoq.Runtime.QueryProgressEventHandler OnQueryProgress, Action<string, QueryPhase> OnPhaseChanged, CteRowResults _cteRowResults, CteIndexResults _cteIndexResults)
        {
            OnPhaseChanged("compiled:cte0", QueryPhase.Begin);
            try
            {
                eValuesB352CAC4Row0[] cte0_eRows = new eValuesB352CAC4Row0[]
                {
                    new eValuesB352CAC4Row0(1, 2),
                    new eValuesB352CAC4Row0(2, 3)
                };
                var cte0 = new List<Cte0Row0>();
                var cte0HashSidecar0Sourceid = new Dictionary<int, HashJoinBucket<Cte0HashPayload0>>();
                foreach (var e in cte0_eRows)
                {
                    token.ThrowIfCancellationRequested();
                    Cte0Row0 cte0SidecarRow0 = new Cte0Row0(e.SourceId, e.TargetId);
                    cte0.Add(cte0SidecarRow0);
                    Cte0HashPayload0 cte0SidecarPayload0 = new Cte0HashPayload0(e.SourceId, e.TargetId);
                    int cte0HashSidecar0SourceidKey0 = e.SourceId;
                    {
                        ref var cte0HashSidecar0SourceidBucket0 = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrAddDefault(cte0HashSidecar0Sourceid, cte0HashSidecar0SourceidKey0, out var cte0HashSidecar0SourceidBucket0Exists);
                        if (!cte0HashSidecar0SourceidBucket0Exists)
                        {
                            cte0HashSidecar0SourceidBucket0 = new HashJoinBucket<Cte0HashPayload0>(cte0SidecarPayload0);
                        }
                        else
                        {
                            cte0HashSidecar0SourceidBucket0.Add(cte0SidecarPayload0);
                        }
                    }
                }

                _cteIndexResults.Slot0 = cte0HashSidecar0Sourceid;
                return cte0;
            }
            finally
            {
                OnPhaseChanged("compiled:cte0", QueryPhase.End);
            }
        }

        private readonly struct Cte0HashPayload0
        {
            public readonly int SourceId;
            public readonly int TargetId;
            public Cte0HashPayload0(int SourceId, int TargetId)
            {
                this.SourceId = SourceId;
                this.TargetId = TargetId;
            }
        }

        private sealed class Cte0Row0
        {
            public Cte0Row0(int __value0, int __value1)
            {
                SourceId = __value0;
                TargetId = __value1;
            }

            public int SourceId { get; }
            public int TargetId { get; }
        }

        private readonly struct Cte1Row0
        {
            public Cte1Row0(int Id, int Depth)
            {
                this.Id = Id;
                this.Depth = Depth;
            }

            public int Id { get; }
            public int Depth { get; }
        }

        private sealed class CteIndexResults
        {
            public Dictionary<int, HashJoinBucket<Cte0HashPayload0>> Slot0;
        }

        private sealed class CteRowResults
        {
            public List<Cte0Row0> Slot0;
            public List<Cte1Row0> Slot1;
        }

        private sealed class ResultRow0 : Row
        {
            public ResultRow0(int __value0, int __value1)
            {
                Id = __value0;
                Depth = __value1;
            }

            public override int Count => 2;
            public int Depth { get; private set; }
            public int Id { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Depth = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Depth),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Id" => true,
                "Depth" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Depth, ref visitor);
            }
        }

        private sealed class ResultShape0 : Row
        {
            public ResultShape0(int Id, int Depth)
            {
                this.Id = Id;
                this.Depth = Depth;
            }

            public override int Count => 2;
            public int Depth { get; private set; }
            public int Id { get; private set; }
            public int __musoqSequence { get; init; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Depth = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Depth),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Id" => true,
                "Depth" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.Depth, ref visitor);
            }
        }

        private sealed class eValuesB352CAC4Row0 : Row
        {
            public eValuesB352CAC4Row0(int __value0, int __value1)
            {
                SourceId = __value0;
                TargetId = __value1;
            }

            public override int Count => 2;
            public int SourceId { get; private set; }
            public int TargetId { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.SourceId = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.TargetId = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.SourceId),
                1 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.TargetId),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "SourceId" => true,
                "TargetId" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.SourceId, ref visitor);
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(1, this.TargetId, ref visitor);
            }
        }

        private sealed class seedValues0C8F87F6Row0 : Row
        {
            public seedValues0C8F87F6Row0(int __value0)
            {
                Id = __value0;
            }

            public override int Count => 1;
            public int Id { get; private set; }

            public override void AssignValue<T>(int columnNumber, T value)
            {
                global::Musoq.Runtime.Tables.TypedColumnRead.Discard<T>(columnNumber switch
                {
                    0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id = global::Musoq.Runtime.Tables.TypedColumnRead.Read<int, T>(value)),
                    _ => throw new ArgumentOutOfRangeException(nameof(columnNumber))
                });
            }

            public override T GetValue<T>(int columnIndex) => columnIndex switch
            {
                0 => global::Musoq.Runtime.Tables.TypedColumnRead.Read<T, int>(this.Id),
                _ => throw new ArgumentOutOfRangeException(nameof(columnIndex))
            };
            public override bool HasColumn(string name) => name switch
            {
                "Id" => true,
                _ => false

            };
            public override void VisitColumns<TVisitor>(ref TVisitor visitor)
            {
                global::Musoq.Runtime.Tables.TypedColumnVisit.Apply(0, this.Id, ref visitor);
            }
        }
    }
}
