# Cross-platform build notes

## Shared implementation

`HDiffTools.Core` owns the package-generation behavior used by both UI projects:

- firmware name parsing
- output file naming
- `PkgHeaderInfo` layout and serialization
- CRC32 calculation
- `hdiffi` invocation
- origin, compressed, and bidirectional diff package generation

Keep compatibility-sensitive changes in the core project so Windows and macOS use the same implementation.

## hdiffi version

The required tool version is:

```text
HPatchLite::hdiffi v1.0.2
```

Place the platform-specific executable beside the application:

- Windows: `hdiffi.exe`
- macOS: `hdiffi`

The core runner validates `hdiffi -v` before generating compressed or diff packages.

## macOS executable permission

After publishing the macOS app, ensure the bundled `hdiffi` is executable:

```sh
chmod +x hdiffi
```
