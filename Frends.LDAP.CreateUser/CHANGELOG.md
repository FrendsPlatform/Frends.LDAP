# Changelog

## [2.1.0] - 2026-12-17
### Important
- This package adds migration file (migration.json) for automatic migration. At the time of writing, this Frends feature is not available and will be added in a future Frends release.

### Added
- Added `IgnoreCertificates` option to `Connection` to ignore server certificate validation errors.
- Task now targets .NET 10 (in addition to .NET 8).
- Added missing migration.json file

## [2.0.0] - 2026-10-27
### Changed
- Added `Options` and `CancellationToken` parameters to the Task method.
- Added `ThrowErrorOnFailure` and `ErrorMessageOnFailure` options. By default LDAP errors are now thrown instead of returned in the result.
- **[Breaking Change]** The `Error` result property is now an object with `Message` and `AdditionalInfo` instead of a string. Validation and connection errors are now handled through the same error handling as LDAP errors.
- Updated the target framework to .NET 8.

## [1.2.0] - 2026-02-03
### Changed
- Improved documentation for Host parameter usage

## [1.1.0] - 2025-09-26
### Updated
- Added option to set the password for the new user in Unicode.

## [1.0.0] - 2022-09-23
### Added
- Initial implementation
