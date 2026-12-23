# Release validation

Use the build steps below to prepare a new, unpublished candidate from a clean checkout of the public
[`boutquin/Boutquin.Storage`](https://github.com/boutquin/Boutquin.Storage) repository after the
release candidate has been exported there. They prepare the three public packages from one commit:

- `Boutquin.Storage.Domain`
- `Boutquin.Storage.Infrastructure`
- `Boutquin.Storage.SourceGenerator`

The external `Boutquin.Domain` dependency is pinned to 1.1.0. Public release validation
requires that exact version to be available from the public feeds configured in `nuget.config`;
a private preparation feed does not qualify public package delivery. No sibling checkout is required.

## Prepare a clean release build

Use the repository SDK (11.0.101, selected by `global.json`), install the .NET 10 and .NET 11 runtimes,
and use one version override for every build and pack operation.
Build without incremental outputs before packing so package metadata and assembly identities cannot
come from different builds.

```sh
dotnet --version  # 11.0.1xx
: "${PACKAGE_VERSION:?Set a new unpublished candidate version}"
RELEASE_COMMIT="$(git rev-parse HEAD)"

dotnet restore Boutquin.Storage.slnx --configfile nuget.config
dotnet build Boutquin.Storage.slnx -c Release --no-restore --no-incremental \
  -p:MinVerVersionOverride="$PACKAGE_VERSION"
dotnet test Boutquin.Storage.slnx -c Release --no-build
dotnet format Boutquin.Storage.slnx --verify-no-changes --no-restore
```

Pack all three deliverables from that build with the same override into an empty
`artifacts/packages` directory:

```sh
dotnet pack src/Domain/Boutquin.Storage.Domain.csproj -c Release --no-build --no-restore \
  -p:MinVerVersionOverride="$PACKAGE_VERSION" -o artifacts/packages
dotnet pack src/Infrastructure/Boutquin.Storage.Infrastructure.csproj -c Release --no-build --no-restore \
  -p:MinVerVersionOverride="$PACKAGE_VERSION" -o artifacts/packages
dotnet pack src/SourceGenerator/Boutquin.Storage.SourceGenerator.csproj -c Release --no-build --no-restore \
  -p:MinVerVersionOverride="$PACKAGE_VERSION" -o artifacts/packages
```

## Validate the public artifact

Run the export audit, its regression tests, and package inspection from the same commit:

```sh
python3 scripts/check-public-export.py --revision HEAD
python3 -m unittest discover -s scripts/tests -v
python3 scripts/verify-packages.py \
  --packages artifacts/packages \
  --version "$PACKAGE_VERSION" \
  --commit "$RELEASE_COMMIT"
```

The export audit scans the exported text files, except Python scripts, for private references (Markdown, workflows, project and
build files, JSON, shell scripts, and all C# comments including trailing ones) and for citations of internal
spec section numbers; citations into public literature and the shipped wire-format document are allowed.
It exits non-zero on any finding, so resolve findings before tagging.

The package verifier checks the package set, versions, repository commit metadata, dependency
ranges, assembly identities, analyzer layout, and public package contents. Treat a skipped or
missing check as a failed release gate.

## Publish

Pushing a `v*` tag starts `publish.yml`. It waits for approval, tests and packs the tagged commit, verifies the
packages and a fresh consumer, uploads them to nuget.org, and creates the GitHub release from the matching
`CHANGELOG.md` section. It stores no API key: nuget.org issues one that lasts an hour (trusted publishing).

1. Publish the pinned `Boutquin.Domain` version first, and wait until nuget.org lists it.
2. Merge the release change to `main` and confirm that PR Verify passes on all three operating systems.
3. Enable `publish.yml`, then tag that commit and push the tag.
4. Approve the run, and check that nuget.org lists all three packages.
5. Disable `publish.yml` again.

NuGet versions cannot be replaced. If an upload stops part-way, rerun the job: packages that are already
published are skipped. If a published package is wrong, unlist it and release a new version.
