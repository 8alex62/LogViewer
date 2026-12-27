# 0008. Desktop reader: positional reads rather than memory mapping

- Status: accepted
- Date: 2026-12-27
- Amends: the mentions of memory mapping and `memmap2` in ADR 0001, 0003, 0006 and 0007

## Context

The specs planned to read local files through a memory mapping (`memmap2`). Two facts make it a poor fit:

- `Mmap::map` is an `unsafe` function, because the mapped bytes may change while Rust code holds a reference to them, which is undefined behavior. The workspace sets `unsafe_code = "forbid"`, which allows no local exception.
- A log is often still being written, rotated or truncated by another process. On Linux, reading a mapped page past the new end of a truncated file kills the process (`SIGBUS`).

## Decision

**Read local files with the positional reads of the standard library**: `FileExt::read_at` on Linux and `FileExt::seek_read` on Windows.

Reasons:

1. **Safety**: no `unsafe` code, and a file changed by another process gives a short read or an error, never undefined behavior.
2. **Same shape as the port**: `LogSource::read_at` takes an offset and a buffer, like the system calls, so the reader stays a thin layer.
3. **No dependency** to add, audit and update.

## Consequences

- Each read costs a system call and a copy. The line index reads by 64 KiB chunks, which should keep this cost low; the benchmarks of [US-36](https://stelor.fibery.io/LogViewer/User_Story/36) will tell.
- The reader has one small function per operating system.
- **Door left open**: only the native reader knows how the bytes are read. Revisit on measured evidence, if the target of the specs (first lines of a 1 GB file in under 1 s) is missed because of the reads. Memory mapping would then need an exception to the `unsafe_code` rule.
