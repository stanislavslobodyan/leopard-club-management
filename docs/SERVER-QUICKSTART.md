# LEOPARD server: first LAN version

The server hosts the club database and an HTTP API. Run one server instance on the club's always-on administration PC. The database is created under that Windows account at `%LOCALAPPDATA%\LEOPARD\club.sqlite3`.

## Run from source

On the host PC, install the .NET 10 SDK, open CMD in the repository folder, and run:

```cmd
set "ASPNETCORE_URLS=http://0.0.0.0:47832"
dotnet run --project src\LEOPARD.Server\LEOPARD.Server.csproj
```

The server PC's local address is shown by `ipconfig`. Check it from another computer:

```cmd
curl http://SERVER-IP:47832/api/health
```

The response contains `"status":"ready"`. For example, if the host address is `192.168.1.20`, use `http://192.168.1.20:47832/api/health`.

Before the first server start, you can move one existing club database to the host: close LEOPARD, copy `%LOCALAPPDATA%\LEOPARD\club.sqlite3` from the chosen source PC to the same path under the Windows account that will run the server, and keep a backup of the original. Once the server is running, all connected workstations should use the server launcher so that no new data is written to separate local databases.

Run a desktop workstation against the shared database with the supplied CMD launcher. Copy `tools\server\Start-LEOPARD-Client.cmd` next to `LEOPARD.exe`, run it, and enter the host PC's IPv4 address. The desktop app uses the API for reads and writes. To start it manually from CMD:

```cmd
set "LEOPARD_API_URL=http://192.168.1.20:47832"
LEOPARD.exe
```

Replace the example address with the host PC address. Leave `LEOPARD_API_URL` unset to use this workstation's local SQLite database.

## Publish for Windows x64

Build a self-contained package on a PC with the .NET 10 SDK:

```cmd
dotnet publish src\LEOPARD.Server\LEOPARD.Server.csproj -c Release -r win-x64 --self-contained true -o publish\LEOPARD-Server
```

Copy the complete publish folder to the host PC and copy `tools\server\Start-LEOPARD-Server.cmd` beside `LEOPARD.Server.exe`. Double-click the launcher or run it in CMD. To start manually:

```cmd
set "ASPNETCORE_URLS=http://0.0.0.0:47832"
LEOPARD.Server.exe
```

Allow inbound TCP port `47832` only on the private club network in Windows Firewall. Do not expose this initial version to the public internet. Authentication and user roles are planned as the next project item.

## API available in this version

| Method | Endpoint | Action |
|---|---|---|
| GET | `/api/health` | Check server availability and version |
| GET | `/api/computers`, `/api/clients`, `/api/tariffs` | Read active records; add `?includeArchived=true` to include archive |
| POST / PUT / PATCH | `/api/computers`, `/api/clients`, `/api/tariffs` | Add, edit, archive, or restore records |
| GET | `/api/sessions/active`, `/api/reservations`, `/api/history` | Read current sessions, bookings, and history |
| POST | `/api/sessions` | Start a session |
| POST | `/api/sessions/{id}/extend`, `/api/sessions/{id}/end` | Extend or finish a session |
| POST / PUT / DELETE | `/api/reservations` | Create, edit, or cancel a booking |
| GET | `/api/reports/accrued?date=2026-12-18` | Read accrued session charges for a date |

All connected desktop workstations read and update the central database. Keep only one server instance running for that database. Connected desktop clients refresh their data about every five seconds.
