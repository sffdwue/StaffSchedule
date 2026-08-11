<<<<<<< HEAD
# Staff Schedule & Working Hours

A weekly staff scheduling system with working-hours tracking, built as .NET microservices
behind an API gateway, with an Angular front end and SQL Server for storage.

The weekly grid reproduces the company's existing schedule sheet (staff down the side,
Monday–Sunday across the top, morning and evening shifts per cell), and the hours
calculation reproduces the `Sample-PTSheet.xlsx` workbook exactly — including its
`MOD(end - start, 1)` overnight wrap and its `IFERROR(..., 0)` treatment of "Off".

---

## Architecture

```
                    Angular SPA  (http://localhost:4200)
                              |
                              v
                    API Gateway  (YARP, :5000)
             /api/auth  /api/employees  /api/schedule  /api/reports
                    |             |              |
        +-----------+             |              +--------------+
        v                         v                             v
  Employee Service (:5101)  Schedule Service (:5102)   Reporting Service (:5103)
        |                         |                             |
        v                         v                    (no database of its own —
  StaffSchedule_Employees   StaffSchedule_Schedules      composes the other two)
```

| Project | Port | Owns | Responsibility |
| --- | --- | --- | --- |
| `StaffSchedule.Employee.Api` | 5101 | `StaffSchedule_Employees` | Employees, default shift timings, user accounts, JWT issuance |
| `StaffSchedule.Schedule.Api` | 5102 | `StaffSchedule_Schedules` | Rostered shifts, the weekly grid, copy-week |
| `StaffSchedule.Reporting.Api` | 5103 | — | Timesheets and hours totals |
| `StaffSchedule.Gateway` | 5000 | — | Single entry point, routing, CORS, edge token validation |
| `StaffSchedule.Shared` | — | — | Contracts, the hours calculator, auth helpers, service clients |

**Why Reporting has no database.** It answers questions that span two services, so it
composes their data over HTTP rather than duplicating it. That keeps a single source of
truth for both employees and shifts.

**Database per service.** Each service owns its own SQL Server database and never reaches
into another's. Cross-service references (a `ScheduleEntry.EmployeeId`) are plain GUIDs
with no foreign key across the boundary.

---

## The hours calculation

The original workbook computes each shift with:

```excel
=IFERROR(MOD(TIMEVALUE(end) - TIMEVALUE(start), 1), 0)
```

`ShiftHoursCalculator` in `StaffSchedule.Shared` is a direct port:

- `MOD(..., 1)` → a shift crossing midnight wraps instead of going negative (6 PM–2 AM = 8 h).
- `IFERROR(..., 0)` → `"Off"`, blanks, and unparseable text count as zero.

`WorkbookParityTests` pins this to the workbook's own July tab: morning **16.0**,
evening **36.5**, combined **52.5**. If the port ever drifts, those tests fail.

---

## Prerequisites

- .NET 10 SDK
- Node.js 20.11+ and npm
- SQL Server (LocalDB, Express, or full) reachable on `localhost`

The databases are created automatically on first run — EF Core migrations are applied at
startup, and the sample roster and week are seeded if the tables are empty.

---

## Running it

There are two ways to run this, and they serve different purposes.

### Hosted mode — one URL, works from phones

The gateway serves the built Angular app from its own `wwwroot`, so the UI and the API
share a single origin on port 5000. Nothing else needs to be exposed.

```powershell
.\publish-web.ps1     # builds Angular, copies it into the gateway
.\start-backend.ps1
```

Then open <http://localhost:5000>.

Re-run `publish-web.ps1` after any change under `web/`.

### Development mode — live reload

```powershell
.\start-backend.ps1
cd web; npm start
```

Then open <http://localhost:4200>. The dev server calls the gateway at
`http://localhost:5000/api` cross-origin, which the gateway's CORS policy allows.

The Employee service must be listening before the Schedule service starts, because the
Schedule service seeds the sample week by asking the Employee service who is on the roster.
`start-backend.ps1` handles that ordering.

To stop the services:

```powershell
.\stop-backend.ps1
```

---

## Access it from a phone

The app is responsive and the schedule grid keeps the staff-name column pinned while the
day columns scroll sideways, so it is usable on a phone screen.

**1. Publish and start in hosted mode** (see above) — the phone must talk to port 5000,
not the Angular dev server.

**2. Allow port 5000 through Windows Firewall.** Run this in an **Administrator**
PowerShell window:

```powershell
New-NetFirewallRule -DisplayName "Staff Schedule (port 5000)" -Direction Inbound -Protocol TCP -LocalPort 5000 -Action Allow -Profile Private,Public -RemoteAddress LocalSubnet
```

`-RemoteAddress LocalSubnet` is the important part: it limits access to devices on the same
local network, so joining a coffee-shop Wi-Fi does not expose the app to strangers on it.

To undo it later:

```powershell
Remove-NetFirewallRule -DisplayName "Staff Schedule (port 5000)"
```

**3. On the phone**, connect to the same Wi-Fi and open `http://<your-pc-ip>:5000`.

Find the address with:

```powershell
Get-NetIPAddress -AddressFamily IPv4 | Where-Object InterfaceAlias -eq 'Wi-Fi' | Select-Object IPAddress
```

### What is and is not exposed

| Bound to | What |
| --- | --- |
| `0.0.0.0:5000` | Gateway only — reachable from the network |
| `127.0.0.1:5101/5102/5103` | The three services — localhost only, never reachable from the network |

Traffic is plain HTTP on the local network, and the JWT signing key is the development
placeholder committed in `appsettings.json`. That is acceptable for testing on your own
Wi-Fi, but before this carries real staff data it needs a real signing key, changed
passwords, and HTTPS.

### Reaching it from outside your network

The setup above is local-network only. If you need access from anywhere — over mobile data,
or from another site — the options in increasing order of effort are a tunnel
(`dev tunnels`, Cloudflare Tunnel, ngrok), or a proper deployment to Azure App Service /
Container Apps with the databases on Azure SQL. Ask and I can set either up.

### Sign in

| Username | Password | Role | Sees |
| --- | --- | --- | --- |
| `admin` | `Admin@123` | Admin | Everything; can edit the roster and the schedule |
| `sushma` | `Password@123` | Admin | Everything |
| `hari`, `ravi`, `anusha`, … | `Password@123` | Staff | The schedule, plus their own hours |

Every seeded employee has a login: the username is their first name in lower case
(`srikrishna` for Sri Krishna).

> These are development seed credentials. Change `Jwt:Key` and the seeded passwords before
> putting this anywhere other than a developer machine.

---

## API

All routes below are reachable through the gateway at `http://localhost:5000`.
Swagger UI is available per service at `/swagger` when running in Development.

### Auth
| Method | Route | Notes |
| --- | --- | --- |
| POST | `/api/auth/login` | Returns a JWT |
| GET | `/api/auth/me` | The signed-in employee |
| POST | `/api/auth/change-password/{employeeId}` | Self, or any employee if Admin |

### Employees
| Method | Route | Access |
| --- | --- | --- |
| GET | `/api/employees?rosterOnly=true&includeInactive=false` | Any signed-in user |
| GET | `/api/employees/{id}` | Any signed-in user |
| POST | `/api/employees` | Admin |
| PUT | `/api/employees/{id}` | Admin |
| DELETE | `/api/employees/{id}` | Admin — deactivates |
| DELETE | `/api/employees/{id}?permanent=true` | Admin — removes outright |
| POST | `/api/employees/{id}/reactivate` | Admin |

Deleting defaults to deactivation so past timesheets stay attributable to a real person.

### Schedule
| Method | Route | Access |
| --- | --- | --- |
| GET | `/api/schedule/week?weekStart=2026-08-10` | Any signed-in user |
| GET | `/api/schedule/entries?from=&to=&employeeId=` | Any signed-in user |
| POST | `/api/schedule/entries` | Admin — upsert one cell |
| POST | `/api/schedule/entries/bulk` | Admin — save many cells at once |
| DELETE | `/api/schedule/entries/{id}` | Admin |
| DELETE | `/api/schedule/employees/{employeeId}?from=` | Admin |
| POST | `/api/schedule/week/copy` | Admin — copy a week onto another |

`weekStart` accepts any date inside the week; it snaps back to the Monday.

### Reports
| Method | Route | Access |
| --- | --- | --- |
| GET | `/api/reports/timesheet/{employeeId}?from=&to=` | Own timesheet, or any if Admin |
| GET | `/api/reports/timesheet/{employeeId}/month?year=&month=` | Own timesheet, or any if Admin |
| GET | `/api/reports/hours?from=&to=` | Admin |
| GET | `/api/reports/hours/week?weekStart=` | Admin |
| GET | `/api/reports/hours/month?year=&month=` | Admin |

---

## Tests

```bash
dotnet test
```

Covers the hours calculator, workbook parity, and week/month boundary handling.

---

## Configuration

Each service reads `appsettings.json`. The settings you are most likely to change:

| Setting | Meaning |
| --- | --- |
| `ConnectionStrings:*Db` | SQL Server connection. Use `Server=localhost\SQLEXPRESS;…` for a named instance |
| `Jwt:Key` | Signing key — must be identical across all services and at least 32 characters |
| `Services:EmployeeApi` / `Services:ScheduleApi` | Where a service finds its neighbours |
| `Cors:AllowedOrigins` | Origins allowed to call the API |

All of these can be overridden with environment variables, e.g. `Jwt__Key`.

---

## Project layout

```
SampleProject/
├── StaffSchedule.sln
├── start-backend.ps1 / stop-backend.ps1
├── src/
│   ├── shared/StaffSchedule.Shared/        Contracts, hours calculator, auth, service clients
│   ├── services/
│   │   ├── Employee/StaffSchedule.Employee.Api/
│   │   ├── Schedule/StaffSchedule.Schedule.Api/
│   │   └── Reporting/StaffSchedule.Reporting.Api/
│   └── gateway/StaffSchedule.Gateway/
├── tests/StaffSchedule.Shared.Tests/
└── web/                                    Angular front end
```
=======
# StaffSchedule
SampleStaffPortal
>>>>>>> 306bcebc92f4bf395f8d7780f22eb62650db7b9c
