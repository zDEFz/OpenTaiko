using System.Diagnostics;
using OpenTaiko;
using Xunit;

namespace OpenTaikoTests;

public class LoadSessionBudgetTests {
	[Fact]
	public void LuaLoadingSliceFitsTheSharedFinalizeBudget() {
		Assert.Equal(CLoadSession.FrameSliceBudgetMs, CLuaScript.YieldBudgetMs);
		Assert.Equal(CLoadSession.FrameSliceBudgetMs, CLoadSession.FinalizeBudgetMs);
	}

	private sealed class SlowSource : IStepLoad {
		public int Calls;
		public LoadStatus Step(out float progress) {
			long start = Stopwatch.GetTimestamp();
			while (Stopwatch.GetElapsedTime(start).TotalMilliseconds < 3) { }
			Calls++;
			progress = Calls / 3f;
			return Calls == 3 ? LoadStatus.Done : LoadStatus.More;
		}
	}

	[Fact]
	public void ExpensiveStepsYieldBeforeStartingAnotherAndStillComplete() {
		var source = new SlowSource();
		var session = new CLoadSession(source, manageAssetPhase: false);
		Assert.True(session.Step());
		Assert.Equal(1, source.Calls);
		Assert.True(session.Step());
		Assert.Equal(2, source.Calls);
		Assert.False(session.Step());
		Assert.Equal(3, source.Calls);
		Assert.True(session.SourceDone);
		Assert.Equal(1f, session.SourceProgress);
	}

	private sealed class CanceledSource : IStepLoad {
		public LoadStatus Step(out float progress) {
			progress = 0.5f;
			return LoadStatus.Canceled;
		}
	}

	[Fact]
	public void CancellationStopsSourceWithoutClaimingCompletion() {
		var session = new CLoadSession(new CanceledSource(), manageAssetPhase: false);
		Assert.False(session.Step());
		Assert.True(session.Canceled);
		Assert.False(session.SourceDone);
	}
}