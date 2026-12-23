# Changelog

All notable changes are documented here using [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [2.1.0] - 2026-12-23

No public API or storage-format changes. Data written by 2.0.x needs no migration.

### Added

- A .NET 11 build of `Boutquin.Storage.Domain` and `Boutquin.Storage.Infrastructure`, alongside .NET 10. Both builds
  run the full test suite.

### Changed

- Pin `Boutquin.Domain` 1.1.0. Packages that require exactly `Boutquin.Domain` 1.0.1 cannot be combined with this
  release; keep Storage 2.0.1 with them.
- Update K4os.Compression.LZ4 to 1.3.10, Google.Protobuf to 3.37.1 and System.IO.Hashing to 11.0.1.
- Use filesystem abstractions 23.1.1 on .NET 11. The .NET 10 build stays on 22.3.0.
- Build with SDK 11.0.101, Polyfill 12.0.0 and SourceLink 11.0.101, and update the test tooling. The source generator
  still loads in Roslyn 5.9 and newer compilers.
- Publish to nuget.org with short-lived credentials (trusted publishing) in place of a stored API key.

### Fixed

- `LsmStorageEngine.FlushAsync` no longer returns early in two cases. When another caller had already sealed the
  pending writes, it could return before they reached an SSTable. When there was nothing new to write, it could return
  while the compaction started by the previous flush was still running.
- Three source generator diagnostics (BSSG013, BSSG017 and the one for combining `[Packed]` with `[Unpacked]`) now name the
  right sections of the wire-format guide. The guides, README examples and architecture overview are corrected against
  the code.

## [2.0.1] - 2026-10-30

### Changed

- Pin Boutquin.Domain 1.0.1 and enforce that exact dependency in package verification.

- Refresh runtime dependencies to System.IO.Hashing 10.0.14 and filesystem
  abstractions 22.3.0, which resolves Testably filesystem interfaces 10.4.0.
- Update build and test tooling and pin .NET SDK 10.0.403 in local and CI builds.

### Added

- Security reporting guidance, default code ownership, and issue and pull request templates.

## [2.0.0] - 2026-10-26

This section describes the prepared 2.0.0 release. Package availability is determined by
publication to NuGet; the release tag is created only after the release checks pass.

### Breaking changes

- **Migrate 1.x data by export and re-ingest.** The new persisted formats have no 1.x readers.
  Export through the old application before upgrading; keep the original data until the
  new store is verified. See [the migration guide](docs/migration-1x-to-2x.md).
- **Open LSM engines asynchronously.** `LsmStorageEngine.OpenAsync` completes recovery before
  returning a writable engine. Default row segments use `.sst`; columnar segments use `.bsct`.
  A manifest records live segments, and WAL recovery restores unflushed writes.
- **WAL paths name directories.** The WAL uses rolling segments and group commit with
  durable flushes, bounded decoding and explicit corruption handling.
- **Serialization contracts are explicit.** Annotated properties require stable nonzero
  tags. `[Key]` uses ordered bytes; `[StorageSerializable]` uses tagged wire encoding.
  Nullable string keys are rejected, and columnar annotations require record types.
- **Distributed reference types are a separate source assembly.** `Boutquin.Storage.Distributed`
  is consumed through project references and is not a NuGet package. `SnapshotIsolationStore`
  implements snapshot isolation, not serializable snapshot isolation. See
  [the assembly boundaries](src/Distributed/README.md).
- **Public API baselines are refreshed for the major release.** Renamed and removed APIs are
  described in [the migration guide](docs/migration-1x-to-2x.md); new changes after this baseline
  are tracked separately for subsequent releases.

### Added

- Physical segment Bloom configuration for row and columnar formats: explicit capacity and
  false-positive targets, disabling new filters, and custom factories with versioned persisted
  state codecs. Reopening restores state without replaying keys; missing codecs fail as
  configuration errors. See [persisted segment Bloom filters](docs/segment-bloom-filters.md).

- **Storage and recovery:** LSM tombstones, sequence numbers, persisted Bloom filters, sparse
  indexes, block checksums, configurable compaction, backpressure, asynchronous recovery,
  range reads, snapshot pinning and optional value-log separation.
- **Time-series and columnar storage:** row and compressed columnar stores, column projection,
  zone-map and bitmap filtering, ascending/descending scans, dictionary, delta/VLQ, scaled
  integer, XOR and run-length encodings, and snapshot isolation across compaction.
- **Source-generator package:** `Boutquin.Storage.SourceGenerator` ships alongside Domain and
  Infrastructure, including the missing-tag code fix. It generates tagged serialization,
  ordered keys and columnar rehydration. Diagnostics BSSG001–BSSG026 cover invalid declarations,
  annotated-type shapes the generated code cannot honour and unbounded decoded-length
  allocation; BSSG009 remains reserved. See
  [supported types and diagnostics](docs/source-generator-type-reference.md) and
  [the wire format](docs/wire-format-2.0.md).
- **Schema evolution:** Avro-style field compatibility, versioned serialization, tagged unknown-field
  skipping and schema-first Protobuf framing with standard Protobuf payloads.
- **Change capture and projections:** ordered capture, snapshot/tail cursors, compacted topics,
  atomic state/offset checkpoints, replay-safe sinks, read models and projection rebuilds.
- **Analytics:** typed column-batch filtering, projection and aggregation, materialized aggregates,
  multidimensional cubes and columnar reads from object stores.
- **Text and vector retrieval:** configurable analysis, inverted and positional indexes, TF-IDF,
  phrase/proximity queries, exact and approximate vector indexes, updates and deletion.
- **Batch and finite-stream processing:** external merge sort, file shuffle, grouping, joins,
  task graphs, tumbling/sliding/session windows, watermarks and late-event revisions.
- **Distributed reference components:** durable Raft logs and snapshots, deterministic fault
  simulation, leader and leaderless replication, causal sessions, sharding/rebalancing,
  hot-key mitigation, coordination, fencing and leases. Their transport, durability and
  availability limits are documented per component.
- **Transaction and synchronization references:** durable two-phase commit, transactional
  outbox/inbox effects, point-key locking, offline journals, peer checkpoints, causal
  counter and observed-remove-set synchronization with cold-reopen tests.

### Changed

- Runtime packages target .NET 10 and depend on the public `Boutquin.Domain` **1.0.0** package.
  Builds and CI restore directly from nuget.org without a private checkout or dependency key.
- Build and generator consumers use .NET SDK **10.0.401** or a compatible newer Roslyn host
  supporting Roslyn **5.9**. Generator and bundled code-fix DLLs share the Storage version.
- Release verification packs and checks all three packages, verifies their identities and
  dependency ranges, and restores a fresh consumer that executes generated code.
- Public exports omit development instructions and internal planning/evidence. Automated
  export checks detect broken internal links and references to unavailable private documents.

### Fixed

- LSM engine disposal and failed recovery release owned segment filter instances without
  deleting live segment files.
- Columnar compaction no longer compares or hashes absent dataset-key bounds. Unknown
  ranges are explicit metadata and leveled compaction handles them conservatively.

- Engine shutdown now releases the flusher commit lock when disposal races with a background
  flush, preventing `Dispose` from hanging after the flush task exits.
- Recovery, compaction and disposal races that could lose tombstones, expose post-snapshot
  writes, reuse sequence numbers or admit operations after a terminal failure.
- Corrupt-file decoding paths now bound allocations against payloads and reject invalid
  lengths, offsets, encodings and checksums before consuming unsafe input.
- Ordered string keys compare consistently with UTF-8 wire bytes; invalid surrogate strings
  and unsupported nullable key declarations fail explicitly.
- Columnar float encoding preserves raw bits, enum values widen consistently, and sort
  directions use ordinal string comparisons across generated and reflection paths.
- Documentation now matches asynchronous startup, current segment extensions, available
  diagnostics and implemented capabilities. Historical benchmark measurements retain their
  measurement date and are distinguished from current behavior.

## [1.1.1] - 2026-04-14

### Added

#### Public API Tracking
- **Microsoft.CodeAnalysis.PublicApiAnalyzers** wired for publishable NuGet projects (`Boutquin.Storage.Domain`, `Boutquin.Storage.Infrastructure`). Each project carries `PublicAPI.Shipped.txt` (baseline locked at release) and `PublicAPI.Unshipped.txt` (additions awaiting next release). With `TreatWarningsAsErrors=true`, adding or removing public API now fails the build unless the change is declared in `PublicAPI.Unshipped.txt` — eliminating accidental breaking changes. SourceGenerator project is excluded (not a shipped library surface; uses `AnalyzerReleases.*.md` for RS2000-family analyzer release tracking). Shipped baseline: 438 Domain symbols + 438 Infrastructure symbols.

#### Phase 1 MarketData Integration — Download/Caching (DDIA 2e Ch. 5)
- **`DownloadResult`** — `sealed record DownloadResult(int Downloaded, int Skipped, IReadOnlyList<string> Errors)` in `Boutquin.Storage.Domain.ValueObjects`. Immutable summary of a batch download (how many succeeded, how many were skipped as already-fresh, and per-item error messages for failures).
- **`FreshnessChecker`** — `static class` in `Boutquin.Storage.Infrastructure.Caching`. `IsFresh(string filePath, TimeSpan maxAge, bool force = false)` compares a cached file's last-write timestamp against a configurable maximum age before re-download; returns `false` on force, non-positive `maxAge`, or missing file. (803 → 811 tests, +8: 5 FreshnessChecker + 3 DownloadResult)

## [1.1.0] - 2026-04-12

### Added

#### Source Generator
- **Roslyn IIncrementalGenerator** — Compile-time code generation for `[Key]` and `[StorageSerializable]` record structs. Emits `ISerializable<T>` (binary serialize/deserialize), `IComparable<T>` (lexicographic chained comparison), `IEquatable<T>` (value equality), and comparison operators (`<`, `>`, `<=`, `>=`). Supports nested annotated types, `IEnumerable<T>` collections (primitive and annotated), all 8 primitive types, nested parent types, and assembly-level defaults via `[assembly: StorageDefaults]`. (660 → 702 tests, +42)
- **Six diagnostic rules** — BSSG001 (unsupported property type), BSSG002 (must be partial), BSSG003 (should be record struct), BSSG004 (duplicate assembly defaults), BSSG005 (mutually exclusive attributes), BSSG006 (interface already implemented). All with actionable messages and correct severity levels.
- **DiagnosticSuppressor** — Suppresses false-positive CA1036 and S1210 on `[Key]` types where the generator produces the required operators.
- **Pipeline caching** — `EquatableArray<T>`, `TypeToGenerate`, `PropertyInfo`, `ParentTypeInfo` are value-equal plain types (no Roslyn types) enabling Roslyn's incremental caching. Verified via caching tests.
- **Snapshot testing** — 10 Verify.SourceGenerators snapshot tests covering all code paths (key, serializable, composite, nested, collections, primitives, global namespace, internal accessibility).
- **Attribute rename** — `SerializableAttribute` → `StorageSerializableAttribute` to avoid collision with `System.SerializableAttribute`. Uses `[Conditional("BOUTQUIN_STORAGE_GENERATOR")]` to vanish from compiled output.

#### Phase 0 — MarketData Integration Primitives (DDIA 2e Ch. 3, 5, 11, 12)
- **Object storage** — `IObjectStore` / `FileSystemObjectStore` (atomic temp+rename, fsync, hierarchical keys), `InMemoryObjectStore` (concurrent-safe, independent read streams). (DDIA 2e Ch. 11)
- **Checkpoint store** — `ICheckpointStore` / `FileCheckpointStore` (8-byte LE offset + state, atomic writes), `InMemoryCheckpointStore`. (DDIA 2e Ch. 12)
- **Schema registry** — `ISchema`, `ISchemaRegistry`, `ISchemaCompatibilityChecker`, `IVersionedSerializer<T>` / `InMemorySchemaRegistry` (transitive compatibility), `FieldLevelCompatibilityChecker` (backward/forward/full/none), `JsonVersionedSerializer<T>` (4-byte LE version header), `SimpleSchema`. (DDIA 2e Ch. 5)
- **Event log** — `IEventLog<TEvent>` / `AppendOnlyEventLog<TEvent>` (length-prefixed + CRC32, fsync, recovery), `InMemoryEventLog<TEvent>`. (DDIA 2e Ch. 3, 12)
- **Change data capture** — `IChangeDataCaptureSource<TKey,TValue>` / `EventLogCdcSource<TKey,TValue>`, `ObjectStoreCdcSource<TKey>`. (DDIA 2e Ch. 12)
- **Value objects** — `SchemaVersion`, `SchemaField`, `SchemaEnvelope<T>`, `EventEnvelope<TKey,TValue>`, `ChangeRecord<TKey,TValue>`.
- **Enums** — `CompatibilityMode`, `SchemaFieldType`, `ChangeOperation`.
- **ConcurrentKeyValueStore** — Thread-safe `IKeyValueStore` backed by `ConcurrentDictionary` for caching (no `ISerializable` constraint). (DDIA 2e Ch. 4)

#### Architecture Tests
- **18 architecture tests** using NetArchTest.eNhancedEdition: naming conventions (8), design rules (6), dependency enforcement (4).

#### Build Infrastructure
- **Central package management** — `Directory.Packages.props` centralizes all NuGet versions across 9 projects.

#### Partitioning (DDIA Ch. 6)
- **Consistent hash ring** — Virtual-node-based ring (default 150 per physical node) with `SortedDictionary` for O(log n) key lookup and wrap-around. Minimal key redistribution on node addition/removal. (474 → 496 tests, +22)
- **Range partitioner** — Binary search on sorted immutable boundaries; N boundaries = N+1 partitions. Thread-safe after construction. (DDIA Ch. 6)
- **Hash partitioner** — Modular hash-based partitioning with pluggable `IHashAlgorithm` (default Murmur3). (DDIA Ch. 6)
- **Rendezvous hash** — Highest-random-weight hashing; deterministic key-to-node mapping without virtual nodes. (DDIA Ch. 6)

#### Transactions (DDIA Ch. 7)
- **MVCC store** — Multi-version concurrency control with per-key version chains, snapshot isolation, and visibility rules. `SemaphoreSlim` synchronization. (496 → 514 tests, +18)
- **SSI store** — Serializable Snapshot Isolation wrapping MVCC; detects read-write and write-read dependencies at commit time (Cahill et al., 2008). (DDIA Ch. 7)

#### Replication (DDIA Ch. 5)
- **Single-leader replication** — Leader writes to store + replication log with monotonic sequence numbers. Followers maintain high-water marks for catch-up sync. `SemaphoreSlim` serialization. (514 → 535 tests, +21)
- **Quorum replication** — Dynamo-style W + R > N quorum. Writes go to exactly W replicas (not all). Read repair updates stale replicas with latest version. (DDIA Ch. 5)
- **Replication log** — In-memory ordered log for follower catch-up via sequence numbers. (DDIA Ch. 5)

#### CRDTs (DDIA Ch. 5)
- **GCounter** — Grow-only counter with per-node state; merge via element-wise max. (DDIA Ch. 5)
- **PNCounter** — Positive-negative counter composed of two GCounters; safe pattern-matching merge. (DDIA Ch. 5)
- **GSet** — Grow-only set; merge is set union (commutative, associative, idempotent). (DDIA Ch. 5)
- **ORSet** — Observed-remove set with unique tags per add; add-wins on concurrent add/remove; atomic tag counter. (DDIA Ch. 5)

#### Ordering & Consensus (DDIA Ch. 8–9)
- **Vector clock** — Detect concurrent events; merge via element-wise max. Before/After/Concurrent/Equal comparison. (535 → 556 tests, +21)
- **Lamport timestamp** — Lock-free total ordering via `Interlocked.CompareExchange`. Tie-break by node ID. (DDIA Ch. 8)
- **Gossip protocol** — Eventually consistent state dissemination with version-based ConcurrentDictionary merge. (DDIA Ch. 8)
- **Raft consensus** — Leader election and log replication with `RaftNode` and `RaftCluster`. Election safety, log matching, and leader completeness invariants. (DDIA Ch. 9)

#### Additional Data Structures
- **B+ tree** — Leaf-linked B-tree variant for efficient range queries via leaf chain traversal. (DDIA Ch. 3)
- **Skip list MemTable** — Probabilistic balanced structure with configurable max level; alternative to Red-Black tree. (DDIA Ch. 3)
- **Counting Bloom filter** — Bloom filter variant supporting element removal via integer counters. (DDIA Ch. 3)
- **Secondary index** — Document-partitioned local index; `SemaphoreSlim`-guarded, O(1) lookups via `Dictionary` + `HashSet`. (DDIA Ch. 6)
- **Leveled compaction strategy** — Simplified leveled compaction with configurable level-0 threshold and size multiplier. (DDIA Ch. 3)

### Changed

#### Polish & Hardening (Tier 3)
- **ReplicationLog** — Added monotonicity validation (rejects out-of-order sequence numbers) and binary search for O(log n) follower catch-up. (565 → 575 tests, +10)
- **StorageFile** — Added 30-second timeout to all semaphore waits (prevents silent deadlocks) and static semaphore cleanup in Dispose (prevents unbounded dictionary growth).
- **RendezvousHash** — Replaced `List.Contains` with `HashSet` for O(1) duplicate node detection.
- **Configuration guidance** — Added recommended values for `memTableCapacity`, `sparseIndexInterval`, `virtualNodeCount`, `level0Threshold`, `levelSizeMultiplier`, `baseLevelSizeMB` in XML docs.
- **LeveledCompactionStrategy** — Enhanced parameter documentation with RocksDB-calibrated recommendations.

#### Tests (386 → 575, +189 new tests across Phases 1–4, correctness audit, and polish)

#### LSM Engine Features (Items 1–6, 11)
- **WriteAheadLog integration** — Every write is persisted to an optional `IWriteAheadLog` before MemTable mutation (write-ahead guarantee). WriteAheadLog is truncated after successful flush. (DDIA Ch. 3)
- **Startup recovery** — On construction, engine scans for existing `{prefix}_*.dat` segment files and loads them in sorted order. If a WriteAheadLog is provided, its entries are replayed into the MemTable. Handles both segments + WriteAheadLog replay together. (DDIA Ch. 3)
- **Tombstone/delete support** — Optional `enableTombstones` flag enables `RemoveAsync` via in-memory tombstone sets. Tombstones survive flushes and are stripped during compaction to reclaim space. (DDIA Ch. 3)
- **Range queries** — `GetRangeAsync(startKey, endKey)` returns all key-value pairs within an inclusive range, merging MemTable and all segments with last-writer-wins deduplication. Added to `ILsmStorageEngine` interface. (DDIA Ch. 3)
- **Bloom filter integration** — Optional `bloomFilterFactory` creates per-segment bloom filters during flush. Reads skip segments where the bloom filter reports a definite miss, reducing read amplification. (DDIA Ch. 3)
- **Compaction strategy pattern** — `ICompactionStrategy` interface with `ShouldCompact` and `SelectSegments` methods. Two implementations: `FullCompactionStrategy` (threshold-based, merges all segments) and `SizeTieredCompactionStrategy` (min-segments-based). Strategy takes precedence over legacy `compactionThreshold` integer when provided. (DDIA Ch. 3)

#### SSTable Features (Items 3, 8, 9)
- **Atomic write** — `SortedStringTable.Write()` now serializes to a temporary file then uses `File.Move` with overwrite for crash-safe atomic writes. (DDIA Ch. 3)
- **Sparse index persistence** — `.idx` companion file stores sparse index entries via `BinaryPrimitives` serialization. Loaded automatically on construction. (DDIA Ch. 3)
- **GZip compression** — Optional `enableCompression` parameter wraps output in `GZipStream`. Compressed files are fully decompressed to `MemoryStream` for seekable reads. (DDIA Ch. 3)

#### Thread Safety & Dispose (Item 10)
- **`BulkKeyValueStoreWithBloomFilter` sealed + thread-safe** — Changed to `sealed class` implementing `IDisposable`. All 8 public methods wrapped with `SemaphoreSlim` + `ObjectDisposedException.ThrowIf`. Multiple dispose calls are safe.

#### LSM Compaction (original)
- **LSM Storage Engine compaction** — Size-tiered compaction that merges all on-disk segments into a single segment using sorted merge with last-writer-wins deduplication. Reduces read amplification from O(k) to O(1). Configurable auto-compaction threshold triggers compaction after flush when segment count reaches the threshold. Old segment files are deleted only after the compacted segment is fully written (crash-safe). Explicit `CompactAsync` also available for manual control. (DDIA Ch. 3)

#### New Data Structures & Storage Components
- **Sorted String Table (SSTable)** — Immutable, sorted on-disk key-value segments with sparse index, strict sorted-input validation, and merge with last-writer-wins semantics (DDIA Ch. 3).
- **WriteAheadLog** — Crash-recovery log with length-prefixed entries, CRC32 checksums via `System.IO.Hashing.Crc32`, `fsync` durability, persistent `FileStream`, corruption-tolerant recovery that skips corrupt entries and recovers subsequent valid ones, and thread-safe dispose via `Interlocked.Exchange` (DDIA Ch. 3).
- **B-tree** — Balanced search tree with configurable minimum degree, proactive node splitting, cancellation token support on all async methods, and null key validation via `Guard.AgainstNullOrDefault` (DDIA Ch. 3).
- **Merkle tree** — SHA-256 hash tree with `Build`, `Verify`, `GetProof`, and `VerifyProof` operations. Uses `BitOperations.RoundUpToPowerOf2`, `stackalloc` for hash concatenation, defensive copy on `RootHash`, and negative index validation (DDIA Ch. 5).
- **LSM Storage Engine** — Full Log-Structured Merge-tree orchestrator with RedBlackTree MemTable, WriteAheadLog, and on-disk segments. Features `ObjectDisposedException.ThrowIf` on all public methods, extracted `TryGetValueInternalAsync` to prevent lock re-entrance, atomic `SetBulkAsync` with single lock acquisition, and compaction documented as future work (DDIA Ch. 3).
- **Synchronous `WriteEntry` method** on `IEntrySerializer` — eliminates sync-over-async in `SortedStringTable.Write()`. Implemented in both `BinaryEntrySerializer` and `CsvEntrySerializer`.

#### Documentation
- O(n) complexity annotations on all 8 domain interfaces (`IBTree`, `IMerkleTree`, `IWriteAheadLog`, `ILsmStorageEngine`, `ISortedStringTable`, `IRedBlackTree`, `IBloomFilter`, `IHashAlgorithm`).
- Thread-safety remarks on all 8 implementation classes (`BTree`, `MerkleTree`, `WriteAheadLog`, `LsmStorageEngine`, `SortedStringTable`, `RedBlackTree`, `BloomFilter`, `XxHash32`).
- DDIA (Kleppmann) chapter citations on all interfaces.
- WriteAheadLog on-disk record format documentation (length-prefix + payload + CRC32).
- SSTable on-disk format documentation (sequential entries, sparse in-memory index, non-atomic write caveat).
- LSM compaction documented as future work with rationale.
- `docs/PITFALLS.md` — Catalog of 15 bug categories with traps, fixes, and prevention checklist.

#### Tests (232 → 386, +154 new tests)
- xxHash32 reference validation against `System.IO.Hashing.XxHash32` (8 tests covering empty, 1-byte, 5-byte, 17-byte, and string inputs).
- WriteAheadLog: append, recover, truncate, round-trip, corrupt entry skip, checksum corruption detection, file-not-exist recovery, null path rejection, dispose-then-use (3 `ObjectDisposedException` tests), skip-corrupt-recover-subsequent.
- SSTable: write + entry count, TryGetValue found/not-found/empty/first/last, merge sorted + dedup, creation/modification time, many entries with sparse index, unsorted input rejection, duplicate key rejection.
- B-tree: null key validation (4 tests), cancellation token (7 tests).
- LSM engine: `ObjectDisposedException` after dispose (8 tests covering all public methods).
- Merkle tree: negative leaf index rejection, defensive copy on `RootHash`, null block rejection.
- Red-Black tree: null key validation.

#### CI/CD & Tooling
- GitHub Actions CI workflows (`pr-verify.yml`, `publish.yml`) for PR verification and NuGet publishing.
- SourceLink and deterministic build support via `Directory.Build.props`.
- NuGet package metadata (description, tags, readme, icon).
- `global.json` pins the SDK used by contributors and CI.

### Changed
- **Sealed 5 pre-existing classes** — `BloomFilter<T>`, `Fnv1aHash`, `Murmur3`, `XxHash32`, `InMemoryStorageIndex<,>` (found by architecture tests).
- **CRC32 integrity** added to `AppendOnlyEventLog` entry format (per PITFALLS.md #4: skip corrupt entries, don't stop).
- **CancellationToken** checks added to all Phase 0 implementations (per PITFALLS.md #10).
- Test count: 702 → 803 (+101: 72 Phase 0 + 11 ConcurrentKeyValueStore + 18 architecture).
- `docs/PITFALLS.md` count: 14 → 15 bug categories.
- **xxHash32 correctness fix** — Single-byte remainder changed from XOR (`^=`) to ADD (`+=`) per the xxHash specification. Validated against `System.IO.Hashing.XxHash32`.
- Fixed 14 HIGH + 26 MEDIUM code review findings across all components (TDD methodology).
- Upgraded to .NET 10 / C# 14 with `TreatWarningsAsErrors` enabled.
- Modernized `README.md` with badges, solution structure table, architecture diagram, usage examples for all components, complexity reference table, and pitfalls link.
- Fixed 31 earlier code review findings: nullable reference types, `ConfigureAwait(false)` on all library awaits, static method promotions, char overloads, locale-safe formatting.

### Removed
- Deprecated patterns: non-static methods that don't use instance state, string overloads where char suffices.
- Hand-rolled CRC32 implementation — replaced with `System.IO.Hashing.Crc32`.
- Redundant `FindSegmentStart` binary search in SSTable (replaced with single `FindSegmentIndex` call).
- Sync-over-async `.GetAwaiter().GetResult()` calls in SSTable (replaced with synchronous `WriteEntry`).
