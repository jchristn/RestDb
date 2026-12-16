<img src="https://raw.githubusercontent.com/jchristn/RestDb/main/assets/database-icon.png" width="96" height="96" alt="RestDb">

# RestDb

RestDb puts a REST API in front of the tables in Microsoft SQL Server, MySQL, PostgreSQL, and SQLite. You point it at a database, and it gives you HTTP routes for SELECT, INSERT, UPDATE, DELETE, TRUNCATE, and DROP, plus schema description, expression-based search, pagination, and raw SQL. No ORM, no generated code, no service layer to write first.

The project ships as three images on Docker Hub:

| Image | What it runs | Container port(s) |
|---|---|---|
| [`jchristn77/restdb`](https://hub.docker.com/r/jchristn77/restdb) | The RestDb REST API server (.NET 8) | `8000` |
| [`jchristn77/restdb-dashboard`](https://hub.docker.com/r/jchristn77/restdb-dashboard) | A browser dashboard for RestDb, served by nginx | `80` |
| [`jchristn77/restdb-mcp`](https://hub.docker.com/r/jchristn77/restdb-mcp) | An MCP server that exposes the RestDb API as tools for AI agents | `8010` (HTTP), `8011` (TCP), `8012` (WebSocket) |

Each image is published for `linux/amd64` and `linux/arm64/v8`, tagged with a release version (for example `v2.0.0`) and `latest`. Source, issues, and full documentation live at [github.com/jchristn/RestDb](https://github.com/jchristn/RestDb).

## Why you might want it

The common case is a database that already exists and something that needs to reach it over HTTP. A front end prototype, an internal tool, a script running on another machine, a low-code tool that speaks REST but not SQL Server's wire protocol. RestDb lets those clients read and write rows with plain `GET`, `POST`, `PUT`, and `DELETE` instead of shipping a database driver and connection string to each of them.

It also works well as a quick way to look inside a database. Start the stack, open the dashboard, and you can browse tables, edit rows, and run SQL without installing a desktop client.

The MCP image is the newer piece. It lets an agent such as Claude Code, Codex, Gemini CLI, or Cursor list databases, describe tables, query, and modify rows through the same API, with the same API key controls. RestDb also keeps a `context.json` file of plain-language notes about each database and table ("primary key is person_id, department_id relates each person to a department"), and both the API and the MCP server can return those notes alongside the schema. Agents get much better at writing correct queries when they have them.

## Architecture

`jchristn77/restdb` is the only image that talks to your databases. It reads its listener, API keys, and database connections from `restdb.json`, and its table and database notes from `context.json`, both in `/app`. Everything else goes through it.

`jchristn77/restdb-dashboard` is a static single-page app. Your browser loads it from the dashboard container and then calls the RestDb API directly, using the server URL and API key you enter at login. The dashboard container itself never connects to RestDb or to a database, so the RestDb port has to be reachable from the browser.

`jchristn77/restdb-mcp` is a client of RestDb. It holds the RestDb URL and API key (from `RESTDB_MCP_*` environment variables) and proxies each MCP tool call to a RestDb REST route. MCP clients authenticate to the MCP server separately, with an optional bearer token, and never see the RestDb API key.

```
 browser ──► restdb-dashboard (:8080 → 80)
    │
    └──────────────────────────► restdb (:8000) ──► SQL Server / MySQL / PostgreSQL / SQLite
                                     ▲
 AI agent ──► restdb-mcp (:8010 HTTP, :8011 TCP, :8012 WS)
```

Both .NET services emit OpenTelemetry traces over OTLP and serve Prometheus metrics (RestDb on `9464`, the MCP server on `9465`). The Compose stack in the repository wires these into Prometheus, Tempo, and Grafana with five provisioned dashboards, and an MCP tool call and the RestDb request it makes show up as a single trace.

## Getting started with Docker Compose

The fastest route is the Compose stack in the repository's `Docker` directory. It runs all three images from pinned version tags, mounts a sample SQLite database named `sample`, and enables API key authentication with the key `default`.

```
git clone https://github.com/jchristn/RestDb
cd RestDb/Docker
docker compose up -d
```

Once the containers report healthy, you have:

| Service | Address |
|---|---|
| RestDb API | `http://localhost:8000` |
| Dashboard | `http://localhost:8080` |
| MCP over HTTP | `http://localhost:8010/mcp` |
| MCP over TCP | `tcp://localhost:8011` |
| MCP over WebSocket | `ws://localhost:8012/mcp` |
| Grafana | `http://localhost:3000` (`admin` / `admin`) |
| Prometheus | `http://localhost:9090` |
| Tempo | `http://localhost:3200` (OTLP on `4317` and `4318`) |

Every host port can be moved with an environment variable, for example `RESTDB_HOST_PORT=8100` or `RESTDB_GRAFANA_HOST_PORT=3001`. The full list is in [`Docker/compose.yaml`](https://github.com/jchristn/RestDb/blob/main/Docker/compose.yaml). Change the Grafana credentials with `GRAFANA_ADMIN_USER` and `GRAFANA_ADMIN_PASSWORD` anywhere other than your own machine.

To log in to the dashboard, open `http://localhost:8080`, enter `http://localhost:8000` as the server URL and `default` as the API key, and pick either the `x-api-key` header or a bearer token. The icons in the top right open editors for the live `restdb.json` and `context.json`. Compose mounts both files from the `Docker` directory, so changes made in the dashboard or through the API persist on the host.

A first request from the command line:

```
curl -H "x-api-key: default" http://localhost:8000/_databases
curl -H "x-api-key: default" "http://localhost:8000/sample/person?_max=5&_index=1"
```

Stop the stack with `docker compose down`.

## Running the images with docker run

If you would rather wire things up yourself, put the containers on a shared network so the MCP server can reach RestDb by name. Run these from the repository's `Docker` directory, or substitute your own `restdb.json` and `context.json`:

```
docker network create restdb

docker run -d --name restdb --network restdb -p 8000:8000 \
  -v "$(pwd)/restdb.json:/app/restdb.json" \
  -v "$(pwd)/context.json:/app/context.json" \
  -v "$(pwd)/sample.db:/app/sample.db" \
  jchristn77/restdb:v2.0.0

docker run -d --name restdb-dashboard --network restdb -p 8080:80 \
  jchristn77/restdb-dashboard:v2.0.0

docker run -d --name restdb-mcp --network restdb \
  -p 8010:8010 -p 8011:8011 -p 8012:8012 \
  -e RESTDB_MCP_SERVER_URL=http://restdb:8000 \
  -e RESTDB_MCP_API_KEY=default \
  -e RESTDB_MCP_API_KEY_HEADER=x-api-key \
  -e RESTDB_MCP_HTTP_HOST=+ -e RESTDB_MCP_HTTP_PORT=8010 \
  -e RESTDB_MCP_TCP_HOST=0.0.0.0 -e RESTDB_MCP_TCP_PORT=8011 \
  -e RESTDB_MCP_WS_HOST=+ -e RESTDB_MCP_WS_PORT=8012 \
  jchristn77/restdb-mcp:v2.0.0
```

A few things trip people up here. The MCP server listens on loopback by default and refuses non-loopback clients, so the `+` and `0.0.0.0` host settings are what make it reachable from outside the container. RestDb checks that the HTTP `Host` header matches its listener hostname, which is why the bundled `restdb.json` uses `"ListenerHostname": "*"`. And the bundled `restdb.json` sends traces to `http://tempo:4317`; without a Tempo container that export simply fails and RestDb keeps serving requests.

## Configuration notes

`restdb.json` is where you add real databases. Each entry in `Databases` has a `Name` (which becomes the first segment of the URL path), a `Type` (`SqlServer`, `Mysql`, `Postgresql`, or `Sqlite`), and the connection details. Authentication is controlled by `Server.RequireAuthentication`, `Server.ApiKeyHeader`, and the `ApiKeys` list, where each key can be allowed or denied `GET`, `POST`, `PUT`, and `DELETE` separately. **RestDb is unauthenticated unless you turn this on.** The bundled Docker configuration turns it on; your own configuration should too.

For the MCP server, `RESTDB_MCP_SERVER_URL`, `RESTDB_MCP_API_KEY`, `RESTDB_MCP_API_KEY_HEADER`, and `RESTDB_MCP_BEARER_TOKEN` control how it calls RestDb. `RESTDB_MCP_TOKEN` requires MCP clients to send `Authorization: Bearer <token>` on HTTP and WebSocket, and `RESTDB_MCP_ALLOWED_ORIGINS` adds browser origins beyond localhost. Set `RESTDB_MCP_TOKEN` before exposing the MCP ports beyond your own machine.

## Documentation

- [README.md](https://github.com/jchristn/RestDb/blob/main/README.md): overview, request examples, and authentication
- [REST_API.md](https://github.com/jchristn/RestDb/blob/main/REST_API.md): every REST route
- [MCP_API.md](https://github.com/jchristn/RestDb/blob/main/MCP_API.md): MCP tools, transports, and access control
- [ADD_TO_AGENTS.md](https://github.com/jchristn/RestDb/blob/main/ADD_TO_AGENTS.md): connecting Claude Code, Codex, Gemini CLI, and Cursor
- [TELEMETRY.md](https://github.com/jchristn/RestDb/blob/main/TELEMETRY.md): metrics, spans, dashboards, and alerts
- [CHANGELOG.md](https://github.com/jchristn/RestDb/blob/main/CHANGELOG.md): release history

RestDb is open source under the MIT license; see [LICENSE.md](https://github.com/jchristn/RestDb/blob/main/LICENSE.md). Bugs and feature requests are welcome on [GitHub issues](https://github.com/jchristn/RestDb/issues).
