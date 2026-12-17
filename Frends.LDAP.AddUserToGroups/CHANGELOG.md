# Changelog

## [3.1.0] - 2026-12-17
### Important
- This package adds migration file (migration.json) for automatic migration. At the time of writing, this Frends feature is not available and will be added in a future Frends release.

### Added
- Added `IgnoreCertificates` option to `Connection` to ignore server certificate validation errors.
- Task now targets .NET 10 (in addition to .NET 8).
- Added missing migration.json file

## [3.0.0] - 2026-10-27
### Changed
- Task now requires the new `Options` parameter with `ThrowErrorOnFailure` and `ErrorMessageOnFailure` properties. By default the Task still throws on failure.
- **[Breaking Change]** `Result.Error` is now an object with `Message` and `AdditionalInfo` instead of a string. It is populated when `ThrowErrorOnFailure` is false.
- Updated the Task to target .NET 8.

## [2.1.0] - 2026-02-03
### Changed
- Improved documentation for Host parameter usage

## [2.0.0] - 2026-01-29
### Changed
- [Breaking] Input: Changed GroupDistinguishedName (string) to GroupDistinguishedNames (string[]) to support adding users to multiple groups in a single operation.
- Result: Added Details property for operation details. Error now only contains error messages for failures.

## [1.2.0] - 2025-11-20
### Fixed
- Fixed LDAP exception when adding duplicate users with skip option enabled.

## [1.1.0] - 2025-08-13
### Fixed
- Fixed KeyNotFoundException when checking empty groups for existing users.

## [1.0.1] - 2024-03-01
### Fixed
- Fixed issue with UserExistsAction parameter when AD returned another error message by adding method to actually check if the user is in the group.

## [1.0.0] - 2022-10-07
### Added
- Initial implementation
