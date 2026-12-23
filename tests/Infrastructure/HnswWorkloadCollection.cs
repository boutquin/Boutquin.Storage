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

namespace Boutquin.Storage.Infrastructure.Tests;

/// <summary>
/// Runs the CPU-heavy HNSW test classes one after the other. Both spend minutes in the same index
/// code when coverage is collected; run together they slow each other several times over and can
/// leave a two-core CI runner with no finished test for longer than its hang timeout.
/// </summary>
[CollectionDefinition(Name)]
public sealed class HnswWorkloadCollection
{
    /// <summary>The collection name shared by the serialized classes.</summary>
    public const string Name = "HNSW workloads";
}
