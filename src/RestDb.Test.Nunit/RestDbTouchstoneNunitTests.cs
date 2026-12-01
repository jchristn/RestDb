namespace RestDb.Test.Nunit;

using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using RestDb.Test.Shared;
using Touchstone.Core;
using Touchstone.NunitAdapter;

[TestFixture]
public sealed class RestDbTouchstoneNunitTests
{
    private static IEnumerable<TestCaseData> TestCases()
    {
        return TouchstoneNunitCases.From(RestDbTestSuites.All);
    }

    [Test]
    [TestCaseSource(nameof(TestCases))]
    public Task RunTest(TestCaseDescriptor testCase)
    {
        return TouchstoneNunit.ExecuteAsync(testCase, null, null, TestContext.CurrentContext.CancellationToken);
    }
}
