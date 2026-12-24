using System.Buffers;
using System.Text;
using Maestra.Generated;
using Maestra.Tests.Sections;

namespace Maestra.Tests.Budgets;

[CollectionDefinition("Budgets", DisableParallelization = true)]
public sealed class BudgetsCollection;

[Collection("Budgets")]
public class AllocationBudgetTests
{
    const string RouteValue = """{"id":1,"route":"fetch/user/42"}""";
    const string Payload = """{"id":1,"route":"update/user/42","payload":{"name":"Ana","email":"ana@example.com"}}""";

    readonly Orchestrator orchestrator = new(MaestraRoutes.Create(TestJson.Default));

    [Theory]
    [InlineData(RouteValue, 1350)]
    [InlineData(Payload, 1450)]
    public void Byte_dispatch_stays_within_its_allocation_budget(string text, long budget)
    {
        var request = Encoding.UTF8.GetBytes(text);
        var response = new ArrayBufferWriter<byte>(1024);

        AssertBudget(budget, () =>
        {
            response.ResetWrittenCount();
            return orchestrator.HandleAsync(request, response).IsCompletedSuccessfully;
        });
    }

    [Theory]
    [InlineData(RouteValue, 2150)]
    [InlineData(Payload, 2310)]
    public void String_dispatch_stays_within_its_allocation_budget(string request, long budget) =>
        AssertBudget(budget, () => orchestrator.HandleAsync(request).IsCompletedSuccessfully);

    static void AssertBudget(long budget, Func<bool> dispatch)
    {
        for (var i = 0; i < 1_000; i++) Assert.True(dispatch());

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10_000; i++) dispatch();
        var perCall = (GC.GetAllocatedBytesForCurrentThread() - before) / 10_000;

        Assert.True(perCall <= budget, $"Dispatch allocated {perCall} bytes per call; the budget is {budget}.");
    }
}
