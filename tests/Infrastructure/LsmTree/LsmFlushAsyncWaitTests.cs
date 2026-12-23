// Copyright (c) 2024-2026 Pierre G. Boutquin. All rights reserved.
//
//  Licensed under the Apache License, Version 2.0 (the "License").
//  You may not use this file except in compliance with the License.
//  You may obtain a copy of the License at
//
//      http://www.apache.org/licenses/LICENSE-2.0
//
//  Unless required by applicable law or agreed to in writing, software
//  distributed under the License is distributed on an "AS IS" BASIS,
//  WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
//
//  See the License for the specific language governing permissions and
//  limitations under the License.
//
namespace Boutquin.Storage.Infrastructure.Tests.LsmTree;

/// <summary>
/// <c>FlushAsync</c> must not return early. A slot leaves the immutable queue when its segment
/// commits, before its post-flush compaction settles, and another caller can seal the active
/// memtable while this call waits for the engine lock. A caller that arrives in either window
/// finds nothing left to seal, yet still has work to wait for.
/// </summary>
public sealed class LsmFlushAsyncWaitTests : IDisposable
{
    private static readonly TimeSpan s_timeout = TimeSpan.FromSeconds(10);

    // How long a call that must stay pending is watched. Too short can only hide a defect,
    // never fail a correct engine.
    private static readonly TimeSpan s_pendingWindow = TimeSpan.FromMilliseconds(300);

    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"LsmFlushWait_{Guid.NewGuid():N}");

    public LsmFlushAsyncWaitTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { /* best effort */ }
    }

    private static SerializableWrapper<int> K(int i) => new(i);
    private static SerializableWrapper<string> V(string s) => new(s);

    [Fact]
    public async Task FlushAsync_WithNothingNewToWrite_WaitsForThePostFlushCompaction()
    {
        using var engine = LsmEngineFactory.Build<SerializableWrapper<int>, SerializableWrapper<string>>(
            memTableCapacity: 100, segmentFolder: _dir, segmentPrefix: "seg",
            compactionStrategy: new FullCompactionStrategy<SerializableWrapper<int>>(threshold: 2));
        var (parked, release) = ParkMerge(engine);

        await engine.SetAsync(K(1), V("a"));
        await engine.FlushAsync();
        await engine.SetAsync(K(2), V("b"));
        var first = engine.FlushAsync();

        try
        {
            // The second segment is committed and its slot has left the queue; the merge is parked.
            await parked.Task.WaitAsync(s_timeout);

            var idle = engine.FlushAsync();
            (await StaysPendingAsync(idle)).Should().BeTrue(
                "the compaction started by the last flush has not settled");

            release.TrySetResult();
            await idle.WaitAsync(s_timeout);
            engine.SegmentCount.Should().Be(1, "the merge had committed when FlushAsync returned");
        }
        finally
        {
            release.TrySetResult();
        }

        await first.WaitAsync(s_timeout);
    }

    [Fact]
    public async Task FlushAsync_WaitingOnACompaction_ObservesCancellation()
    {
        using var engine = LsmEngineFactory.Build<SerializableWrapper<int>, SerializableWrapper<string>>(
            memTableCapacity: 100, segmentFolder: _dir, segmentPrefix: "seg",
            compactionStrategy: new FullCompactionStrategy<SerializableWrapper<int>>(threshold: 2));
        var (parked, release) = ParkMerge(engine);

        await engine.SetAsync(K(1), V("a"));
        await engine.FlushAsync();
        await engine.SetAsync(K(2), V("b"));
        var first = engine.FlushAsync();

        try
        {
            await parked.Task.WaitAsync(s_timeout);

            using var cts = new CancellationTokenSource();
            var idle = engine.FlushAsync(cts.Token);
            await cts.CancelAsync();
            var act = () => idle.WaitAsync(s_timeout);
            await act.Should().ThrowAsync<OperationCanceledException>();
        }
        finally
        {
            release.TrySetResult();
        }

        await first.WaitAsync(s_timeout);
        engine.SegmentCount.Should().Be(1, "cancelling one caller does not cancel the merge");
    }

    [Fact]
    public async Task FlushAsync_WhenAnotherCallerSealsItsWrites_WaitsUntilTheyAreDurable()
    {
        var format = new BlockingSegmentFormat();
        using var engine = LsmEngineFactory.Build<SerializableWrapper<int>, SerializableWrapper<string>>(
            memTableCapacity: 100, segmentFolder: _dir, segmentPrefix: "seg",
            segmentFormat: format, maxImmutableMemtables: 3);

        await engine.SetAsync(K(1), V("a"));

        // Queue both calls on the engine lock, so that each sees the unsealed write and only one
        // of them can seal it. Which one wins does not matter: neither may return first.
        await engine.EngineLock.WaitAsync();
        var one = engine.FlushAsync();
        var two = engine.FlushAsync();
        engine.EngineLock.Release();

        try
        {
            await format.WriterEntered.Task.WaitAsync(s_timeout);
            (await StaysPendingAsync(Task.WhenAny(one, two))).Should().BeTrue(
                "the write is not in an SSTable yet, so neither call may return");
        }
        finally
        {
            format.Release.TrySetResult();
        }

        await Task.WhenAll(one, two).WaitAsync(s_timeout);
        engine.SegmentCount.Should().Be(1);
    }

    private static async Task<bool> StaysPendingAsync(Task task)
        => await Task.WhenAny(task, Task.Delay(s_pendingWindow)) != task;

    private static (TaskCompletionSource Parked, TaskCompletionSource Release) ParkMerge(
        LsmStorageEngine<SerializableWrapper<int>, SerializableWrapper<string>> engine)
    {
        var parked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        engine.CompactionMergeHook = async () =>
        {
            parked.TrySetResult();
            await release.Task.ConfigureAwait(false);
        };
        return (parked, release);
    }

    /// <summary>Delegates to the real SST format, but parks every write until released.</summary>
    private sealed class BlockingSegmentFormat : ISegmentFormat<SerializableWrapper<int>, SerializableWrapper<string>>
    {
        private readonly SstSegmentFormat<SerializableWrapper<int>, SerializableWrapper<string>> _inner = new();

        public TaskCompletionSource WriterEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public string FileExtension => _inner.FileExtension;
        public bool SupportsSnapshots => _inner.SupportsSnapshots;

        public async Task<ISegmentReader<SerializableWrapper<int>, SerializableWrapper<string>>> WriteAsync(
            string segmentFolder,
            string segmentFileName,
            IReadOnlyList<SegmentWriteEntry<SerializableWrapper<int>, SerializableWrapper<string>>> sortedEntries,
            IReadOnlyDictionary<SerializableWrapper<int>, ulong>? tombstones = null,
            CancellationToken cancellationToken = default)
        {
            WriterEntered.TrySetResult();
            await Release.Task.ConfigureAwait(false);
            return await _inner.WriteAsync(segmentFolder, segmentFileName, sortedEntries, tombstones, cancellationToken)
                .ConfigureAwait(false);
        }

        public ISegmentReader<SerializableWrapper<int>, SerializableWrapper<string>> Open(
            string segmentFolder, string segmentFileName)
            => _inner.Open(segmentFolder, segmentFileName);
    }
}
