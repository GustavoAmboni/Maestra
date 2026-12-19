using System.Buffers;
using System.Text;
using Maestro.Generated;
using Maestro.Tests.Sections;

namespace Maestro.Tests.Budgets;

[CollectionDefinition("Budgets", DisableParallelization = true)]
public sealed class BudgetsCollection;

[Collection("Budgets")]
public class AllocationBudgetTests
{
    const long BytesPerCallBudget = 1312;

    [Fact]
    public void Dispatch_stays_within_its_allocation_budget()
    {
        var orchestrator = new Orchestrator(MaestroRoutes.Create(TestJson.Default));
        var request = Encoding.UTF8.GetBytes("""{"id":1,"route":"fetch/user/42"}""");
        var response = new ArrayBufferWriter<byte>(1024);
        for (var i = 0; i < 1_000; i++) Dispatch(orchestrator, request, response);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10_000; i++) Dispatch(orchestrator, request, response);
        var perCall = (GC.GetAllocatedBytesForCurrentThread() - before) / 10_000;

        Assert.True(perCall <= BytesPerCallBudget, $"Dispatch allocated {perCall} bytes per call; the budget is {BytesPerCallBudget}.");
    }

    static void Dispatch(Orchestrator orchestrator, byte[] request, ArrayBufferWriter<byte> response)
    {
        response.ResetWrittenCount();
        var pending = orchestrator.HandleAsync(request, response);
        Assert.True(pending.IsCompletedSuccessfully);
    }
}
