# 0004. Keep gRPC IPC on desktop rather than direct calls (FFI)

- Status: accepted
- Date: 2026-11-21 (decision taken on 2026-11-14)

## Context

On desktop the UI spawns the Core as a child process (sidecar), bound to `127.0.0.1` on a random port with a shared token, and talks to it over gRPC (ADR 0002). An alternative is to load the Core as a native library and call it directly through FFI (`csbindgen` or `uniffi`), removing the process boundary.

## Decision

**Keep gRPC over loopback on desktop.**

Reasons:

1. **One contract**: desktop and web use the same protobuf messages; gRPC is their natural transport on desktop. FFI would add native libraries to ship per OS and architecture, and an async boundary to manage by hand.
2. **Isolation**: if the Core crashes or misbehaves on untrusted content, the UI stays alive and can restart the sidecar.
3. **Low cost**: a loopback call is sub-millisecond, and `GetLines` returns pages of lines, so round trips are few.

## Consequences

- The UI manages the Core process: start, token, port discovery, restart, and stop on exit.
- The Core listens on loopback only and rejects requests without the shared token.
- **Door left open**: thanks to the Clean Architecture (ADR 0006) the application layer does not depend on the transport. Revisit only on measured evidence: `GetLines` p99 above 16 ms (one frame) while scrolling, measured with `criterion` benchmarks plus an end-to-end test.

## Addition of 2026-12-28: plain HTTP rather than HTTPS

The decision above does not change. This section explains why gRPC runs over plain HTTP on loopback.

HTTPS mostly protects from someone on the network between both programs. Here there is no network: the Core only listens on `127.0.0.1`, which is set in the code. HTTPS would bring:

- **Encryption**: almost nothing. Capturing loopback traffic usually needs administrator rights, which already give access to the log files and to the memory of both processes.
- **Access control**: nothing. The token already refuses the other programs of the machine; HTTPS alone would not.
- **Proof that the server is our Core**: the only real gain. If the Core dies, another program can take its port and receive the next requests, with the paths of files.

The last risk is limited without HTTPS: the UI reads the address from the standard output of the process it has just started, and knows when this process ends. **The UI must send no request once the Core has stopped.**

In return, HTTPS needs a certificate for `127.0.0.1`, created at each launch, given to the UI and checked by it: more security code, and new ways to fail at startup.

Revisit if:

- the Core must be reached from another machine: HTTPS becomes mandatory;
- the local channel must be hardened: prefer a named pipe on Windows and a Unix domain socket on Linux to HTTPS. There is no port to take, and the system controls who can connect, at the cost of one implementation per system.
