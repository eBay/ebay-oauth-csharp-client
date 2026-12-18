# Releasing

Every push to `master` runs `.github/workflows/publish.yml`:

1. Runs `validate.yml` on the pushed commit.
2. Packs `eBay.OAuth.Client` from `ebay-oauth-csharp-client.nuspec`, stamping the pushed commit into its `<repository>` element.
3. Checks that the package ships `net6.0` and `netstandard2.0` assemblies and that `<releaseNotes>` starts with `<version>:`.
4. Asks nuget.org whether that version exists. Only a missing version is pushed, using NuGet Trusted Publishing.
5. Once nuget.org serves the version, creates tag `v<version>` at the packaged commit and a GitHub Release whose body is the `<releaseNotes>` text.

## Cutting a release

In one PR, bump `<Version>` in the csproj and `<version>` in the nuspec, and rewrite `<releaseNotes>` as `<version>: <notes>`. Merging it to `master` publishes. Pushes that keep a published version skip NuGet and only confirm the GitHub Release.

## Recovery

Use **Re-run all jobs** on the original push. It rechecks nuget.org, so a lost upload publishes and a landed one skips straight to the GitHub Release. Wrong contents already on nuget.org need a fix and a new version.

## One-time setup

- nuget.org: a Trusted Publishing policy for `eBay.OAuth.Client` on repository `eBay/ebay-oauth-csharp-client`, workflow `publish.yml`, environment `nuget`.
- GitHub environment `nuget`, restricted to `master`, with variable `NUGET_USER` set to the NuGet profile username.
- Tag rules and Actions settings that let the workflow token create `v*` tags and releases.
