namespace RestDb.Test.Shared;

using System.Collections.Generic;
using Touchstone.Core;

/// <summary>
/// Suite provider used by framework adapters that rebuild cases in the process that runs them.
/// </summary>
public sealed class RestDbTestSuiteProvider : ITestSuiteProvider
{
    /// <inheritdoc />
    public IReadOnlyList<TestSuiteDescriptor> Suites
    {
        get { return RestDbTestSuites.All; }
    }
}
