using Musoq.Plugins;
using Musoq.Plugins.Attributes;

namespace Musoq.Evaluator.Tests.Fixtures;

public sealed class BatchReadLibrary : LibraryBase
{
    [BindableMethod(ExecutionPermissions = FunctionExecutionPermissions.ConcurrentInvocations)]
    public byte[] ReadBatch([InjectSpecificSource(typeof(BufferFlowEntity))] BufferFlowEntity entity) =>
        SerialBatch(entity);

    [BindableMethod]
    public byte[] SerialBatch([InjectSpecificSource(typeof(BufferFlowEntity))] BufferFlowEntity entity)
    {
        entity.Calls++;
        return entity.Content;
    }
}
