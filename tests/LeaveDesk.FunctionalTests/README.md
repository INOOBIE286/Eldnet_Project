# Leave Desk functional tests (Playwright + NUnit)

25 automated functional tests, one per test case in the test plan (TC-01 to TC-25), covering five features:

| Fixture | Feature | Test cases |
| --- | --- | --- |
| `F01_RequestEditingWithdrawalTests` | F-01 Request Editing and Withdrawal | TC-01 to TC-05 |
| `F02_LeaveRequestSubmissionTests` | F-02 Leave Request Submission | TC-06 to TC-10 |
| `F03_OvertimeUndertimeRequestTests` | F-03 Overtime and Undertime Requests | TC-11 to TC-15 |
| `F04_RequestApprovalTests` | F-04 Request Approval | TC-16 to TC-20 |
| `F05_EmployeeDirectoryTests` | F-05 Employee Directory Management | TC-21 to TC-25 |

## Layout

- `Pages/` page objects. Every browser interaction lives here, separate from test logic.
- `Support/` settings, accounts, fixed test dates, and the shared sign-in session.
- `Tests/` one fixture per feature and one test method per test case.
- `leavedesk.runsettings` browser, base URL, and sequential execution.

## Run

In Visual Studio, open **Test > Test Explorer** and choose **Run All**. Or, from the `Never Grow Old` folder:

```powershell
dotnet test tests/LeaveDesk.FunctionalTests --logger "console;verbosity=normal"
```

You do not need to start the app first. Before the first test, the suite checks http://localhost:5180.
If nothing is running there, it runs `Start-LocalDemo.ps1` in the background, which creates a fresh demo
MySQL database and starts Leave Desk, and it stops both after the last test. The first start can take up
to a minute while the app builds. If Leave Desk is already running, the suite uses it as is.

Requirements: the .NET 10 SDK and MySQL Server 8.0. If MySQL is not in the default
`C:\Program Files\MySQL\MySQL Server 8.0\bin`, set `MySqlBin` in `leavedesk.runsettings`.

The suite uses the browser named by `<Channel>` in `leavedesk.runsettings` (`msedge` for Microsoft Edge,
`chrome` for Google Chrome). To watch the browser, set `$env:HEADED = "1"` before `dotnet test`.

Other options:

- Run one feature: `dotnet test tests/LeaveDesk.FunctionalTests --filter "FullyQualifiedName~F04"`
- Different address: `$env:LEAVEDESK_TEST_URL = "http://localhost:5182"`

The tests create records (a QA employee per run, requests, approvals), so each run leaves data behind.
When the suite starts the app itself, every run gets a fresh demo database. If you started the app
yourself, restart it before the run you record.

Screenshots of any failing test are saved under `bin/Debug/net10.0/failures/`.

## Test data and credentials

The manager and Ana Cruz accounts are the fictional classroom accounts from `database/02-demo-data.sql`.
Their demo password is read from `leavedesk.runsettings` (`DemoPassword`) or the `LEAVEDESK_DEMO_PASSWORD`
environment variable. Employees created by the suite get a random password generated during the run.
