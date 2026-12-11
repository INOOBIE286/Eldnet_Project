# Never Grow Old Leave Desk

Leave Desk is an ASP.NET Core MVC application for submitting, reviewing, and tracking employee leave, overtime, and undertime. It uses seven related MySQL tables and one read view.

## Quick demo on Windows

With the .NET 10 SDK and MySQL Server 8.0 installed, open PowerShell in this folder and run `./Start-LocalDemo.ps1`. Open [Leave Desk](http://localhost:5180) when the server starts. If MySQL is installed in another folder, pass its bin path with `-MySqlBin`. The launcher starts its own loopback database with the sample accounts below, and clears the demo data when stopped with Ctrl+C.

## Set up and run

1. Install the .NET 10 SDK and MySQL Server 8.0.16 or newer. MySQL Workbench and a Visual Studio version with .NET 10 and the ASP.NET and web development workload are optional.
2. Open `database/01-schema.sql` in MySQL Workbench and run the whole file using a database administrator account. Run `database/02-demo-data.sql` against the fresh database to load classroom accounts and requests.
3. Create an application database account. Set a unique password before you run this example as an administrator.

   ```sql
   CREATE USER 'leavedesk_app'@'localhost' IDENTIFIED BY 'REPLACE_WITH_YOUR_DB_PASSWORD';
   GRANT SELECT, INSERT, UPDATE, DELETE ON leave_desk.* TO 'leavedesk_app'@'localhost';
   ```

4. From this folder, save the connection string as a development user secret. Substitute your actual MySQL port and application account password.

   ```powershell
   dotnet user-secrets set "ConnectionStrings:LeaveDesk" "Server=localhost;Port=3306;Database=leave_desk;User ID=leavedesk_app;Password=YOUR_DB_PASSWORD;SslMode=Preferred" --project src/LeaveDesk
   dotnet run --project src/LeaveDesk
   ```

5. Open [Leave Desk](http://localhost:5180). In Visual Studio, open `NeverGrowOld.slnx`, set `LeaveDesk` as the startup project, and choose the LeaveDesk launch profile after setting the connection string. For a host outside Development, supply `ConnectionStrings__LeaveDesk` through the host's environment or secret store.

The database login from step 3 gives the application permission to read and write MySQL. The website accounts below are separate. Use the seeded accounts only for the classroom demo.

| Role | Email | Demo password |
| --- | --- | --- |
| Employee | employee@leavedesk.test | `123` |
| Manager | manager@leavedesk.test | `123` |
| Second employee | staff@leavedesk.test | `123` |

## Demo walkthrough

1. Sign in as Ana Cruz, the employee account. The Overview shows request counts, recent history, and her vacation and sick leave balances.
2. Open **New request**. Submit a leave application on an available weekday. Open the request in **My requests** to edit it while pending. The **Overtime** and **Undertime** tabs require minutes and a departure time, respectively.
3. Sign out and sign in as Mira Santos. Open **Approval queue**, select the request, enter a note if needed, and approve or reject it.
4. Return to Ana’s account and check the updated status, reviewer, and balance. Try a second approval to see that the original decision stands.
5. As Mira, open **Employee directory** to manage profiles, departments, and leave types. The **About / Contact** page identifies the project team and its contact path.

## Project structure

| Location | Purpose |
| --- | --- |
| `src/LeaveDesk/Controllers` | MVC endpoints for accounts, workspace, requests, and directory |
| `src/LeaveDesk/Models` | Entities, form validation, and leave-day calculation |
| `src/LeaveDesk/Views` | Razor pages and shared layout |
| `src/LeaveDesk/Data` | Parameterized MySQL commands, reads, and transactions |
| `src/LeaveDesk/wwwroot` | Responsive styles and page scripts |
| `database` | Schema and sample data |
| `tests` | xUnit cases and Playwright browser checks |
| `docs` | Software requirements specification and test record |

## Test commands

Run `dotnet test NeverGrowOld.slnx` from the project folder. For browser tests, load the schema and sample data into a **fresh disposable MySQL instance**, configure the app to use it, then run the following from `tests/ui`.

```powershell
npm install
npx playwright install chromium
npm test
```

The browser tests create and update records. Set `LEAVEDESK_TEST_URL` if the test site runs on a different address. Set `E2E_CHROME_PATH` if you want to test with an installed Chrome executable.
