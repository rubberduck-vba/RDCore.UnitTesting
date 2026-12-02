using RDCore.SDK.Platform.Protocol;
using RDCore.UnitTesting.Protocol;
using System.Collections.Immutable;

namespace RDCore.UnitTesting.Running;

// runs test modules, each in a session of its own:
//  - ModuleInitialize once at the start of the module's run, TestInitialize before every test, TestCleanup after every test whatever its outcome, and
//    ModuleCleanup once after the last test;
//  - an error ends only its test: the runner is the test's caller, records the outcome, runs the cleanup and goes on with the module's state as
//    the test left it. A run that reset the session (an End statement) has the module initialized again before the next test;
//  - a test whose module failed to initialize does not run, and fails naming the procedure that failed.
// A cancel ends the whole run. Each result is given to onResult as its run ends, before the next test runs.
internal sealed class TestRunner(ITestRunSessions sessions, Func<TestRunResult, CancellationToken, Task>? onResult = null)
{
    public async Task<ImmutableArray<ModuleResult>> RunAsync(Uri project, IEnumerable<ModulePlan> modules, CancellationToken token)
    {
        var results = ImmutableArray.CreateBuilder<ModuleResult>();
        foreach (var module in modules)
        {
            results.Add(await RunAsync(project, module, token));
        }

        return results.ToImmutable();
    }

    public async Task<ModuleResult> RunAsync(Uri project, ModulePlan module, CancellationToken token)
    {
        var results = ImmutableArray.CreateBuilder<TestRunResult>();
        async Task AddAsync(TestRunResult result)
        {
            results.Add(result);
            if (onResult is not null)
            {
                await onResult(result, token);
            }
        }

        await using var session = await sessions.OpenAsync(project, token);
        var initialized = await InitializeAsync(session, module, token);
        foreach (var test in module.Tests)
        {
            foreach (var run in test.Runs)
            {
                if (test.IsIgnored)
                {
                    await AddAsync(ResultOf(module, test, run, TestOutcome.Ignored));
                    continue;
                }

                if (initialized.Reset)
                {
                    initialized = await InitializeAsync(session, module, token);
                }

                if (initialized.Failure is { } failure)
                {
                    await AddAsync(failure.For(ResultOf(module, test, run, TestOutcome.Failed)));
                    continue;
                }

                var (result, reset) = await RunTestAsync(session, module, test, run, token);
                await AddAsync(result);
                initialized = initialized with { Reset = reset };
            }
        }

        foreach (var cleanup in module.ModuleCleanup)
        {
            await session.ExecuteAsync(module.Name, cleanup, [], token);
        }

        return new ModuleResult(module.Name, module.Uri, results.ToImmutable());
    }

    // the module's ModuleInitialize procedures, in order, up to the first that fails.
    private static async Task<Initialization> InitializeAsync(ITestRunSession session, ModulePlan module, CancellationToken token)
    {
        foreach (var procedure in module.ModuleInitialize)
        {
            var execution = await session.ExecuteAsync(module.Name, procedure, [], token);
            if (execution.Result.Outcome is not ExecutionOutcome.Completed)
            {
                return new Initialization(SetupFailure.Of(procedure, execution.Result), execution.SessionReset);
            }
        }

        return new Initialization(null, false);
    }

    // one run of a test, between its module's TestInitialize and TestCleanup procedures: its result, and whether a procedure of it reset the session.
    private static async Task<(TestRunResult Result, bool Reset)> RunTestAsync(ITestRunSession session, ModulePlan module, TestPlan test, TestRow run,
        CancellationToken token)
    {
        var reset = false;
        TestRunResult? result = null;
        foreach (var procedure in module.TestInitialize)
        {
            var execution = await session.ExecuteAsync(module.Name, procedure, [], token);
            reset |= execution.SessionReset;
            if (execution.Result.Outcome is not ExecutionOutcome.Completed)
            {
                result = SetupFailure.Of(procedure, execution.Result).For(ResultOf(module, test, run, TestOutcome.Failed));
                break;
            }
        }

        if (result is null && run.Problem is { } problem)
        {
            result = ResultOf(module, test, run, TestOutcome.Failed) with { Failure = FailureKind.Error, Message = problem };
        }

        if (result is null)
        {
            var execution = await session.ExecuteAsync(module.Name, test.Name, run.Arguments, token);
            reset |= execution.SessionReset;
            result = OutcomeOf(ResultOf(module, test, run, TestOutcome.Passed), test.Expected, execution);
        }

        // whatever the test's outcome: a cleanup that fails fails a test that had passed.
        foreach (var procedure in module.TestCleanup)
        {
            var execution = await session.ExecuteAsync(module.Name, procedure, [], token);
            reset |= execution.SessionReset;
            if (execution.Result.Outcome is not ExecutionOutcome.Completed && result.Outcome is TestOutcome.Passed or TestOutcome.Inconclusive)
            {
                result = SetupFailure.Of(procedure, execution.Result).For(result with { Outcome = TestOutcome.Failed });
            }
        }

        return (result, reset);
    }

    // the outcome of a test's run, from what it raised and what its Asserts reported: a failed Assert fails it whatever else happened; an unhandled error
    // fails it, unless it is the error '@ExpectedError names; an expected error that was not raised fails it; an Inconclusive Assert, with no failed one,
    // makes it inconclusive.
    private static TestRunResult OutcomeOf(TestRunResult result, ExpectedError? expected, TestExecution execution)
    {
        var run = execution.Result;
        result = result with { DurationMilliseconds = run.DurationMilliseconds, Output = [.. run.Output] };
        if (execution.Reports.FirstOrDefault(report => report.Kind == TestReportKinds.Failed) is { } failed)
        {
            return result with
            {
                Outcome = TestOutcome.Failed, Failure = FailureKind.Assert, Line = failed.Line, LineModule = failed.ModuleName,
                Message = string.IsNullOrEmpty(failed.Message) ? UnitTestingResources.Run_AssertFailed : failed.Message,
            };
        }

        switch (run.Outcome)
        {
            case ExecutionOutcome.RuntimeError when expected is { Number: { } number } && number == run.ErrorNumber:
                break;
            case ExecutionOutcome.RuntimeError when expected is not null:
                return ErrorOf(result, run, expected.Number is null
                    ? string.Format(UnitTestingResources.Culture, UnitTestingResources.Run_ExpectedErrorNotRead, expected.Text)
                    : string.Format(UnitTestingResources.Culture, UnitTestingResources.Run_ExpectedOtherError, expected.Text, run.ErrorNumber,
                        run.ErrorMessage));
            case ExecutionOutcome.RuntimeError:
                return ErrorOf(result, run,
                    string.Format(UnitTestingResources.Culture, UnitTestingResources.Run_Error, run.ErrorNumber, run.ErrorMessage));
            case ExecutionOutcome.Completed when expected is not null:
                return result with
                {
                    Outcome = TestOutcome.Failed, Failure = FailureKind.Error,
                    Message = string.Format(UnitTestingResources.Culture, UnitTestingResources.Run_ExpectedErrorNotRaised, expected.Text),
                };
            case ExecutionOutcome.Completed:
                break;
            case ExecutionOutcome.Halted when execution.SessionReset:
                return ErrorOf(result, run, UnitTestingResources.Run_Ended);
            default:
                return ErrorOf(result, run, string.Format(UnitTestingResources.Culture, UnitTestingResources.Run_DidNotRun, run.Outcome, WhyNot(run)));
        }

        return execution.Reports.FirstOrDefault(report => report.Kind == TestReportKinds.Inconclusive) is { } inconclusive
            ? result with
            {
                Outcome = TestOutcome.Inconclusive, Line = inconclusive.Line, LineModule = inconclusive.ModuleName,
                Message = string.IsNullOrEmpty(inconclusive.Message) ? UnitTestingResources.Run_Inconclusive : inconclusive.Message,
            }
            : result with { Outcome = TestOutcome.Passed };
    }

    private static TestRunResult ErrorOf(TestRunResult result, ExecuteResult run, string message)
        => result with
        {
            Outcome = TestOutcome.Failed, Failure = FailureKind.Error, ErrorNumber = run.ErrorNumber, Line = run.ErrorLine, LineModule = run.ErrorModule,
            Message = message,
        };

    // why a run did not run: what the host said, which is its syntax errors when the project could not be loaded.
    private static string WhyNot(ExecuteResult run)
        => run.ErrorMessage is { Length: > 0 } message ? message : string.Join("; ", run.Diagnostics);

    private static TestRunResult ResultOf(ModulePlan module, TestPlan test, TestRow run, TestOutcome outcome)
        => new(module.Name, test.Name, run.Row, run.DisplayName, test.Category, outcome);

    // whether the module is initialized: the failure of its initialization, if any, and whether the session was reset since.
    private sealed record class Initialization(SetupFailure? Failure, bool Reset);

    // a setup or cleanup procedure that did not complete, which fails the tests it was run for.
    private sealed record class SetupFailure(string Procedure, ExecuteResult Run)
    {
        public static SetupFailure Of(string procedure, ExecuteResult run) => new(procedure, run);

        public TestRunResult For(TestRunResult result)
            => result with
            {
                Outcome = TestOutcome.Failed, Failure = FailureKind.Error, ErrorNumber = Run.ErrorNumber, Line = Run.ErrorLine, LineModule = Run.ErrorModule,
                Message = Run.Outcome is ExecutionOutcome.RuntimeError
                    ? string.Format(UnitTestingResources.Culture, UnitTestingResources.Run_ProcedureFailed, Procedure, Run.ErrorNumber, Run.ErrorMessage)
                    : string.Format(UnitTestingResources.Culture, UnitTestingResources.Run_ProcedureDidNotRun, Procedure, Run.Outcome, WhyNot(Run)),
            };
    }
}
