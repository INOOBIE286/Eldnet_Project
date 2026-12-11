# Leave Desk test record

**Run date** 30 November 2026 (Asia/Manila)  
**Environment** Windows, .NET SDK 10.0.402, MySQL Community Server 8.0.46 on loopback, Chrome with Playwright 1.62.1  
**Data** Fresh schema and fictional seed records from `database/01-schema.sql` and `database/02-demo-data.sql`  
**Result** 16 unit cases and 16 browser cases passed. No cases were skipped.

## Unit cases

Run `dotnet test NeverGrowOld.slnx`. The test project calls the leave-day calculator and validates request models directly.

| ID | Input or action | Expected and observed | Result |
| --- | --- | --- | --- |
| U01 | Count Dec 4 to Dec 4, 2026 | 1 weekday | Pass |
| U02 | Count Dec 5 to Dec 6, 2026 | 0 weekdays | Pass |
| U03 | Count Dec 4 to Dec 7, 2026 | 2 weekdays | Pass |
| U04 | Count Dec 7 to Dec 13, 2026 | 5 weekdays | Pass |
| U05 | Count end before start | 0 weekdays | Pass |
| U06 | Validate weekday-spanning leave with a leave type | Valid | Pass |
| U07 | Validate weekend-only leave | Invalid | Pass |
| U08 | Validate reversed leave range | Invalid | Pass |
| U09 | Validate leave without a leave type | Invalid | Pass |
| U10 | Validate 1 overtime minute | Valid | Pass |
| U11 | Validate 720 overtime minutes | Valid | Pass |
| U12 | Validate 0 overtime minutes | Invalid | Pass |
| U13 | Validate 721 overtime minutes | Invalid | Pass |
| U14 | Validate overtime without a duration | Invalid | Pass |
| U15 | Validate undertime without a time, then with 15:00 | Invalid, then valid | Pass |
| U16 | Validate a leave range longer than 366 days | Invalid | Pass |

## Browser cases

Run the Playwright commands in the setup guide against a fresh demo instance. Each case verifies the page and feedback emitted by the actual MVC application. Manager operations run under a MySQL account with application grants.

| ID | Browser action | Expected and observed | Result |
| --- | --- | --- | --- |
| B01 | Visit Overview signed out and follow About | Redirect to sign-in. About displays the group name. | Pass |
| B02 | Submit an incorrect password | Generic error. Password field is cleared. | Pass |
| B03 | Sign in as Ana Cruz | Overview loads. Vacation balance is eight days. | Pass |
| B04 | Open the manager queue and another employee's overtime request as Ana | Queue returns 403. Other employee’s record returns 404. | Pass |
| B05 | Submit two weekdays of leave and update the reason | Pending record shows two days and the revised reason. | Pass |
| B06 | File another leave request for overlapping dates | Form displays an overlap error. | Pass |
| B07 | Submit 721 overtime minutes, then 90 | Server rejects 721 and stores the 90-minute request. | Pass |
| B08 | Submit undertime at 15:30 and open the edit form | Details show 3:30 PM and the form retains 15:30. | Pass |
| B09 | Withdraw without an antiforgery token, then through the form | Direct POST returns 400. Valid withdrawal removes the pending record. | Pass |
| B10 | Filter the manager queue to Pending | The page reloads with the Pending filter in the URL and displays pending rows. | Pass |
| B11 | Approve leave with a note and resubmit the same decision | Status and review note are recorded. The balance decreases once, from eight to six. | Pass |
| B12 | Attempt to approve leave beyond the remaining balance | Review shows a balance error. Request stays Pending and balance stays six. | Pass |
| B13 | Reject overtime and approve seeded undertime | Overtime is Rejected and undertime is Approved. | Pass |
| B14 | Add, rename, and delete a department and leave type. Attempt to delete a referenced department. | Catalog changes persist. Existing balances survive a default change. Referenced department is protected with a readable message. | Pass |
| B15 | Add, edit, archive, and reactivate an employee | Updated profile appears. Archiving invalidates sign-in, and reactivation restores it. | Pass |
| B16 | Open a leave form at 390 px wide and sign out | Form and sign-in fit the viewport. Sign-out returns to login. | Pass |

The first browser run exposed a server error when deleting a department referenced by employee records. MySQL returned the generic constraint code for the application account. The controller now handles both MySQL codes for this condition. The full suite passed on a fresh database after the fix.

On 1 December 2026, a targeted Chrome check verified the password visibility control on the persistent site at desktop width and on the temporary demo at mobile width. The field starts hidden, revealing and hiding keeps the same text without submitting the form, and Enter works on the toggle. A failed sign-in cleared and hid the field. A valid sign-in succeeded with the password visible.

After the classroom password reset on 1 December 2026, all three profiles signed in on the persistent site using the new test password. The 16 browser cases also passed on a fresh MySQL database with the updated sample data.
