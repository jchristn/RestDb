namespace RestDb.Test.Xunit;

using System.Threading.Tasks;
using RestDb.Test.Shared;
using Touchstone.Xunit2Adapter;
using global::Xunit;
using global::Xunit.Abstractions;

public sealed class RestDbTouchstoneXunitTests
{
    private readonly ITestOutputHelper _Output;

    public RestDbTouchstoneXunitTests(ITestOutputHelper output)
    {
        _Output = output;
    }

    public static TheoryData<TouchstoneXunit2Case> TestCases()
    {
        return TouchstoneXunit2Cases.From<RestDbTestSuiteProvider>();
    }

    [Theory]
    [MemberData(nameof(TestCases))]
    public Task RunTest(TouchstoneXunit2Case testCase)
    {
        return TouchstoneXunit2.ExecuteAsync(testCase, _Output);
    }
}
