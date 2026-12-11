import assert from "node:assert/strict";
import { createRequire } from "node:module";
import { mkdir } from "node:fs/promises";
import { join } from "node:path";

const require = createRequire(import.meta.url);
const { chromium } = require(process.env.PLAYWRIGHT_MODULE ?? "playwright");
const baseURL = process.env.LEAVEDESK_TEST_URL ?? "http://localhost:5180";
const browser = await chromium.launch({ executablePath: process.env.E2E_CHROME_PATH, chromiumSandbox: true });
const employee = await browser.newContext({ baseURL });
const manager = await browser.newContext({ baseURL });
const user = await employee.newPage();
const reviewer = await manager.newPage();
let passed = 0;

async function check(name, action) {
    await action();
    console.log(`PASS ${++passed} ${name}`);
}

async function heading(page, text) {
    await page.getByRole("heading", { name: text, exact: true }).waitFor();
}

async function alert(page, text) {
    await page.getByRole("alert").filter({ hasText: text }).waitFor();
}

async function login(page, email, password) {
    await page.goto("/Account/Login");
    await page.getByLabel("Work email").fill(email);
    await page.getByLabel("Password", { exact: true }).fill(password);
    await page.getByRole("button", { name: "Sign in" }).click();
}

async function requestForm(page, kind) {
    await page.goto(`/Requests/Create?kind=${kind}`);
    await heading(page, "New request");
}

async function reviewRequest(page, path) {
    const url = new URL(path);
    url.searchParams.set("review", "true");
    await page.goto(url.toString());
}

async function screenshot(page, name) {
    if (!process.env.LEAVEDESK_CAPTURE_DIR) return;
    await mkdir(process.env.LEAVEDESK_CAPTURE_DIR, { recursive: true });
    await page.screenshot({ path: join(process.env.LEAVEDESK_CAPTURE_DIR, name + ".png"), fullPage: true });
}

let leaveUrl;
let overtimeUrl;
let undertimeUrl;
let overQuotaUrl;
try {
    await check("Anonymous users reach sign-in and can read About", async () => {
        await user.goto("/");
        await heading(user, "Sign in");
        await screenshot(user, "01-sign-in");
        await user.getByRole("link", { name: "About / Contact" }).click();
        await heading(user, "About / Contact");
        await user.getByText("Never Grow Old", { exact: true }).waitFor();
    });
    await check("Password visibility toggles and incorrect sign-in clears the field", async () => {
        await user.goto("/Account/Login");
        await user.getByLabel("Work email").fill("employee@leavedesk.test");
        const password = user.getByLabel("Password", { exact: true });
        await password.fill("WrongPassword");
        assert.equal(await password.getAttribute("type"), "password");
        await user.getByRole("button", { name: "Show password" }).click();
        assert.equal(await password.getAttribute("type"), "text");
        assert.equal(await password.inputValue(), "WrongPassword");
        await user.getByRole("button", { name: "Hide password" }).press("Enter");
        assert.equal(await password.getAttribute("type"), "password");
        assert.equal(await password.inputValue(), "WrongPassword");
        await user.getByRole("button", { name: "Sign in" }).click();
        await alert(user, "The email or password is incorrect.");
        assert.equal(await password.inputValue(), "");
        assert.equal(await password.getAttribute("type"), "password");
    });
    await check("Seeded employee signs in and sees leave balances", async () => {
        await login(user, "employee@leavedesk.test", "123");
        await heading(user, "Overview");
        await user.getByText("Welcome, Ana.", { exact: true }).waitFor();
        assert.match(await user.locator(".balance").filter({ hasText: "Vacation leave" }).innerText(), /8 days/);
        await screenshot(user, "02-employee-overview");
    });
    await check("Employee cannot access the review queue or another employee's record", async () => {
        assert.equal((await user.goto("/Requests/Review")).status(), 403);
        await heading(user, "Access denied");
        assert.equal((await user.goto("/Requests/Details/2?kind=Overtime")).status(), 404);
        await heading(user, "Page not found");
    });
    await check("Create and update a pending leave request", async () => {
        await requestForm(user, "Leave");
        await user.getByLabel("Leave type").selectOption({ label: "Vacation leave" });
        await user.getByLabel("Start date").fill("2026-12-10");
        await user.getByLabel("End date").fill("2026-12-11");
        await user.getByLabel("Reason").fill("Browser test leave");
        await user.getByRole("button", { name: "Submit request" }).click();
        await heading(user, "Leave request");
        leaveUrl = user.url();
        await user.getByText("2 days", { exact: true }).waitFor();
        await user.getByRole("link", { name: "Edit request" }).click();
        await user.getByLabel("Reason").fill("Browser test leave updated");
        await user.getByRole("button", { name: "Save changes" }).click();
        await user.getByText("Browser test leave updated", { exact: true }).waitFor();
    });
    await check("Reject an overlapping leave date range", async () => {
        await requestForm(user, "Leave");
        await user.getByLabel("Leave type").selectOption({ label: "Sick leave" });
        await user.getByLabel("Start date").fill("2026-12-10");
        await user.getByLabel("End date").fill("2026-12-10");
        await user.getByLabel("Reason").fill("Browser test overlap");
        await user.getByRole("button", { name: "Submit request" }).click();
        await alert(user, "Those dates overlap an existing pending or approved leave request.");
    });
    await check("Submit overtime after validating minute boundaries", async () => {
        await requestForm(user, "Overtime");
        await user.getByLabel("Date", { exact: true }).fill("2026-12-14");
        await user.getByLabel("Duration in minutes").fill("721");
        await user.getByLabel("Reason").fill("Browser test overtime");
        await user.locator("main form").evaluate(form => { form.noValidate = true; });
        await user.getByRole("button", { name: "Submit request" }).click();
        await user.getByText("Enter between 1 and 720 minutes.").waitFor();
        await user.getByLabel("Duration in minutes").fill("90");
        await user.getByRole("button", { name: "Submit request" }).click();
        await heading(user, "Overtime request");
        overtimeUrl = user.url();
    });
    await check("Submit and edit undertime with a stored departure time", async () => {
        await requestForm(user, "Undertime");
        await user.getByLabel("Date", { exact: true }).fill("2026-12-15");
        await user.getByLabel("Requested departure time").fill("15:30");
        await user.getByLabel("Reason").fill("Browser test undertime");
        await user.getByRole("button", { name: "Submit request" }).click();
        await heading(user, "Undertime request");
        undertimeUrl = user.url();
        await user.getByText("3:30 PM", { exact: true }).waitFor();
        await user.getByRole("link", { name: "Edit request" }).click();
        assert.equal(await user.getByLabel("Requested departure time").inputValue(), "15:30");
    });
    await check("Withdraw a pending request and protect the action with antiforgery", async () => {
        await user.goto(undertimeUrl);
        assert.equal((await user.request.post("/Requests/Delete", {
            form: { kind: "Undertime", id: new URL(undertimeUrl).pathname.split("/").at(-1) }
        })).status(), 400);
        user.once("dialog", dialog => dialog.accept());
        await user.getByRole("button", { name: "Withdraw request" }).click();
        await user.getByRole("status").filter({ hasText: "Request withdrawn." }).waitFor();
        assert.equal((await user.goto(undertimeUrl)).status(), 404);
    });
    await check("Manager opens queue and filters it by status", async () => {
        await login(reviewer, "manager@leavedesk.test", "123");
        await heading(reviewer, "Overview");
        await reviewer.getByRole("link", { name: "Approval queue" }).click();
        await heading(reviewer, "Approval queue");
        await reviewer.getByRole("link", { name: "Pending", exact: true }).click();
        await reviewer.waitForURL(/status=Pending/);
        assert.equal(await reviewer.locator("#request-results .pill.approved").count(), 0);
        await screenshot(reviewer, "03-manager-queue");
    });
    await check("Approval deducts leave once and records the reviewer", async () => {
        await reviewRequest(reviewer, leaveUrl);
        await reviewer.getByLabel("Manager note", { exact: false }).fill("Coverage confirmed in browser test.");
        const form = reviewer.locator("main form");
        const values = await form.locator("input[type=hidden]").evaluateAll(inputs =>
            Object.fromEntries(inputs.map(input => [input.name, input.value])));
        values.decision = "approve";
        await reviewer.getByRole("button", { name: "Approve", exact: true }).click();
        await reviewer.getByRole("status").filter({ hasText: "Request approved." }).waitFor();
        assert.equal((await reviewer.request.post("/Requests/Decide", { form: values })).status(), 200);
        await user.goto(leaveUrl);
        await user.getByText("Approved", { exact: true }).waitFor();
        await user.getByText("Coverage confirmed in browser test.").waitFor();
        await user.getByText(/Mira Santos · /).waitFor();
        await user.goto("/");
        assert.match(await user.locator(".balance").filter({ hasText: "Vacation leave" }).innerText(), /6 days/);
    });
    await check("Insufficient leave stock blocks approval", async () => {
        await requestForm(user, "Leave");
        await user.getByLabel("Leave type").selectOption({ label: "Vacation leave" });
        await user.getByLabel("Start date").fill("2027-01-04");
        await user.getByLabel("End date").fill("2027-01-13");
        await user.getByLabel("Reason").fill("Browser test over quota");
        await user.getByRole("button", { name: "Submit request" }).click();
        await heading(user, "Leave request");
        overQuotaUrl = user.url();
        await reviewRequest(reviewer, overQuotaUrl);
        await reviewer.getByRole("button", { name: "Approve", exact: true }).click();
        await alert(reviewer, "available leave balance");
        await user.goto(overQuotaUrl);
        await user.getByText("Pending", { exact: true }).waitFor();
        await user.goto("/");
        assert.match(await user.locator(".balance").filter({ hasText: "Vacation leave" }).innerText(), /6 days/);
    });
    await check("Manager rejects overtime and approves the seeded undertime", async () => {
        await reviewRequest(reviewer, overtimeUrl);
        await reviewer.getByRole("button", { name: "Reject", exact: true }).click();
        await reviewer.getByRole("status").filter({ hasText: "Request rejected." }).waitFor();
        await user.goto(overtimeUrl);
        await user.getByText("Rejected", { exact: true }).waitFor();

        await reviewer.goto("/Requests/Details/1?kind=Undertime&review=true");
        await reviewer.getByRole("button", { name: "Approve", exact: true }).click();
        await reviewer.getByRole("status").filter({ hasText: "Request approved." }).waitFor();
    });
    await check("Manager creates, edits, and deletes department and leave type records", async () => {
        await reviewer.goto("/Directory/Department");
        await reviewer.getByLabel("Department name").fill("Browser QA");
        await reviewer.getByRole("button", { name: "Save department" }).click();
        await reviewer.getByRole("link", { name: "Edit Browser QA" }).click();
        await reviewer.getByLabel("Department name").fill("QA Operations");
        await reviewer.getByRole("button", { name: "Save department" }).click();
        await reviewer.getByRole("link", { name: "Edit QA Operations" }).waitFor();
        reviewer.once("dialog", dialog => dialog.accept());
        await reviewer.getByRole("button", { name: "Delete QA Operations" }).click();
        await reviewer.getByText("Record deleted.", { exact: true }).waitFor();

        await reviewer.goto("/Directory/LeaveType");
        await reviewer.getByLabel("Leave type name").fill("Study leave");
        await reviewer.getByLabel("Default days").fill("2");
        await reviewer.getByRole("button", { name: "Save leave type" }).click();
        await reviewer.getByRole("link", { name: "Edit Study leave" }).click();
        await reviewer.getByLabel("Default days").fill("3");
        await reviewer.getByRole("button", { name: "Save leave type" }).click();
        await reviewer.getByText("3 default days", { exact: true }).waitFor();
        await user.goto("/");
        assert.match(await user.locator(".balance").filter({ hasText: "Study leave" }).innerText(), /2 days/);
        reviewer.once("dialog", dialog => dialog.accept());
        await reviewer.getByRole("button", { name: "Delete Study leave" }).click();
        await reviewer.getByText("Record deleted.", { exact: true }).waitFor();

        reviewer.once("dialog", dialog => dialog.accept());
        await reviewer.getByRole("button", { name: "Delete Operations", exact: true }).click();
        await alert(reviewer, "cannot be deleted");
    });
    await check("Create, edit, archive, and reactivate an employee profile", async () => {
        await reviewer.goto("/Directory/Employee");
        await reviewer.getByLabel("Full name").fill("Sam Example");
        await reviewer.getByLabel("Work email").fill("sam@leavedesk.test");
        await reviewer.getByLabel("Job title").fill("QA Associate");
        await reviewer.getByLabel("Department").selectOption({ label: "Operations" });
        await reviewer.getByLabel("Hire date").fill("2026-11-03");
        await reviewer.getByLabel("Initial password").fill("FixturePass!26");
        await reviewer.getByRole("button", { name: "Save employee" }).click();
        await reviewer.getByRole("link", { name: "Edit Sam Example" }).click();
        await reviewer.getByLabel("Job title").fill("QA Specialist");
        await reviewer.getByRole("button", { name: "Save employee" }).click();
        const row = reviewer.getByRole("row").filter({ hasText: "Sam Example" });
        await row.getByText(/QA Specialist/).waitFor();

        const added = await browser.newPage({ baseURL });
        await login(added, "sam@leavedesk.test", "FixturePass!26");
        await heading(added, "Overview");
        await row.getByRole("link", { name: "Edit Sam Example" }).click();
        reviewer.once("dialog", dialog => dialog.accept());
        await reviewer.getByRole("button", { name: "Archive employee" }).click();
        await row.getByText("Archived", { exact: true }).waitFor();
        await added.goto("/");
        await heading(added, "Sign in");
        await login(added, "sam@leavedesk.test", "FixturePass!26");
        await alert(added, "The email or password is incorrect.");
        await row.getByRole("link", { name: "Edit Sam Example" }).click();
        await reviewer.getByRole("button", { name: "Reactivate employee" }).click();
        await row.getByText("Active", { exact: true }).waitFor();
        await login(added, "sam@leavedesk.test", "FixturePass!26");
        await heading(added, "Overview");
        await added.close();
    });
    await check("Mobile form stays within the viewport and signs out", async () => {
        await user.setViewportSize({ width: 390, height: 844 });
        await requestForm(user, "Leave");
        assert.equal(await user.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true);
        await user.getByRole("button", { name: "Sign out" }).click();
        await heading(user, "Sign in");
        assert.equal(await user.evaluate(() => document.documentElement.scrollWidth <= innerWidth), true);
        await screenshot(user, "04-mobile-sign-in");
    });
} finally {
    await browser.close();
}
