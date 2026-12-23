# Contributing to Boutquin.Storage

Thank you for considering contributing to Boutquin.Storage! We appreciate your interest and welcome your contributions. Whether it's reporting a bug, proposing a feature, or submitting a pull request, we value your input and strive to make contributing as easy and transparent as possible.

## Table of Contents

- [Code of Conduct](#code-of-conduct)
- [How to Contribute](#how-to-contribute)
  - [Reporting Bugs](#reporting-bugs)
  - [Suggesting Enhancements](#suggesting-enhancements)
  - [Contributing Code](#contributing-code)
- [Style Guides](#style-guides)
  - [Git Commit Messages](#git-commit-messages)
  - [C# Style Guide](#c-style-guide)
  - [Documentation Style Guide](#documentation-style-guide)
- [Pull Request Process](#pull-request-process)
- [License](#license)
- [Community](#community)
- [Acknowledgments](#acknowledgments)

## Code of Conduct

This project adheres to the Contributor Covenant [Code of Conduct](CODE_OF_CONDUCT.md). By participating, you are expected to uphold this code. Please report unacceptable behavior through [GitHub Issues](https://github.com/Boutquin/Boutquin.Storage/issues).

## How to Contribute

### Reporting Bugs

For suspected vulnerabilities, follow the private reporting process in the
[security policy](SECURITY.md). Do not include sensitive details in public issues.

If you find a bug in the project, please report it by opening an issue on the [Issues](https://github.com/Boutquin/Boutquin.Storage/issues) page. Make sure to include the following information:

- A clear and descriptive title.
- Steps to reproduce the issue.
- Expected and actual behavior.
- Screenshots or code snippets, if applicable.
- Any other relevant information, such as the operating system and version.

### Suggesting Enhancements

If you have an idea for an enhancement or new feature, we would love to hear about it! Please submit a suggestion by opening an issue on the [Issues](https://github.com/Boutquin/Boutquin.Storage/issues) page. Provide the following details:

- A clear and descriptive title.
- A detailed description of the proposed enhancement.
- Any relevant use cases or benefits.
- Any potential downsides or trade-offs.

### Contributing Code

To contribute code to this project, follow these steps:

1. **Fork the repository**: Click the "Fork" button on the top right of the repository page and clone your fork locally.
    ```bash
    git clone https://github.com/your-username/Boutquin.Storage.git
    cd Boutquin.Storage
    ```

2. **Create a branch**: Create a new branch for your feature or bugfix.
    ```bash
    git checkout -b feature-or-bugfix-name
    ```

3. **Make your changes**: Implement your feature or bugfix, following the style guides outlined below.

4. **Commit your changes**: Write clear and concise commit messages.
    ```bash
    git commit -m "Description of the changes made"
    ```

5. **Push to your fork**: Push your changes to your forked repository.
    ```bash
    git push origin feature-or-bugfix-name
    ```

6. **Open a pull request**: Navigate to the original repository and open a pull request. Provide a clear and descriptive title and description of your changes.

## Build prerequisites

Use the .NET SDK in `global.json`, and install the .NET 10 runtime as well: the tests run on
.NET 10 and .NET 11, and the samples and benchmarks target .NET 10. Central package versions are
in `Directory.Packages.props`. `Boutquin.Domain` 1.1.0 is published on NuGet, so a normal restore is sufficient for a clean
checkout:

```sh
dotnet restore
dotnet test
dotnet format --verify-no-changes
```

Package validation requires a fresh build: pass the same `MinVerVersionOverride` to build and
pack, use `--no-incremental` for the build, then verify packaged DLL identities. Repacking stale
build outputs can silently combine a new package version with an old assembly. The generator
requires a Roslyn 5.9 or newer compiler host; the SDK pinned in `global.json` satisfies that
requirement. Maintainers preparing a release should follow the complete
[release validation checklist](docs/releasing.md).

## Style Guides

### Git Commit Messages

- Use the present tense ("Add feature" not "Added feature").
- Use the imperative mood ("Move cursor to..." not "Moves cursor to...").
- Limit the first line to 72 characters or less.
- Reference issues and pull requests liberally.

### C# Style Guide

- Follow the [Microsoft C# Coding Conventions](https://docs.microsoft.com/en-us/dotnet/csharp/programming-guide/inside-a-program/coding-conventions).
- Use meaningful names for variables, methods, and classes.
- Keep methods small and focused.
- Write comments to explain why code exists, not what it does.
- Prefer `var` for local declarations, as enforced by `.editorconfig`.

### Documentation Style Guide

- Use clear and concise language.
- Follow the [Markdown Guide](https://www.markdownguide.org/basic-syntax/).
- Use code blocks for code examples.
- Ensure that documentation is up-to-date with the codebase.

## Pull Request Process

1. **Ensure your code follows the style guides**: Review the style guides above and ensure your code adheres to them.

2. **Run tests**: Ensure that all existing and new tests pass.

3. **Describe your changes**: In your pull request, include a detailed description of your changes, referencing any related issues or pull requests.

4. **Review process**: Your pull request will be reviewed by the maintainers. You may be asked to make changes or provide additional information. Please be responsive to feedback.

5. **Merge process**: Once your pull request is approved, it will be merged by a maintainer. You may delete your branch after the merge.

## License

By contributing to Boutquin.Storage, you agree that your contributions will be licensed under the Apache 2.0 license.

## Community

Join our [GitHub Discussions](https://github.com/Boutquin/Boutquin.Storage/discussions) to engage with the community, ask questions, and share ideas.

## Acknowledgments

Thank you to all our contributors! Special thanks to the following resources that helped in crafting this project:

- [Martin Kleppmann](https://martin.kleppmann.com/) for writing *Designing Data-Intensive Applications*.
- ChatGPT for aiding in writing and documenting the code.

---

We appreciate your contributions and efforts to improve this project. Happy coding!
