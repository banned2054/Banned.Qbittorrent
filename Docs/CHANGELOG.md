# Changelog

All notable changes to this project will be documented in this file.

This format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to [Semantic Versioning](https://semver.org/).

## 📘 Versions

- [v2.1.0](#-release-v210--web-api-2170-follow-up-fields-and-write-only-passwords)
- [v2.0.0](#-release-v200--application-version-type--file-priority-fixes)
- [v1.8.0](#-release-v180--web-api-updates-and-backward-compatibility)
- [v1.7.0](#-release-v170--upstream-api-parity-and-qbittorrent-530-support)
- [v1.6.0](#-release-v160--api-coverage--version-compatibility)
- [v1.5.1](#-release-v151--xml-documentation-support)
- [v1.5.0](#-release-v150--nativeaot--trimming-support)
- [v1.4.0](#-release-v140--dual-stack-connection-recovery--diagnostics)
- [v1.3.1](#-release-v131--authentication-recovery-fixes)
- [v1.3.0](#-release-v130--process-info-api--metadata-maintenance)
- [v1.2.0](#-release-v120--qbittorrent-v520-support)
- [v1.1.0](#-release-v110--performance-optimizations--flexibility-enhancements)
- [v1.0.0](#-release-v100--full-api-completion--unified-standard)
- [v0.1.1](#-release-v011--authentication-service--network-refactoring)
- [v0.1.0](#-release-v010--application-preferences-api--net-10-upgrade)
- [v0.0.9](#-release-v009--torrent-api-completion--category-management)
- [v0.0.8](#-release-v008--qbittorrent-net-client-tag-management--api-refinement)
- [v0.0.7](#-release-v007--qbittorrent-net-client-refinement)
- [v0.0.6](#-release-v006--qbittorrent-net-client-enhancement)
- [v0.0.5](#-release-v005--qbittorrent-net-client-update)

## 🚀 Release v2.1.0 — Web API 2.17.0 Follow-up Fields and Write-only Passwords

**Release Date:** 2026-12-20

This release adds the remaining Web API v2.17.0 response and preference fields that reached upstream after 1.8.0, and documents the 2.17.0 behaviour changes that affect existing members: three password fields are no longer returned by `app/preferences`, changing the Web UI password terminates other sessions, and `app/getDirectoryContent` answers `403` for an unreadable directory. There are no breaking changes.

### ✨ Added

- Added `TrackerInfo.DisabledForTorrent` (`bool?`) for the `disabled_for_torrent` field of `torrents/trackers`. It is `true` when DHT, PeX or LSD is enabled globally but disabled for the torrent (a private torrent or a per-torrent override), in which case `Status` is `Disabled`. The field only appears on the `** [DHT] **`, `** [PeX] **` and `** [LSD] **` rows; regular trackers, globally disabled protocols and servers without the field leave it `null`. Upstream added it during Web API v2.17.0 development without listing it in the WebAPI changelog.
- Added `ApplicationPreferences.ExcludeFilesWithoutExtension` (`bool?`) for `exclude_files_without_extension`, which sets files whose name has no extension to "Do not download" (Web API v2.17.0).
- Added `ApplicationPreferences.LoadTorrentMaxDirectoryDepth` (`int?`) for `load_torrent_max_directory_depth` (Web API v2.17.0).

### 🔧 Changed

- `MailNotificationPassword`, `ProxyPassword` and `DynamicalDnsPassword` are documented as write-only starting with Web API v2.17.0: `app/preferences` no longer returns them, so they read as `null` on those servers, while older servers still return them. `SetApplicationPreferences` already omits `null` values, so modifying a `GetApplicationPreferences` result and writing it back does not clear the stored passwords. Set them only when the password changes; an empty string clears the password.
- `WebUiPassword` is documented together with the Web API v2.17.0 session change: changing the password through `app/setPreferences` terminates every other cookie-based session on the server (API-key sessions are unaffected) while the session that submitted the change stays valid. This client keeps the previous password, so its automatic re-login after the session expires or a `401`/`403` fails with `QbittorrentLoginFailedException`; recreate the client with the new password after changing it. The property is never returned by any version, and the plaintext must be at least 6 characters long or the server answers `400`.
- `GetDirectoryContent` and `GetDirectoryContentWithMetadata` document that Web API v2.17.0+ answers `403` (`QbittorrentForbiddenException`) when `dirPath` exists but the server cannot read it; earlier versions return an empty list instead. A missing path or a path that is not a directory still answers `404` (`QbittorrentNotFoundException`).
- `BuildInfo.QtVersion` is documented as the runtime Qt library version reported by qBittorrent 5.3.1 and later; earlier versions report the build-time Qt version.
- The README compatibility statement now names Web API v2.17.0, which 1.8.0 already supported.

### ⚠️ Compatibility

- No breaking changes. The three new properties are nullable, and servers that do not return the fields leave them `null`, so responses from every supported Web API version keep deserializing.
- The new properties are not gated on `ApiVersion`: upstream kept adding to 2.17.0 without bumping the version, qBittorrent 5.3.0 and 5.3.1 ship Web API 2.16.2, and builds that both report 2.17.0 can differ in which of these fields they return.
- Because the client treats `403` as an authentication failure and re-logins once before retrying, an unreadable directory now costs one extra `auth/login` request before `QbittorrentForbiddenException` is raised. The final exception is unchanged in shape.
- Request forms, cancellation, HTTP exception mapping, authentication recovery, retry policies, and the streaming JSON deserialization are unchanged.

### 🧪 Tests

- Added 5 tests to `WebApi217EndpointTests`: `disabled_for_torrent` deserialization for `true`, `false` and a missing field; the two new preference fields on read (present and missing) and write; the read-modify-write round trip that must not send back `mail_notification_password`, `proxy_password`, `dyndns_password` or `web_ui_password`; and the `403`/`404` mapping of `getDirectoryContent`. The suite now contains 281 tests per target.
- All 281 tests pass on each of .NET 8, 9, 10, and 11 (1,124 test executions), and the Release build of the solution, including the NativeAOT smoke project, completes with 0 warnings and 0 errors.

## 🚀 Release v2.0.0 — Application Version Type & File Priority Fixes

**Release Date:** 2026-11-17

This major release converts the qBittorrent application version from a plain string into a dedicated value type. Querying the server version, constructing `TorrentService` directly, and reading the cached version from the client all change shape. It also fixes setting file priorities, which previously sent a rejected request parameter, and adds support for servers that predate batched file priority updates.

### ✨ Added

- Added `ApplicationVersion` in `Banned.Qbittorrent.Models.Application`, a `readonly struct` carrying `Major`, `Minor`, `Patch`, and `Revision`.
- Added `ApplicationVersion.Parse` and `ApplicationVersion.TryParse`. Both accept a `v`/`V` prefix, leading zeros, a fourth numeric component, and prerelease or release-candidate suffixes (`5.4.0alpha1`, `5.0.0-rc1`); at least a major and minor component are required.
- Added `ApplicationVersion.V4_3_3` as a shared compatibility constant and a boundary used by the rename operations.
- Added numeric comparison and equality (`<`, `>`, `<=`, `>=`, `==`, `!=`, `IComparable<T>`, `IEquatable<T>`). `ToString` returns the server's original text when the value came from `Parse`, so version strings round-trip losslessly, and a normalized `Major.Minor.Patch[.Revision]` text when constructed from numbers.

### 🔧 Changed (Breaking Changes)

- `ApplicationService.GetVersion` now returns `Task<ApplicationVersion>` instead of `Task<string>`. The server response is parsed, so an unparsable version now raises `FormatException` from `GetVersion` instead of being returned as text. Call `.ToString()` on the result to recover the original server string.
- The public `TorrentService(NetService, ApiVersion)` constructor is replaced by `TorrentService(NetService, ApiVersion, ApplicationVersion)`. Consumers constructing the service directly must now supply an application version; the internal `Version`-based overload has been removed.
- `QBittorrentClient.QbittorrentVersion` has been removed. Read the version from the server with `client.Application.GetVersion()`; `QBittorrentClient.Create` no longer caches it on the client.

### 🐞 Fixed

- Fixed setting file priorities with `torrents/filePrio`, which sent the rejected parameter `ids` instead of `id` and failed with `HTTP 400`. Both `Torrent.SetFilePriority` and `Torrent.SetFilesPriority` now send `id`.
- Fixed file priority updates on servers below Web API v2.2.0, which do not accept a `|`-separated file list. `Torrent.SetFilesPriority` now sends one request per file on those servers and keeps the single batched request on v2.2.0 and later. Remaining requests stop on the first error or cancellation, and since earlier requests have already been applied, a failure can leave the torrent with a partially updated selection. This is documented on the method.
- File indexes continue to be validated up front, so the per-file loop never starts with an invalid index in the list.

### ⚠️ Compatibility

- The rename operations (`RenameTorrentFile` with a path or an index, and `RenameTorrentFolder`) previously chose between path-based and index-based requests by parsing the version string into `System.Version`, and fell back to the Web API version when the application version was unavailable. They now compare against `ApplicationVersion.V4_3_3` directly, so prerelease server versions and four-component versions are ordered numerically instead of by string, and no fallback is needed.
- `ApplicationVersion` equality and ordering intentionally ignore the prerelease suffix and the original text; `5.4.0alpha1`, `v5.4.0`, and `new ApplicationVersion(5, 4)` compare equal.
- Everything else in the 1.8.0 surface is unchanged: method names, request forms, cancellation, HTTP exception mapping, authentication recovery, retry policies, and response models. The new .NET 11 target and the streamed torrent/sync JSON deserialization shipped in 1.8.0 and are not part of this release.

### 🧪 Tests

- Added 24 `ApplicationVersion` cases covering parsing, rejection of malformed input, numeric ordering, prerelease suffixes, four-component versions, hash codes, and text preservation.
- Added 18 file priority cases covering the Web API v2.2.0 boundary through both `QBittorrentClient` and direct `TorrentService` construction, the singular `id` parameter, index validation before requests, error propagation, and cancellation.
- The suite now contains 276 tests, all passing on each of .NET 8, 9, 10, and 11. Version-query and rename tests were updated to the new return type, and the NativeAOT smoke application still runs against simulated responses.

## 🚀 Release v1.8.0 — Web API Updates and Backward Compatibility

**Release Date:** 2026-11-12

### ✨ Added

- Added an explicit .NET 11 target alongside .NET 8, 9, and 10.
- Added `Torrent.CancelTorrentMetadata` for `torrents/cancelFetchMetadata`, which cancels a metadata fetch started by `FetchTorrentMetadata` and discards cached metadata (Web API v2.17.0). Empty sources are rejected locally, `404` maps to `QbittorrentNotFoundException`, and the version check runs before any request is sent.
- Added the `error` response field for `torrents/info` and `sync/maindata` payloads (`TorrentInfo.Error`), exposing the same error text shown in the GUI (Web API v2.17.0).
- Added the `engineName` and `engineFullName` response fields to `ResultEntity` for `search/results`. `engineFullName` requires Web API v2.17.0; missing fields on older servers remain `null`.
- Added the `confirm_remove_all_tags` and `confirm_remove_tracker_from_all_torrents` preference fields for reading via `app/preferences` and writing via `app/setPreferences` (Web API v2.16.2).
- Added share limit options — `ratioLimit`, `seedingTimeLimit`, `inactiveSeedingTimeLimit`, `shareLimitAction`, and `shareLimitsMode` — to `Torrent.CreateCategory` and `Torrent.EditCategory` (Web API v2.16.2). Ratio and time limits accept `-2` to inherit the global limit and `-1` for unlimited seeding.
- Added `EnumTorrentShareLimitAction.Default` to restore the inherited share limit action, preserving the numeric values of existing enum members.

### 🔧 Changed

- Both `Torrent.GetTorrentInfos` overloads, `Sync.GetMainData`, and `Sync.GetPeerData` now deserialize UTF-8 JSON from response streams using source-generated metadata, avoiding the intermediate full-response string and reducing temporary allocations.
- Local allocation measurements with an in-memory HTTP response containing 10,000 torrents (920,001 bytes) showed approximately 28% lower per-request allocations on .NET 8 and 22% on .NET 11.
- `Torrent.EditCategory` allows omitting `savePath` on Web API v2.16.2 or later. An explicit empty path is still sent to clear the category's save path, including on older servers; only `null` means omission.

### 🐞 Fixed

- Fixed `Search.GetSearchResults` failing to deserialize the server's string-valued `status` (`Running` / `Stopped`). The existing `SearchResult.Status` public type is preserved, and object-valued and `null` statuses remain supported.

### ⚠️ Compatibility

- The original five-parameter `Torrent.CreateCategory` and `Torrent.EditCategory` signatures remain available for existing compiled consumers and positional cancellation-token calls. New category options require Web API v2.16.2; calls without them retain the legacy request behavior.
- Category share limit options and omission of `EditCategory.savePath` are rejected before sending a request on servers below Web API v2.16.2. `CancelTorrentMetadata` requires Web API v2.17.0.
- New response and preference properties are nullable, allowing responses from older servers and partial `sync/maindata` updates to omit them.
- Streaming JSON retains existing public signatures, request forms, cancellation, HTTP exception mapping, authentication recovery, and retry policies. Legacy state aliases, missing and unknown fields, JSON `null`, charset/BOM decoding, and invalid UTF-8 replacement behavior remain supported. Non-UTF-8 responses and detailed diagnostics retain buffered decoding so existing encoding handling and response previews are preserved. No preview features are enabled.

### 🧪 Tests

- Added 35 streaming JSON regression cases, bringing the suite to 225 tests, all passing on each of .NET 8, 9, 10, and 11 (900 test executions). Coverage includes legacy category requests, API version boundaries, original method signatures, response contracts, chunked JSON streams, Unicode, encoding fallbacks, cancellation, response disposal, and retry behavior. Streaming checks use content that rejects full-body buffering to verify the response is actually consumed as a stream.
- Release builds pass with warnings treated as errors. NativeAOT compilation and execution pass for all four targets on Windows x64, covering source-generated JSON for torrent lists, sync responses, string-valued search status, and the new response fields. CI is configured to run the four-target tests and NativeAOT smoke checks on Linux x64. These checks use simulated responses and do not require a live qBittorrent server.

## 🚀 Release v1.7.0 — Upstream API Parity and qBittorrent 5.3.0 Support

**Release Date:** 2026-09-18

### ✨ Added

- Added upstream API coverage for API-key rotation and deletion, client-data load/store, torrent SSL parameters, metadata fetch/parse/save, and piece availability.
- Added `Transfer.GetSpeedLimits` and `Transfer.SetSpeedLimits`, which read and write all four global and alternative speed limits in one request (Web API v2.16.0).
- Added `Transfer.PauseSession` and `Transfer.ResumeSession` for whole-session controls (Web API v2.16.2).
- Added `Application.GetFreeSpaceAtPath`, `Rss.CloneAutoDownloadingRule`, and `Torrent.DownloadFile` for server-side free-space queries, RSS rule cloning, and completed-file path lookup (Web API v2.15.2–v2.16.0).
- Added the `shareLimitsMode` option and `EnumTorrentShareLimitsMode`, plus the previously missing `shareLimitAction` parameter for share-limit operations (Web API v2.16.0 and v2.10.4 respectively).
- Added the `ignoreDotfiles` option to torrent creation tasks (Web API v2.16.0).

### 🔧 Changed

- Add Torrent now supports qBittorrent 5.3.0's `seedMode` name while retaining `skip_checking` for older servers, and adds `filePriorities` and `downloader` support.
- Torrent reannounce operations now accept optional tracker URLs, matching the upstream Python client behavior.
- Newly added endpoint methods enforce their minimum Web API versions before sending requests.
- The NativeAOT smoke application now negotiates Web API 2.16.2 and exercises the new transfer speed-limit model.

### ⚠️ Compatibility

- Newly added endpoint methods throw `QbittorrentNotSupportedException` before sending a request to an older server.
- Add Torrent continues to send the legacy parameter names where needed and sends new optional parameters only when configured.
- Adding optional parameters changes compiled method signatures for `Torrent.AddTorrent`, `Torrent.SetTorrentShareLimit`, `Torrent.SetTorrentsShareLimit`, and `Torrent.SetAllTorrentsShareLimit`. Existing source calls normally only need to be rebuilt, but applications replacing the assembly without recompilation must rebuild to avoid binary incompatibility.

### 🧪 Tests

- Added isolated contract and upstream-parity tests for the new endpoints, version boundaries, request methods, compatibility parameters, and serialization behavior.

## 🚀 Release v1.6.0 — API Coverage & Version Compatibility

**Release Date:** 2026-08-08

### ✨ Added

- Added the official Torrent Creator API, including task creation, status, torrent-file retrieval, and deletion.
- Added missing Application, Torrent, and Search operations, including build information, network interfaces, torrent export, web seeds, paths, tags, plugin listing, and search-result downloads.
- Added the remaining Add Torrent options supported by current qBittorrent releases, including temporary download paths, stop conditions, queue placement, share-limit actions, TLS fields, and forced state.
- Added `CancellationToken` support across public asynchronous network operations.

### 🔧 Changed

- Client initialization now retains both the Web API version and qBittorrent application version for compatibility decisions.
- Endpoint availability checks now support both introduction and removal versions.
- Add Torrent translates legacy directory-layout fields and sends compatible aliases while allowing older servers to ignore unknown optional fields.
- CI now runs the unit test suite in addition to Release and NativeAOT validation.

### 🐞 Fixed

- Corrected response contracts for build information, directory listings, binary torrent downloads, and other previously mismatched endpoints.
- Corrected torrent filter names introduced by Web API 2.11 and rename behavior across qBittorrent 4.3.2 and 4.3.3.
- Added missing minimum-version checks for versioned endpoints before network requests are sent.

### ⚠️ Compatibility

- Adding optional `CancellationToken` parameters changes compiled method signatures. Source consumers normally only need to rebuild, but applications replacing the assembly without recompilation may encounter binary incompatibility.

### 🧪 Tests

- Expanded isolated coverage for authentication recovery, retries, cancellation, multipart uploads, JSON converters, API versions, service contracts, and Add Torrent compatibility.
- The current suite contains 132 tests and does not require a live qBittorrent server.

## 🚀 Release v1.5.1 — XML Documentation Support

**Release Date:** 2026-07-28

This patch release adds XML documentation files to package builds and completes the documentation coverage of the public API.

---

### ✨ Added

- **NuGet IntelliSense Documentation**
  - Enabled XML documentation generation for every supported target framework.
  - Package builds now produce documentation alongside the library assembly for IDE IntelliSense.

- **Public API Documentation**
  - Added bilingual documentation for all `ApplicationPreferences` properties.
  - Documented known `ApiVersion` values, comparison operators, and public exception types.

---

### 🐞 Fixed

- **XML Documentation Diagnostics**
  - Completed missing parameter documentation.
  - Disambiguated overloaded factory method references in documentation links.
  - Eliminated all XML documentation warnings from library builds.

---

### 📦 Notes

This is a backward-compatible documentation and packaging update. It does not change runtime behavior or require consumer code changes.

## 🚀 Release v1.5.0 — NativeAOT & Trimming Support

**Release Date:** 2026-07-21

This release makes the library compatible with NativeAOT and trimmed applications without changing its public API.

---

### ✨ Added

- **Source-Generated JSON Contracts**
  - Added static `System.Text.Json` metadata for every request and response type used internally.
  - Preserved the existing null-value handling used for application preferences and cookies.

- **NativeAOT Validation**
  - Added a self-contained smoke application that exercises authentication and representative service responses.
  - Added CI coverage that publishes and runs the smoke application as a native Linux executable.

---

### 🔧 Changed

- **AOT and Trimming Analysis**
  - Enabled `IsAotCompatible` for all supported target frameworks.
  - Replaced reflection-based JSON calls with generated `JsonTypeInfo` contracts, eliminating AOT and trimming warnings from the library.

---

### 📦 Notes

This is a backward-compatible minor release. Existing consumers do not need to change their code. NativeAOT consumers can reference the package directly without enabling reflection-based JSON serialization.

## 🚀 Release v1.4.0 — Dual-Stack Connection Recovery & Diagnostics

**Release Date:** 2026-07-13

This release resolves cold-start connection failures by strengthening client initialization and adding configurable dual-stack connection recovery. It also introduces zero-dependency diagnostics for troubleshooting network failures without requiring a logging framework.

---

### ✨ Added

- **Client Network Options**
  - Added `QBittorrentClientOptions` and a corresponding `QBittorrentClient.Create` overload.
  - Added configuration for request retries, overall request timeout, TCP connection timeout, detailed diagnostics, and automatic IPv4 fallback.
  - Added `AddressFamilyPreference` with `System`, `PreferIPv4`, and `PreferIPv6` policies.

- **Dual-Stack Connection Recovery**
  - Added automatic fallback from the system connection policy to IPv4-first when connection or TLS establishment fails and DNS resolves both IPv4 and IPv6 addresses.
  - Preserved authentication cookies when replacing the internally managed HTTP handler during fallback.

- **Zero-Dependency Diagnostics**
  - Added `DiagnosticSink` for receiving real-time network diagnostics without introducing a logging dependency.
  - Added request, retry, DNS, connection, address-family, and timing context to detailed failure diagnostics.
  - Protected sensitive authentication and cookie headers from diagnostic output.

---

### 🔧 Changed

- **Client Initialization**
  - Client creation now authenticates before negotiating the qBittorrent Web API version.
  - Failed initialization now disposes internally created authentication and network resources.

- **HTTP Client Ownership**
  - Internally created clients use a dedicated cookie container and configurable connection handler.
  - Caller-provided `HttpClient` instances remain entirely caller-owned and are neither modified nor disposed by the library.

- **Retry Behavior**
  - Requests are recreated for each retry attempt.
  - Transient HTTP responses respect `Retry-After` when supplied by the server.
  - Potentially side-effecting requests are not automatically replayed after ambiguous connection failures.

---

### 🐞 Fixed

- **Cold-Start Connectivity**
  - Fixed initialization failures where the system selected an unusable address family for a dual-stack qBittorrent endpoint.
  - Fixed cold-start and restart scenarios in which API version negotiation ran before a valid authenticated session was established.

---

### 📦 Notes

This is a backward-compatible minor release. Existing `QBittorrentClient.Create` calls continue to work without changes. Automatic address-family fallback is available only for internally created HTTP clients; consumers supplying their own `HttpClient` retain full responsibility for its proxy, handler, cookie, and address-family configuration.

## 🚀 Release v1.3.1 — Authentication Recovery Fixes

**Release Date:** 2026-06-20

This patch release improves qBittorrent Web API authentication recovery, especially after qBittorrent container restarts or session invalidation.

---

### 🐞 Fixed

- **Authentication Retry Flow**
  - Requests that receive `401` or `403` now force a fresh login and retry once.
  - API version negotiation can now recover when `/api/v2/app/webapiVersion` initially returns `403`.
  - Authentication endpoints are excluded from auth retry to avoid recursive login attempts.

- **Login Response Compatibility**
  - Empty login responses are now treated as successful, matching qBittorrent behavior handled by mature clients such as `qbittorrent-api`.

---

### 🧪 Tests

- Added coverage for `403 -> login -> retry` behavior.
- Added coverage for Web API version negotiation recovering from an initial `403`.

---

### 📦 Notes

This is a backward-compatible patch release. No public API changes are required for consumers.

## 🚀 Release v1.3.0 — Process Info API & Metadata Maintenance

**Release Date:** 2026-06-13

This release focuses on qBittorrent Web API coverage, nullable timestamp consistency, converter correctness, request handling cleanup, and project legal metadata.

---

### ✨ Added

- **Application Process Info API**
  - Added `ProcessInfo` model for `/api/v2/app/processInfo`.
  - Added `ApplicationService.GetProcessInfo`.
  - Added `ApiVersion.V2_15_1` for newer qBittorrent Web API compatibility checks.

- **Legal and Package Notices**
  - Added project copyright metadata to the NuGet package.
  - Added `NOTICE` for upstream acknowledgements and third-party license notices.

---

### 🔧 Changed

- **Nullable Time Value Consistency**
  - Updated Unix timestamp-backed model properties to use `DateTimeOffset?`.
  - Applied the existing `UnixTimestampConverter` to the new `ProcessInfo.LaunchTime` property.
  - Aligned `TimeSpan`-backed duration model properties and converters around nullable `TimeSpan?` values.

- **Project Metadata and Documentation**
  - Updated README license sections with copyright and notice references.
  - Refreshed package metadata and documentation links.

- **Internal Cleanup**
  - Modernized small pieces of code style and request handling in `NetService`.
  - Improved test code null handling and formatting consistency.

---

### 🐞 Fixed

- **TimeSpan Converter Type Mismatch**
  - Fixed converter generic type mismatches that could affect nullable duration serialization and deserialization.

---

### 📦 Notes

This update includes minor API additions and metadata improvements. The timestamp nullability cleanup may affect consumers that previously treated some timestamp properties as non-nullable.

## 🚀 Release v1.2.0 — qBittorrent v5.2.0 Support

**Release Date:** 2026-05-04

This release adds support for **qBittorrent v5.2.0**, including newly introduced API endpoints.

---

### ✨ Added

- **Set Torrent Comment API**
  - Added `SetTorrentComment` for setting comment on a single torrent
  - Added `SetTorrentsComment` for setting comment on multiple torrents
  - Supports qBittorrent Web API `torrents/setComment` endpoint (v2.12.1)

---

### 🔧 Changed

- **API Version Support**
  - Updated internal API version mapping to support qBittorrent v5.2.0

---

### 📦 Notes

This is a minor update adding compatibility with the latest qBittorrent version.  
No breaking changes are introduced.

## 🚀 Release v1.1.0 — Performance Optimizations & Flexibility Enhancements

**Release Date:** 2026-03-06

This minor release focuses on **performance optimizations**, **flexibility enhancements**, and **observability improvements** to the qBittorrent .NET client library. It introduces parallel request execution, memory usage optimizations, and enhanced configuration options.

---

### ✨ Added

- **Parallel Request Execution**
  - Added `ExecuteParallelRequests` method to `NetService` for executing multiple requests concurrently
  - Significantly improves performance when fetching multiple pieces of data simultaneously

- **Enhanced Client Configuration**
  - Added `maxRetries` parameter to `QBittorrentClient.Create` for customizing retry behavior
  - Added `timeout` parameter for setting custom request timeout
  - Added `enableDetailedLogging` parameter for verbose operation logging

- **Detailed Logging**
  - Added `EnableDetailedLogging` property to `NetService`
  - Added detailed log output for request attempts, retries, and file uploads

---

### 🔧 Changed

- **Unified Client Creation**
  - Merged two `Create` methods in `QBittorrentClient` into a single method with optional parameters
  - Simplified API surface while maintaining backward compatibility

- **NetService Refactoring**
  - Updated `NetService` constructor to accept optional `HttpClient` and `timeout` parameters
  - Added `MaxRetries` property for centralized retry configuration

- **TorrentService Parameter Alignment**
  - Updated parameter names in `TorrentService` to maintain consistency with naming conventions
  - Changed `Reverse` to `ReverseEnabled` for better clarity

---

### 🚀 Optimized

- **Memory Usage**
  - Improved file upload mechanism to use `FileStream` instead of `File.ReadAllBytes`
  - Reduces memory consumption when uploading large torrent files

- **Retry Mechanism**
  - Enhanced `ExecuteWithRetry` method to support asynchronous request factories
  - Improved retry logic with detailed delay calculations and logging

- **Performance**
  - Added parallel request execution capability for faster data retrieval
  - Optimized internal request handling for better throughput

---

### 📦 Notes

This is a **minor release** with no breaking changes. All existing code will continue to work as before, while new features and optimizations are available for those who wish to use them.

Key improvements include:

- Better performance for multi-request scenarios
- Reduced memory usage during file uploads
- More flexible configuration options
- Enhanced observability through detailed logging

## 🚀 Release v1.0.0 — Full API Completion & Unified Standard

**Release Date:** 2026-02-20

This major milestone marks the **100% completion** of the qBittorrent Web API implementation. Version 1.0.0 introduces the remaining service modules, full documentation coverage, and a significant refactoring of naming conventions to ensure long-term consistency and predictability across the library.

---

### ✨ Added

- **Full API Coverage:** – Implemented all remaining core services:
  - `ApplicationService` – System state and server controls.
  - `LogService` – Server log and main log access.
  - `TransferService` – Global transfer info and speed limits.
  - `SyncService` – Main and torrent-specific synchronization.
  - `RssService` – RSS feeds, articles, and automated rules.
  - `SearchService` – Search jobs, plugin management, and results.

- **Comprehensive Documentation:** Added XML documentation comments to all public classes, properties, and methods for enhanced IntelliSense support.

---

### 🔧 Changed (Breaking Changes)

- **Unified Boolean Naming:** To eliminate ambiguity, most boolean properties have been renamed from `IsXXX` or `EnableXXX` to the `XXXEnabled` pattern.
- **Standardized Property Suffixes:** Replaced inconsistent suffixes like `Total`, `Num`, or `List` with `Count` and other descriptive terms.

**Key Renaming Mapping:**

| Old Name                       | New Name (v1.0.0)                                   |
| ------------------------------ | --------------------------------------------------- |
| `DiskCacheTtlSeconds`          | `DiskCacheTtl`                                      |
| `dht`                          | `DistributedHashTableEnabled`                       |
| `pex`                          | `PeerExchangeEnabled`                               |
| `lsd`                          | `LocalServiceDiscoveryEnabled`                      |
| `EnableCoalesceReadWrite`      | `CoalesceReadWriteEnabled`                          |
| `EnableEmbeddedTracker`        | `EmbeddedTrackerEnabled`                            |
| `IsSeed` / `IsPrivate`         | `SeedEnabled` / `PrivateEnabled`                    |
| `AutoTmm` / `ForceStart`       | `AutoTmmEnabled` / `ForceStartEnabled`              |
| `SeqDl` / `SuperSeeding`       | `SequentialDownloadEnabled` / `SuperSeedingEnabled` |
| `IsQueueingEnabled`            | `QueueingEnabled`                                   |
| `UseAltSpeedLimits`            | `AltSpeedLimitsEnabled`                             |
| `PeersTotal` / `NumPeers`      | `PeersCount`                                        |
| `SeedsTotal` / `NumSeeds`      | `SeedsCount`                                        |
| `NumLeeches` / `NumDownloaded` | `LeechesCount` / `DownloadedCount`                  |
| `DhtNodes`                     | `DhtNodesCount`                                     |

---

### 🧱 Completed Module

- ✅ **100% API Implementation:** Every endpoint group defined in the official qBittorrent Web API is now fully supported.

---

### 🧹 Improved

- **Naming Consistency:** Performed a global sweep to align method signatures and property names with the new unified standard.
- **Internal Refactoring:** Improved internal mapping logic and exception handling for better stability.

---

### 📦 Notes

This is a **major release** and contains **breaking changes** regarding property names. If you are upgrading from any v0.x.x version, please refer to the renaming table above to update your implementation.

## 🚀 Release v0.1.1 — Authentication Service & Network Refactoring

**Release Date:** 2025-12-06

This release focuses on **internal architectural improvements**, decoupling authentication logic from core network utilities.  
It introduces a dedicated **Authentication Service** and moves network handling to a new namespace to better align with the qBittorrent API structure.

---

### ✨ Added

- Added **AuthenticationService**
  - Implements explicit `Login` and `Logout` functionality.
  - Authentication logic is now separated from generic network requests, adhering to the API endpoint categorization.

---

### 🔧 Changed

- **Refactored Network Utilities:**
  - Moved `NetUtils` from `Banned.Qbittorrent.Utils.NetUtils` to `Banned.Qbittorrent.Services.NetServices`.
- **Decoupled Authentication Logic:**
  - Login operations are no longer implicitly handled within internal `Get` and `Post` network calls.
  - Authentication is now managed independently via the new `AuthenticationService`.

---

### 📦 Notes

This is primarily a structural refactor to improve code organization and maintainability.  
If your code directly references the internal `NetUtils` class, please update your namespace references to `Banned.Qbittorrent.Services`.

## 🚀 Release v0.1.0 — Application Preferences API & .NET 10 Upgrade

**Release Date:** 2025-11-21

This release introduces the new **Application Preferences API**, adds a dedicated **CHANGELOG file**, and upgrades the entire project to **.NET 10** for improved performance and long-term platform support.

---

### ✨ Added

- Added **Application Preferences API**
  - `GetApplicationPreferences` – Retrieve all qBittorrent application settings.
  - `SetApplicationPreferences` – Update application preference settings.

- Added root-level **CHANGELOG.md** file
  - All releases are now properly documented in a unified changelog format.

---

### 🔧 Changed

- Updated target frameworks:  
  → **Now supports .NET 10.0**.

---

### 📦 Notes

This is a minor feature release that extends functionality into the application-level API and aligns the project with the latest .NET ecosystem (.NET 10).  
No breaking changes are introduced, but users should update target frameworks accordingly if building custom extensions.

## 🚀 Release v0.0.9 — Torrent API Completion & Category Management

**Release Date:** 2025-10-11

This release completes the **entire Torrent API module**, introduces full **category management support**, and expands **bandwidth, share, and automation controls** for torrents.  
It also adds multi-target framework support (.NET 8 & 9) and fixes a critical tag deletion bug.

---

### ✨ **Added**

- Added full **Category Management API**
  - `CreateCategory` – Create a new category.
  - `EditCategory` – Edit an existing category.
  - `DeleteCategory`, `DeleteCategories` – Remove one or more categories.

- Added **Torrent Download Limit** controls
  - `GetTorrentDownloadLimit`, `GetTorrentsDownloadLimit`
  - `SetTorrentDownloadLimit`, `SetTorrentsDownloadLimit`, `SetAllTorrentsDownloadLimit`

- Added **Torrent Upload Limit** controls
  - `GetTorrentUploadLimit`, `GetTorrentsUploadLimit`
  - `SetTorrentUploadLimit`, `SetTorrentsUploadLimit`, `SetAllTorrentsUploadLimit`

- Added **Torrent Share Limit** management
  - `SetTorrentShareLimit`, `SetTorrentsShareLimit`, `SetAllTorrentsShareLimit`

- Added **Automatic Torrent Management** toggles
  - `SetTorrentAutoManagement`, `SetTorrentsAutoManagement`, `SetAllTorrentsAutoManagement`

- Added **Sequential Download** toggles
  - `ToggleTorrentSequentialDownload`, `ToggleTorrentsSequentialDownload`, `ToggleAllTorrentsSequentialDownload`

- Added **First/Last Piece Priority** toggles
  - `ToggleTorrentFirstLastPiecePriority`, `ToggleTorrentsFirstLastPiecePriority`, `ToggleAllTorrentsFirstLastPiecePriority`

- Added **Force Start** controls
  - `SetTorrentForceStart`, `SetTorrentsForceStart`, `SetAllTorrentsForceStart`

- Added **Super Seeding** controls
  - `SetTorrentSuperSeeding`, `SetTorrentsSuperSeeding`, `SetAllTorrentsSuperSeeding`

---

### 🧱 **Completed Module**

- ✅ All APIs under the **TorrentService** are now fully implemented.  
  This marks the completion of the entire `Torrents` endpoint group.

---

### 🔧 **Changed**

- Updated target frameworks:  
  → **Now supports both .NET 8.0 and .NET 9.0**.

---

### 🐞 **Fixed**

- Fixed incorrect version bug in **DeleteTags** API.
- Reviewed and corrected **function signatures** and **XML documentation** for accuracy and consistency.

---

### 🧹 **Improved**

- Unified code style, verified all function comments, and corrected mis-named or mis-mapped API calls.
- Enhanced developer readability and method naming consistency across single/multi/all-torrent operations.

---

### 📦 **Notes**

This release finalizes all torrent-related endpoints and improves reliability across management APIs.  
If you’re upgrading from v0.0.8, no breaking changes are expected, but it’s recommended to re-check custom wrappers for renamed methods or documentation updates.

## 🚀 Release v0.0.8 — qBittorrent .NET Client Tag Management & API Refinement

**Release Date:** 2025-10-01

This release introduces comprehensive tag management APIs, improves naming consistency, and refines parameter handling for multi-torrent operations.

---

### 🇨🇳 **Happy National Day!**

Wishing everyone a joyful and relaxing **National Day** 🎆  
Thank you for supporting the project — enjoy the holidays and happy coding!

---

### ✨ **Added**

- Added **CreateTag** and **CreateTags** functions for creating one or more tags.
- Added **DeleteTag** and **DeleteTags** functions for removing tags from qBittorrent.
- Added **RemoveTorrentTag**, **RemoveTorrentTags**, **RemoveTorrentsTag**, and **RemoveTorrentsTags** functions for detaching tags from torrents.
- Added **AddTorrentTag**, **AddTorrentTags**, **AddTorrentsTag**, and **AddTorrentsTags** functions for assigning tags to torrents.

---

### 🔧 **Changed**

- `GetTorrentInfo` now retrieves **only a single** `TorrentInfo` object.
  > ⚠️ Note: the **parameter order** for `GetTorrentInfo` and `GetTorrentInfos` has changed.
- All pluralized parameter names (e.g. multiple `hashes`) now use plural form instead of “List” suffix for consistency.
- Updated function names to match singular/plural logic — e.g., `AddPeers` → `AddTorrentPeer` / `AddTorrentPeers` based on argument count.
- Corrected and standardized **ArgumentException** descriptions for better clarity.

---

### 🧹 **Improved**

- Parameter naming and API design now follow a unified and predictable convention between single- and multi-torrent operations.
- Improved internal code readability and developer ergonomics.

---

### 📦 **Notes**

This release introduces minor breaking changes in method signatures (parameter order and naming).  
Please review your code when upgrading from earlier versions, especially for functions involving **GetTorrentInfo** or **peer/tag operations**.

## 🚀 Release v0.0.7 — qBittorrent .NET Client Refinement

**Release Date:** 2025-09-30

This release fixes core torrent control issues, adds new torrent management APIs, and aligns function organization with the official qBittorrent API documentation.

---

### 🐛 **Fixed**

- Fixed a bug affecting **Resume Torrent** and **Pause Torrent** functions, ensuring they now work as expected.

---

### ✨ **Added**

- Added **IncreaseTorrentPriority**, **DecreaseTorrentPriority**, **MaximalTorrentPriority**, and **MinimalTorrentPriority** functions for fine-grained torrent queue control.
- Added **SetTorrentCategory**, **GetAllCategories**, and **GetAllTags** functions for category and tag management.

---

### 🔧 **Changed**

- Reorganized the source code to follow the **same order as the official qBittorrent API documentation**, improving maintainability and readability.

---

### 📦 **Notes**

This update is fully backward-compatible.  
Users upgrading from previous versions do not need to change existing code unless they wish to use the new priority or category management APIs.

## 🚀 Release v0.0.6 — qBittorrent .NET Client Enhancement

**Release Date:** 2025-09-29

This release expands torrent management capabilities, refines API version handling, and introduces an API implementation progress document for better visibility.

---

### ✨ **Added**

- Added **API Implementation documentation** to track feature completion progress.
- Added support for **retrieving torrent web seeds**.
- Added the **Add Peers** API for manually adding peers to a torrent.
- Added **Get torrent pieces’ states** and **Get torrent pieces’ hashes** functions.

---

### 🔧 **Changed**

- Reworked the **API version system** — `ApiVersion` has been converted from a _class_ to a _static struct_ for improved efficiency and reduced allocation overhead.
- Renamed `EditTracker` → `EditTorrentTracker` for consistency.
- Renamed `RemoveTrackers` → `RemoveTorrentTrackers` for clarity.
- Renamed `GetTorrentContents` → `GetTorrentFiles` to better reflect qBittorrent’s API naming.

---

### 🧹 **Improved**

- Reduced unnecessary `new` allocations for API version references.
- Improved internal consistency and readability in torrent-related service methods.

---

### 📦 **Notes**

This update is fully backward-compatible except for renamed tracker-related methods and the `GetTorrentFiles` function.  
If you previously used `EditTracker()` or `GetTorrentContents()`, please update them to `EditTorrentTracker()` and `GetTorrentFiles()` respectively.

## 🚀 Release v0.0.5 — qBittorrent .NET Client Update

**Release Date:** 2025-09-27

This release adds tracker management and shutdown control features, improves code consistency, and refines the public API design.

---

### ✨ **Added**

- Added support for **editing** and **removing trackers**.
- Added the ability to **shut down qBittorrent** remotely via the Web API.

---

### 🔧 **Changed**

- Removed the `Async` suffix from all function names for a cleaner API surface.

  > (All functions remain asynchronous internally.)

- Standardized and improved **XML documentation comments** across all public methods.

---

### 🧹 **Improved**

- API calls with no return data now use **void-returning methods**, matching the qBittorrent API behavior.
- General internal refactoring for better maintainability and clarity.

---

### 📦 **Notes**

This update is fully backward-compatible with previous versions, except for function name changes (removed `Async`).
If you were previously calling methods like `AddTorrentAsync()`, please update them to `AddTorrent()`.
