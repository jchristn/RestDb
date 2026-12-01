# Change Log

## Current Version

v2.1.1

Dependencies

- Voltaic 2.2.1 (from 2.1.0), Watson 7.2.2 (from 7.2.0), SyslogLogging 2.3.1 (from 2.2.2), Microsoft.Data.SqlClient 7.1.1 (from 7.1.0).
- Tests: Touchstone.Core, Touchstone.Cli, Touchstone.XunitAdapter, and Touchstone.NunitAdapter 0.2.0 (from 0.1.12); NUnit 5.0.0 (from 4.6.1).
- Packages: RestDb 2.1.1 and RestDb.McpServer 2.1.1.
- Follow-up refresh: Watson 7.3.3, SyslogLogging 2.4.2, Voltaic 2.4.1, Radiant 0.1.4, Inputty 1.0.15, Microsoft.Data.SqlClient 8.0.0 (resolves the transitive System.Security.Cryptography.Pkcs advisory GHSA-846f-f764-76mx), MySqlConnector 3.0.0. Microsoft.Data.Sqlite and Npgsql move to 11.0.0 on net10.0 and to 10.0.15 / 10.0.4 on net8.0 (the 11.x packages are net10.0-only).
- Tests: Touchstone 1.1.0 (Core, Cli, NunitAdapter) and Touchstone.Xunit2Adapter 1.1.0 (replaces Touchstone.XunitAdapter); suite IDs use `-` instead of `.` (`QueryBuilder-Sqlite`, `LiveApi-Sqlite`); Microsoft.NET.Test.Sdk 18.12.0, xunit.runner.visualstudio 4.0.1, NUnit3TestAdapter 6.3.1.
- Dashboard: react-router 8.5.3 (Dependabot alerts #21-#26).

MCP behavior (from Voltaic 2.1.1 through 2.2.1)

- stdio, TCP, and WebSocket answer requests before `initialize` with `-32600` (except `ping`), and a second `initialize` too. This applies to direct JSON-RPC tool methods as well as `tools/call`.
- Invalid tool arguments (missing required properties, schema violations) return a tool result with `isError: true` naming the property, instead of JSON-RPC `-32602`. Unknown tools are still `-32602`.
- `initialize` with an unsupported protocol version negotiates `2025-11-25` instead of failing.
- Stateless `2026-07-28` requests must carry `io.modelcontextprotocol/clientCapabilities` in `params._meta`; stateless `ping` is removed (`404`, `-32601`).
- CORS preflight echoes the headers the browser requested; SSE streams open with a comment (before `2025-11-25`) or a priming event (from `2025-11-25`).
- HTTP sessions are capped (10,000, 100 per client), and one message is limited to 16 MiB (1 MB on WebSocket).

Telemetry

- RestDb.McpServer subscribes to the `Voltaic` meter and activity source: per-request transport, session, schema-validation, and tool-stage metrics, including requests rejected before a tool runs. The `RestDb.McpServer` tool span nests under Voltaic's server span, and Voltaic continues a trace context sent by the MCP client.
- RestDb subscribes to the `SyslogLogging` meter (log entries, destination writes and latency, syslog bytes sent).

Tests

- MCP transport and access tests complete the handshake before calling tools (raw WebSocket and Content-Length framed TCP included) and assert that Voltaic clients initialize on connect and a second `initialize` is refused.
- Updated cases for `isError` argument validation, version negotiation, stateless `_meta`, stateless `ping` removal, the SSE prelude, and preflight headers. Schema-acceptance tests now also fail when a validation `isError` result comes back.
- New Telemetry cases: `DependencyMeters` (Radiant subscriptions and a log entry on the SyslogLogging meter) and `McpVoltaicSpans` (Voltaic subscriptions, server-request metrics, and the tool span nesting under Voltaic's server span). 226 cases.

## Previous Versions

v2.1.0

Observability

- RestDb emits metrics and traces on a `RestDb` meter and activity source: every API operation (counter by operation, outcome, and status code; duration; in-flight; errors by `error.type`), every workflow stage (`resolve_table`, `describe`, `parse_request`, `query`, `enrich_context`, `serialize`, `apply_config`), every database call (client spans and metrics by system, database, and operation; connection-open time including pool wait; rows; transaction commits and rollbacks; SQLSTATE on failures), authentication decisions, configuration start-up, reloads, and updates, records written, and build and configuration gauges. SQL text, parameters, row data, and secrets are never recorded.
- Watson's built-in HTTP telemetry is enabled explicitly, and RestDb names Watson's per-request span with the route template (`GET /{database}/{table}`), including requests rejected by authentication.
- RestDb.McpServer emits a `RestDb.McpServer` meter and activity source: tool calls by tool, transport, invocation style, and outcome; RestDb API calls by method, route template, and outcome; connection counts; build and configuration gauges. It propagates W3C `traceparent` to RestDb so a tool call and its RestDb request are one trace.
- Each process hosts one Radiant 0.1.2 host that exports over OTLP and serves Prometheus (RestDb `9464`, MCP server `9465`), with .NET runtime and process metrics and the Npgsql, MySqlConnector, and HttpClient pool meters. Configure RestDb with the new `Telemetry` section of `restdb.json`, and the MCP server with `RESTDB_MCP_TELEMETRY_*`, `RESTDB_MCP_OTLP_*`, and `RESTDB_MCP_PROMETHEUS_*` variables or `--no-telemetry`, `--otlp-endpoint`, `--no-otlp`, `--prometheus-host`, `--prometheus-port`, and `--no-prometheus`. The Prometheus endpoint is off by default in stdio mode.
- Docker Compose (both `Docker/` and `Docker/factory/`) adds Prometheus 3.5.4, Tempo 2.6.1, and Grafana 13.0.2 with provisioned datasources and five dashboards in a `RestDb` folder (`assets/grafana`). Healthchecks probe `127.0.0.1` and all host ports are configurable. Grafana credentials come from `GRAFANA_ADMIN_USER` and `GRAFANA_ADMIN_PASSWORD`.
- The dashboard workspace ends with an External services card (Grafana, Prometheus, Tempo, MCP) showing URLs, default credentials, and live reachability, translated into all ten locales.
- Failed requests log their trace id. The unknown-API-key log line no longer prints the presented key.
- See [TELEMETRY.md](TELEMETRY.md).

Fixes

- The root page now declares `charset=utf-8`. The previous `utf8` label made `HttpClient` refuse the body, so the MCP `restdb_check_system_health` tool always failed.
- Start-up no longer initializes every configured database twice.
- `Docker/factory/` now includes the `restdb.json` and `context.json` its compose file mounts.

Tooling and tests

- Added `build-all.sh`, `build-server.sh`, `build-dashboard.sh`, and `build-mcp.sh`, equivalent to the `.bat` scripts.
- Added a Telemetry test suite (17 cases) using in-memory meter and activity listeners: API operation, stage, database (SQLite, success and failure), auth, configuration, gauge, span naming, route template, host lifecycle, MCP tool, MCP proxy propagation, and network-failure paths, plus an end-to-end test that scrapes a live RestDb server's Prometheus endpoint.
- Packages: RestDb 2.1.0 and RestDb.McpServer 2.1.0 (adds the Radiant 0.1.2 dependency).

v2.0.0

Platform and providers

- Retargeted to `net8.0` and `net10.0`.
- Removed `DatabaseWrapper` in favor of native SQL Server, MySQL, PostgreSQL, and SQLite implementations.
- Added bearer-token authentication alongside the configured API key header.
- Added runtime-editable `restdb.json` and `context.json` APIs.
- Added `_context` support on database and table metadata routes so context can be returned inline with database names, described tables, and table schema responses.
- Fixed filtered DELETE route handling to correctly apply querystring filters.
- Fixed provider-specific `LIKE` generation so MySQL no longer emits invalid escape syntax.
- Dependencies: Microsoft.Data.SqlClient 7.1.0, Microsoft.Data.Sqlite 10.0.12, MySqlConnector 2.6.2, Npgsql 10.0.3, Newtonsoft.Json 13.0.4, Watson 7.2.0, SyslogLogging 2.2.2, Inputty 1.0.13, and ExpressionTree 1.1.2. `SQLitePCLRaw.bundle_e_sqlite3` is pinned to 3.0.5 to ship SQLite >= 3.50.2 (CVE-2025-6965).
- NuGet packages include symbol packages (`.snupkg`).

Dashboard

- Added the RestDb dashboard for browsing schemas, rows, and table operations, with editors for server settings and database, table, and global context.
- Added a SQL query console (`/query`) with JSON copy and CSV download.
- Initial workspace loads fetch only database and selected-table metadata.

MCP server (`RestDb.McpServer`)

- Exposes the RestDb API over MCP HTTP, TCP, WebSocket, and stdio, built on Voltaic 2.1.0. `tools/list` and `tools/call` work on every transport, and each tool is also callable as a direct JSON-RPC method.
- HTTP `/mcp` serves handshake-era clients (`initialize` plus `Mcp-Session-Id`) and stateless `2026-07-28` clients such as Claude Code 2.1.x, and sends the immediate SSE prelude and `202 Accepted` notification responses that Codex expects.
- `tools/list` publishes only the RestDb tools. `ping` returns `{}` (plus `resultType: "complete"` under `2026-07-28`). Tool arguments are validated against each tool's input schema, including `additionalProperties`.
- Failed RestDb requests (non-2xx) are flagged `isError: true` in `tools/call` results. Results carry only RestDb's own `x-` response headers (`x-expression`, `x-restart-required`, `x-operation-message`) and omit `Headers` when there are none.
- RestDb API-key and bearer-token authentication are configured on the `RestDb.McpServer` process (`--api-key`, `--bearer-token`, `RESTDB_MCP_*`), not in agent client configs.
- `RestDb.McpServer install` configures Claude Code, Codex, Gemini CLI, and Cursor MCP definitions from the command line.
- **Security:** listeners bind to loopback by default (HTTP and WebSocket `localhost`, TCP `127.0.0.1`), and loopback-bound HTTP and WebSocket listeners refuse non-loopback clients even when they spoof `Host: localhost`. Pass `--http-host +`, `--ws-host +`, and `--tcp-host 0.0.0.0` to accept remote clients; Docker Compose sets these.
- **Security:** HTTP and WebSocket refuse browser origins other than loopback with `403` (extend with `--allowed-origins` / `RESTDB_MCP_ALLOWED_ORIGINS`), and CORS echoes the allowed origin instead of `*`. `POST /mcp` requires `Content-Type: application/json` (`415` otherwise). TCP accepts only `Content-Length` / `Content-Type` framing, so a browser's HTTP request is dropped.
- **Security:** an optional MCP bearer token (`--mcp-token` / `RESTDB_MCP_TOKEN`) is required on HTTP and on the WebSocket upgrade request (`Authorization: Bearer <token>`). Rejections return `401` with an RFC 6750 `WWW-Authenticate: Bearer` challenge. `install` writes the token into client configs as an `Authorization` header. TCP and stdio are unauthenticated by design.
- **Security:** Streamable HTTP sessions are created only by a successful `initialize`. `POST /mcp` without a session gets `400` (except `initialize` and `ping`), and an unknown, expired, or terminated `Mcp-Session-Id` gets `404`.

Documentation and tooling

- Added `REST_API.md` and `MCP_API.md` to document the HTTP and MCP surfaces.
- Rebuilt the Postman collection around the current routes, with runtime settings and context management requests and examples aligned with the bundled `sample.db` data.
- Docker Compose runs the published `restdb`, `restdb-dashboard`, and `restdb-mcp` images, and the root `build-*.bat` scripts publish multi-arch images.

Tests

- Shared Touchstone suite exposed through CLI, xUnit, and NUnit runners.
- Query-builder coverage for every SQL-emitting API route across all supported providers.
- Live API coverage through `RestDb.Test.Automated`, including Docker-backed MySQL, PostgreSQL, and SQL Server runs, validating inserted, updated, retrieved, and deleted data, plus negative cases (401, 404, and 400).
- MCP coverage for the stateless and session paths, SSE notification relay, session rules, `tools/call` on every transport, downstream error flagging, response-header trimming against a live server, schema validation, and negative cases (unknown tool, missing argument, failing handler, unknown protocol version, malformed JSON, mismatched `Mcp-Method`, invalid sessions, unsupported HTTP methods).
- Access-control coverage against the production server configuration: Origin allow and deny (including lookalike origins and preflight), `415` for non-JSON bodies, token accept and reject on HTTP and WebSocket with the caller reaching tool handlers, loopback-only clients against a spoofed `Host` from a LAN address, and TCP rejection of browser-style HTTP requests.

## Previous Versions

v2.0.1

- Breaking change caused by dependency updates
- Multiple insert API
- Internal refactor
- More complete Postman environment
- Error codes

v1.3.0

- Dependency update
- Support for ```DateTimeOffset``` types

v1.2.7

- .NET 5 support
- Dependency update
- Change to pagination

v1.2.5

- Dependency update
- Raw query API

v1.2.2

- Fix for multi-platform

v1.2.1

- Logo and listener notifications (localhost, wildcard)

v1.2.0

- Dependency updates
- Added support for Sqlite
- Table creation, drop, and truncate APIs
- .NET Core only (removed support for .NET Framework)

v1.1.0

- Dependency updates
- Async operation
- ```_describe``` no longer needs ```=true``` in the querystring

v1.0.3

- Retarget to .NET Core and .NET Framework
 
v1.0.x

- PostgreSQL support
- Authentication via API key
- Initial release


