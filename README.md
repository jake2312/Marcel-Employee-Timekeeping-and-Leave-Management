# Marcel - Employee Timekeeping and Leave Management

Marcel is a full-stack employee timekeeping and leave management system built with:
- **Frontend:** Angular + Angular Material
- **Backend:** ASP.NET Core Web API
- **Database:** SQL Server + EF Core

It includes role-based JWT authentication, timekeeping, leave workflows, reports, audit logs, demo seed data, and unit tests.

## Project Structure
```text
.
|-- backend
|   |-- Marcel.sln
|   |-- Marcel.Api
|   |-- Marcel.Application
|   |-- Marcel.Domain
|   |-- Marcel.Infrastructure
|   `-- tests/Marcel.Tests
`-- frontend
    |-- angular.json
    |-- package.json
    `-- src/app
        |-- core
        |-- features
        |-- layout
        `-- shared
```

## Prerequisites
- .NET SDK 10+
- Node.js 20+ and npm
- SQL Server LocalDB or SQL Server instance

## Backend Setup
1. Configure connection string in:
   - `backend/Marcel.Api/appsettings.json`
   - `backend/Marcel.Api/appsettings.Development.json`
2. Restore/build:
   ```powershell
   cd backend
   dotnet restore
   dotnet build Marcel.sln
   ```
3. Apply migrations:
   ```powershell
   dotnet ef database update --project Marcel.Infrastructure --startup-project Marcel.Api
   ```
4. Run API:
   ```powershell
   dotnet run --project Marcel.Api
   ```

API base URL: `https://localhost:7114/api` (or as configured by launch settings).

### Notes on Seeding
On startup, API runs migrations and seeds demo data:
- Roles: Admin, HR, Supervisor, Employee
- 2 Departments
- 2 Shifts (Day/Night)
- Leave types and balances
- 10 demo users (1 Admin, 1 HR, 2 Supervisors, 6 Employees)
- 14-day sample attendance sessions/summaries
- sample leave requests (pending/approved/denied)

## Frontend Setup
1. Install dependencies:
   ```powershell
   cd frontend
   npm install
   ```
2. Run development server:
   ```powershell
   npm start
   ```
3. Build production bundle:
   ```powershell
   npm run build
   ```

Frontend default URL: `http://localhost:4200`

## Test Credentials
Use password: **`Passw0rd!`** for all demo users.

- Admin: `marcel.admin@demo.local`
- HR: `marcel.hr@demo.local`
- Supervisor (OPS): `supervisor.ops@demo.local`
- Supervisor (ENG): `supervisor.eng@demo.local`
- Employees:
  - `employee.ops1@demo.local`
  - `employee.ops2@demo.local`
  - `employee.ops3@demo.local`
  - `employee.eng1@demo.local`
  - `employee.eng2@demo.local`
  - `employee.eng3@demo.local`

## Running Tests
Backend unit tests:
```powershell
cd backend
dotnet test Marcel.sln
```

Included tests cover:
- late/undertime calculations
- leave overlap rules
- clock-in/out rule checks

## Key API Endpoints
- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `GET /api/auth/me`
- `POST /api/timekeeping/clock-in`
- `POST /api/timekeeping/clock-out`
- `GET /api/timekeeping/me`
- `GET /api/timekeeping/employee/{id}`
- `POST /api/timekeeping/admin/close-open-session`
- `POST /api/leave/request`
- `GET /api/leave/me`
- `GET /api/leave/pending`
- `POST /api/leave/{id}/approve`
- `POST /api/leave/{id}/deny`
- `POST /api/leave/{id}/cancel`
- `GET /api/reports/attendance?export=csv`
- `GET /api/reports/lates-undertimes`

All API responses use envelope:
```json
{
  "success": true,
  "message": "...",
  "data": {},
  "errors": []
}
```

## Database Design Notes
Core EF entities:
- Users (ASP.NET Identity)
- Employees
- Departments
- Shifts
- AttendanceSessions
- AttendanceLogs
- AttendanceDailySummaries
- LeaveTypes
- LeaveBalances
- LeaveRequests
- LeaveApprovals
- AuditLogs

### AttendanceDailySummaries Approach
Marcel uses a **persisted computed table** (`AttendanceDailySummaries`).
- It is recalculated whenever sessions are clocked out or manually closed.
- It stores worked minutes, late, undertime, overtime, break minutes, and day status.
- It supports efficient reporting queries and CSV exports.

## API + DB + UI Walkthrough
1. **Auth:** Login returns JWT + profile + roles.
2. **Timekeeping:** Employee clocks in/out; raw events are saved in `AttendanceLogs` and sessions in `AttendanceSessions`.
3. **Computation:** On session close, backend updates `AttendanceDailySummaries` using shift rules (including night-shift logic).
4. **Leave:** Employee files leave; approvals flow by Supervisor then HR (configurable one-step/two-step).
5. **Audit:** Leave decisions, role changes, and manual attendance closures create audit records in `AuditLogs`.
6. **Reports/UI:** Angular pages call report endpoints with filters and export CSV; admin pages manage master data.

## Optional Screenshot Placeholders
- `docs/screenshots/login.png`
- `docs/screenshots/dashboard.png`
- `docs/screenshots/timekeeping.png`
- `docs/screenshots/leave.png`
- `docs/screenshots/reports.png`
- `docs/screenshots/admin.png`

## Important Notes
- NuGet may report transitive vulnerability warnings from older package dependency chains; update package versions to your target runtime baseline before production deployment.
- Replace JWT key and environment secrets before any production use.
