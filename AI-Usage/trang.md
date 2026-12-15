# AI Usage Evidence — Huyền Trang (Frontend / Integration)

> Recorded immediately after each AI session. Never paste passwords, tokens, API keys, connection strings, or personal data into prompts or into this file. Prompts originally written in Vietnamese have been translated into English for course submission consistency.

## 1. AI Tools Used

| Tool | Model | Purpose | Period |
| --- | --- | --- | --- |
| Claude Code (desktop application) | Claude Opus 5.5 | Summarizing tasks, planning AI-usage evidence, building React + TypeScript frontend screens, integrating APIs, and refining UI/UX | Since 10/12/2026 |

## 2. Prompt Log

<!--
Template for each entry:

### P-XX — <date> — <screen / issue>
- **Tool:**
- **Prompt (translated from Vietnamese):**
  > ...
- **Follow-up prompts (if any — short follow-ups grouped here):**
  > ...
- **Context provided to AI:**
- **Output summary:**
- **Evaluation:** Used as-is / Modified before use / Rejected — reason:
- **Verification:**
- **Commit/PR:**
-->

### P-01 — 10/12/2026 — Personal Task Summary
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > I am Trang; please summarize my assigned tasks for me.
- **Context provided to AI:** AI read repository files directly: `SSI-03_Project_Brief.md`, `docs/implementation-order.md`, `frontend/README.md`, `docs/api-contract.md`.
- **Output summary:** Listed Trang's responsibilities (frontend/integration, Cloudflare Pages deployment), 08–20/12 schedule, milestones, and required screens. AI also flagged that `frontend/` had no source code yet, the frontend framework was not yet finalized, 08–09/12 tasks were behind schedule, and the API contract needed Trang's review.
- **Evaluation:** The summary helped me clearly grasp the frontend and API integration deliverables assigned to me.
- **Verification:** I cross-checked all frontend tasks in the summary against the project documentation.
- **Commit/PR:** None (lookup only).

### P-02 — 10/12/2026 — Designing the AI Usage Evidence Structure
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Since I need to document my AI usage myself, what sections should I include?
- **Follow-up prompt:**
  > Go ahead and create it.
- **Context provided to AI:** `AI-Usage/README.md`, Section 9 of `SSI-03_Project_Brief.md`.
- **Output summary:** Proposed 7 sections (tools, prompt log, output evaluation, verification, modified/rejected cases, timeline/contributions, reflection) matching the course `AI-Usage` requirements. After the follow-up prompt, AI created `AI-Usage/trang.md` (this file) using that structure. Per Trang's feedback, AI grouped short follow-up prompts into the parent entry rather than splitting them out.
- **Evaluation:** The log template is easy to maintain. I asked to group short follow-up prompts into the same entry so each conversation flow is easy to follow.
- **Verification:** I opened the file, confirmed Claude grouped short follow-ups as requested, and checked all template sections against the submission checklist.
- **Commit/PR:** `d643abb` (added Trang's initial AI usage log template).

### P-03 — 11/12/2026 — Project Summary
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Read the README and markdown files and summarize the project for me.
- **Context provided to AI:** AI read all `.md` files in the repository (README, project brief, `docs/`, folder READMEs).
- **Output summary:** Summarized tech stack, 5 roles, purchase request status workflow, XML/XSD and dashboard requirements, task allocation, current code status (backend only had JWT login; frontend had no code yet), and open decisions.
- **Evaluation:** The summary helped me understand the purchasing workflow, five roles, and current frontend state at that point.
- **Verification:** I reviewed issue #7 to cross-check frontend deliverables within the scope of `FE-01`.
- **Commit/PR:** None (lookup only).

### P-04 — 11/12/2026 — Issue #7: Frontend Scaffold, Login, and Role-Based Navigation
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Set up a frontend scaffold that runs locally on my machine.
- **Context provided to AI:** Screenshot of issue #7 `[FE-01]` and the login API contract. Claude read the backend code directly. Trang chose React + Vite + TypeScript for the initial implementation. Claude attempted installing .NET 10 via Homebrew, then used Microsoft's install script to set up the SDK and run the existing backend. The framework choice awaited group confirmation.
- **Output summary:** Scaffolded `frontend/` with React + TypeScript + Vite: login page connected to the API, session persistence, separate route areas and navigation menus per role, and a 403 page when navigating to another role's area.
- **Evaluation:** Claude implemented the login flow right away even though I only asked for the initial scaffold. After testing it myself, I kept the login and role navigation because all five roles routed cleanly to their respective areas, and I requested UI refinements in P-05.
- **Verification:** I opened the frontend in the browser and signed in sequentially with all 5 demo accounts. Each account entered its proper area with the corresponding role menu. Entering a wrong password displayed an error message. Opening `/requester` as Approver displayed the `403` page. Reloading the page preserved the session. After signing out, opening a protected route redirected back to the login screen.
- **Commit/PR:** `be9c361` on branch `feat/issue-7-frontend-login`, PR #25 (combined with P-05 UI updates).

### P-05 — 11/12/2026 — Issue #7: UI Refinements (English Labels, Menu Icons, Background Colors)
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Switch all UI text to English because this is for the English-taught SSI course. In the header title, remove SSI-03 and keep only the project title. Remove the word "Demo" from the role display names.
- **Follow-up prompts:**
  > The UI looks a bit plain. Role names like Approver should be bold. The menu should include icons so users can navigate more easily.

  > The sidebar menu should have a slightly different background color.

  > The top header bar should match the menu color too, though the color you just picked is a bit too dark against the text.
- **Context provided to AI:** Screenshots of the top header ("SSI-03 · Mua sắm văn phòng phẩm", "Demo Approver") and Approver area (top bar and left sidebar).
- **Output summary:** Switched the entire UI to English, updated the header title, removed "Demo", added menu icons, bolded role names, and adjusted the sidebar and header background colors per feedback.
- **Evaluation:** I kept the changes because the refined UI matched my expectations.
- **Verification:** I reopened the login page and Approver workspace and verified that all text was in English, menu icons were clear, and the header bar matched the sidebar background color.
- **Commit/PR:** `be9c361` on branch `feat/issue-7-frontend-login`, PR #25 (combined with P-04 scaffold).

### P-06 — 12/12/2026 — Issue #8: Requester's My Requests Page
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Let's work on FE-02 now. First, build the My Requests list page for Requester, keeping the UI in English like FE-01.
- **Follow-up prompts:**
  > Requester only submits purchasing needs to Approver, while Procurement handles pricing/quotations. So the Status filter only needs Draft, Submitted, Returned – Need change, and Approved.

  > Right, keep Rejected as well.
- **Context provided to AI:** Screenshot of issue #8 `[FE-02]`; repository `docs/api-contract.md` and Nam Anh's request API (`GET /api/requests`).
- **Output summary:** Built the "My Requests" page with a request table, status filter, and pagination. Per Trang's feedback, restricted the status filter strictly to need-approval statuses.
- **Evaluation:** The My Requests page showed the required columns (reason, status, last updated). I asked to trim the filter to the five statuses relevant to Requester's need-approval workflow.
- **Verification:** I signed in as Requester, opened My Requests, and tested selecting all 5 statuses in the filter dropdown to verify list filtering.
- **Commit/PR:** `08679b2` on branch `feat/issue-8-request-ui`, PR #27.

### P-07 — 12/12/2026 — Issue #8: New Request Form
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Now build the New Request form for Requester. It should include purchase reason, item name, and quantity, connected to the API so clicking Save Draft saves a draft.
- **Follow-up prompt:**
  > The create request form should also have a Submit button if the user wants to submit right away, with a confirmation dialog asking if they are sure before submitting.
- **Context provided to AI:** My Requests page from P-06; `docs/api-contract.md` and Nam Anh's backend endpoints (`POST /api/requests`, `POST /api/requests/{id}/lines`).
- **Output summary:** Built the "New Request" form (reason, item name, quantity) with client validation and a "Save Draft" button connected to the API. Per Trang's feedback, added a direct "Submit" button with a confirmation dialog.
- **Evaluation:** I kept Save Draft so users can save and continue editing later, and requested adding Submit with a confirmation prompt so users can submit immediately without accidental submission.
- **Verification:** Claude reported testing an empty form, zero quantity, and saving a two-item draft while checking API responses. My Requests screenshot confirmed the toast `"Request submitted for approval."` and `Submitted` status.
- **Commit/PR:** `7dc75a9` on branch `feat/issue-8-request-ui`, PR #27.

### P-08 — 12/12/2026 — Issue #8: Simplifying My Requests Table & Building Request Detail Page
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Simplify the My Requests table to 3 columns: Request, Status, and Last updated. Show at most 2 lines of the purchase reason in the Request column. Clicking a row should open a detail page with full information.
- **Context provided to AI:** List page (P-06) and creation form (P-07); Nam Anh's `GET /api/requests/{id}` and `GET /api/requests/{id}/history` APIs.
- **Output summary:** Simplified My Requests to 3 columns with 2-line truncation on the reason; clicking any row navigates to a detail page displaying full reason, item lines, processing history, and Approver notes.
- **Evaluation:** Narrowing the table to Request, Status, and Last updated made it much easier to scan, while opening the row provides complete item quantities and history.
- **Verification:** Claude reported verifying in the browser that long reasons truncate cleanly to two lines and clicking opens the right detail page, including Approver comments and audit history on a returned request.
- **Commit/PR:** `7dc75a9` on branch `feat/issue-8-request-ui`, PR #27.

### P-09 — 12/12/2026 — Issue #8: Status-Specific Actions on Request Detail Page
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > On the request detail page, actions must depend on status. For Draft, allow going to the edit form to continue editing, submit, or cancel/delete the draft. For Submitted, read-only while waiting for approval. For Returned, let the user edit and resubmit to Approver. For Approved, read-only with order/request progress. For Rejected, read-only.
- **Follow-up prompts:**
  > Why are there no requests in Returned status for me to test?

  > Next to the Continue editing button, add a Delete button right beside it.
- **Context provided to AI:** Detail page (P-08) and creation form (P-07); Nam Anh's update/delete endpoints for requests and lines.
- **Output summary:** Added status-aware action panels on the detail page: Draft shows Continue editing and Delete draft buttons (Delete added per Trang's feedback); Returned opens the edit/resubmit form; Submitted and Rejected are read-only; Approved displays progress.
- **Evaluation:** Displaying status-specific actions makes it clear to the Requester what can be done next. Placing Delete right beside Continue editing enables quick draft removal from the detail page.
- **Verification:** I signed in as Requester and manually tested the detail page across all five statuses: editing, submitting, and deleting a Draft; editing and resubmitting a Returned request; verifying read-only views on Submitted and Rejected; and checking progress display on Approved.
- **Commit/PR:** `7dc75a9` on branch `feat/issue-8-request-ui`, PR #27.

### P-10 — 12/12/2026 — Issue #8: Approver's Need Approval Queue
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Now let's build the Need Approval Queue for Approver.
- **Follow-up prompt:**
  > Why does this status filter separate Need approved and Quotation approved when the sidebar menu already separates the two queues?
- **Context provided to AI:** Completed Requester pages (P-06 to P-09); Nam Anh's approve, return, and reject APIs.
- **Output summary:** Built "Need Approval Queue" listing pending requests (with filter options to review past decisions) and the review screen with Approve, Return, and Reject buttons, all guarded by confirmation dialogs; Return and Reject require a reason; Approver cannot decide on self-created requests. Per Trang's feedback, removed quotation statuses from the filter since the menu already separated queues.
- **Evaluation:** I kept the queue and review page because all three actions (Approve, Return, Reject) worked properly when I tested them. Mandatory reasons help Requesters understand decisions and know what to revise on Returned requests.
- **Verification:** I manually tested the end-to-end Requester -> Approver flow in the browser: submitted requests appeared in the queue with accurate details; Approve, Return, and Reject worked on separate requests with mandatory reason validation for Return/Reject; decided requests left the pending queue and updated Requester's status, reason, and history; resubmitting a returned request returned it to the queue; Approver was blocked from deciding on own requests.
- **Commit/PR:** `5658102` on branch `feat/issue-8-request-ui`, PR #27.

### P-11 — 13/12/2026 — Issue #8: Approver's Quotation Approval Queue (Later Dropped)
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Now build the Quotation Approval Queue for Approver.
- **Follow-up prompts:**
  > Only Procurement Officer can submit quotations.
  > Why does the "Requested by" column still display the requester?
- **Context provided to AI:** Need Approval Queue (P-10); Nam Anh's quotation, financial-check, and quotation-approval APIs.
- **Output summary:** Built a "Quotation Approval Queue" for Approver showing quotation progress and comparison table. Per Trang's feedback, filtered to requests submitted by Procurement and renamed "Requested by" to "Quotations from" to show the Procurement Officer.
- **Evaluation:** I wanted Approver to see quotation sets only after Procurement actively submitted them, and changed the column header to distinguish the original requester from the quotation submitter.
- **Verification:** I inspected the queue and caught that "Requested by" still showed the requester; the dedicated submit-quotations API was still pending at that moment.
- **Commit/PR:** Not committed; removed following the team decision that Approver reviews needs only while Finance Officer approves quotations against monthly budget.

### P-12 — 13/12/2026 — Issue #9: Procurement Officer's Approved Requests List
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Temporarily skip Approver's quotation queue. Now let's work on Procurement Officer's side first. Build the list of need-approved requests so Procurement can pick one and begin entering quotations. Build the list page only for now.
- **Follow-up prompts:**
  > Rename the heading "Quotations" to "Approved Requests", rename the "Need quotations" status to "Quotation progress", and drop the "Need approved" column for readability.
  > Add an "All" option to the filter.
  > Rename the filter to `Quotation progress` with `All`, `Not started`, `In progress`, and `Ready to compare`. On each row, show `1 quotation` or `2 quotations` instead of `2 of 2–3`.
- **Context provided to AI:** Screenshot of issue #9 (`FE-03`); existing Requester/Approver list pages; Nam Anh's request and quotation list APIs.
- **Output summary:** Built Procurement's "Approved Requests" page listing need-approved requests with quotation counts and status badges; clicking a row opens quotation entry. Refined heading, removed the extra timestamp column, added the `Quotation progress` filter (`All`, `Not started`, `In progress`, `Ready to compare`), and formatted counts as `"1 quotation"` / `"2 quotations"`.
- **Evaluation:** Renaming to Approved Requests and removing the timestamp column made the table cleaner, and writing `"2 quotations"` is clearer than `"2 of 2–3"`.
- **Verification:** I opened Approved Requests and confirmed the updated title and removed column. Reviewing the screenshot revealed `"1 of 2–3"` labels still present, which I asked Claude to update.
- **Commit/PR:** `c0beaa3` on branch `feat/issue-9-quotation-ui`.

### P-13 — 13/12/2026 — Issue #9: Entering and Comparing Quotations (Procurement Officer)
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > I want the quotation workflow to work as follows:
  > 1. Procurement Officer opens Approved Requests, picks a need-approved request, and enters/saves 2–3 quotations for it.
  > 2. Once enough quotations exist, PO opens Compare Quotations to compare supplier, subtotal, tax, shipping, total, and lead time. If the API supports explicit submission, show a "Send for Approval" button; otherwise show "Waiting for quotation approval".
  > 3. Approver reviews and approves one quotation.
  > 4. Only after approval does PO create a Purchase Order from the chosen quotation.
  > Reuse existing requests throughout. Build Procurement's side up through entry and comparison first.
- **Follow-up prompts (with two-column mockup):**
  > Split the Enter Quotations screen into two columns so PO can enter prices while viewing the approved request: left column shows purchase reason, requester, approved items/quantities, and saved quotations; right column has supplier dropdown, valid-until date, lead time, per-line unit prices, tax, shipping, and live grand total preview before clicking Save Quotation.
- **Follow-up prompts:**
  > I want PO to explicitly submit after comparing. Add a "Send for Quotation Approval" button at the bottom of Compare Quotations enabled only when 2–3 quotations exist.
  > Our team decided Approver only approves needs—remove Approver's Quotation Approval Queue. When PO submits quotations, send them to Finance Officer to check against monthly budget and approve. After Finance approves, PO creates the order.
  > Keep Compare Quotations as the comparison view and add a dedicated "Send to Finance for Approval" button there. Build the button UI now while Nam Anh finishes the backend endpoint.
- **Context provided to AI:** Approved Requests page (P-12); Nam Anh's supplier and quotation APIs.
- **Output summary:** Built the two-column Enter Quotations page (request + saved quotes on left; live-total entry form on right) and Compare Quotations page comparing subtotal, tax, shipping, total, and delivery lead time. Removed Approver's Quotation Approval Queue per team decision and placed the confirmation-guarded "Send to Finance for Approval" button at the bottom of Compare Quotations ready to wire up to backend.
- **Evaluation:** The two-column layout lets Procurement cross-check approved quantities while typing unit prices. Explicit submission gives Procurement control to compare before sending to Finance.
- **Verification:** I inspected Compare Quotations with two saved quotations, confirming lead times, lowest-total badge, and fastest-delivery badge. I also noticed right-side columns clipping on narrow screens and noted waiting for the backend submit endpoint.
- **Commit/PR:** `c0beaa3` on branch `feat/issue-9-quotation-ui`.

### P-14 — 13/12/2026 — Issue #9: Wiring the "Send to Finance for Approval" Endpoint
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Nam Anh finished the backend — wire up the send button now.
- **Context provided to AI:** `main` branch with Nam Anh's new `POST /api/requests/{id}/quotations/submit`, `QuotationSubmitted` status, and Finance return/approve endpoints; button from P-13.
- **Output summary:** Merged `main`, connected the button to the live submit API, and added the new states. After submission, the page displays `"Sent to finance"` with actor/timestamp and locks adding/deleting quotes. If Finance returns the quotations, the page shows `"Returned by finance"` with reason and unlocks revisions/resubmission. Submission is disabled if any quotation is expired. Updated Approved Requests filters and badges (`Sent to finance`, `Returned by finance`, `Quotation approved`).
- **Evaluation:** Separating comparison from explicit submission lets Procurement double-check quotes first, while locking edits post-submission preserves integrity during Finance review.
- **Verification:** I signed in as Procurement Officer and tested submitting a quotation set from Compare Quotations.
- **Commit/PR:** `0033e19` on branch `feat/issue-9-quotation-ui`.

### P-15 — 13/12/2026 — Issue #9: Finance Officer's Quotation Review Screen
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Build the Finance Officer quotation review detail screen. Clicking a request in the queue should let FO compare quotations, totals, and remaining monthly budget, then select one and click Approve Quotation. Use real APIs if available; otherwise use sample data for display and keep the button appropriate. Build the detail screen only in this turn.
- **Context provided to AI:** Nam Anh's `financial-check` and `approve` endpoints for Finance; shared comparison table component.
- **Output summary:** Built Review Quotations at `/finance/quote-queue/:id`: request info and submitter, Budget Check card (remaining monthly budget, selected quote, remaining after approval), quotation table sorted lowest-first with radio selection and `"Over budget"` indicator. Approve Quotation opens a confirmation dialog and calls `financial-check` followed by `approve`. Since a read-budget endpoint did not exist yet, the budget number displayed a `"Sample data"` badge while real approval validation ran on the server.
- **Evaluation:** Placing quotations alongside budget figures lets Finance verify affordability before deciding. Clearly marking sample data reminded us to connect the live budget endpoint once available.
- **Verification:** I signed in as Finance Officer, opened quotation review, and tested approval. Codex verified in code that the sample budget indicator was explicitly labeled.
- **Commit/PR:** `18875c5` on branch `feat/issue-9-quotation-ui`.

### P-16 — 13/12/2026 — Issue #9: Finance Officer's Quotation Approval Queue
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > (with screenshot of empty Quotation Approval Queue) Why is there nothing when I open this?
  > Go ahead and build the queue page for Finance.
- **Context provided to AI:** Review Quotations page (P-15); filtered request, quotation, and history APIs.
- **Output summary:** Explained the menu item was still a placeholder from the previous turn, then built Quotation Approval Queue at `/finance/quote-queue` listing submitted quotation sets (requester, quote count, lowest/approved total, submitter, timestamp) with Status filter (`Waiting for approval` default, `Approved`, `All`). Clicking a row opens Review Quotations.
- **Evaluation:** Completed the missing entry point from the menu. Defaulting to `Waiting for approval` highlights actionable items while still allowing lookup of approved sets.
- **Verification:** I opened the queue as Finance Officer and verified that a request just submitted by Procurement appeared and opened its review screen properly.
- **Commit/PR:** `18875c5` on branch `feat/issue-9-quotation-ui`.

### P-17 — 13/12/2026 — Issue #9: Procurement Officer's Create Purchase Order Screen
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Build the Create Purchase Order screen for Procurement Officer. Allow access only after FO approves a quotation. Pre-fill supplier, items, quantities, and totals from the approved quotation and save via API when clicking Create Purchase Order.
- **Context provided to AI:** Nam Anh's order API (`POST`/`GET /api/requests/{id}/order`); Finance-approved quotation.
- **Output summary:** Built Create Purchase Order (initially at `/procurement/quotations/:id/order`) accessible from the `"Quotation approved"` banner. Before approval, it shows `"Waiting for finance approval"` with no button. After approval, it pre-fills items, quantities, supplier, lead time, approver, and totals (subtotal, tax, shipping), saving via API after confirmation. Added `"Order created"` badge/filter to Approved Requests.
- **Evaluation:** Pre-filling directly from the Finance-approved quotation eliminates manual re-entry errors when issuing a PO.
- **Verification:** I opened a Finance-approved request and confirmed the approved quotation details and Create Purchase Order button appeared properly.
- **Commit/PR:** `18875c5` on branch `feat/issue-9-quotation-ui`.

### P-18 — 13/12/2026 — Issue #9: Purchase Orders List and Shared PO Creation Form
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Update two Procurement Officer screens:
  > 1. On a Finance-approved quotation page, hide the Add Supplier Quotation panel and Compare Quotations button. Keep Saved Quotations read-only with an Approved badge and make Create Purchase Order the primary action.
  > 2. On the Purchase Orders page, add a New Purchase Order button letting PO pick a Finance-approved request that does not yet have an order, then open the same Create Purchase Order form pre-filled with supplier, items, quantities, and per-line unit prices.
  > Both paths must share one form and API, open the created order detail on success, persist across reloads, and exclude requests that already have a PO.
- **Context provided to AI:** Create Purchase Order screen (P-17); order API (`POST`/`GET /api/requests/{id}/order`) and quotation XML export API (`QA-03`).
- **Output summary:** Locked approved quotation pages to read-only Saved Quotations with `"Approved"` badge and primary Create Purchase Order button (switching to View purchase order once created). Built the Purchase Orders list and New Purchase Order flow sharing `/procurement/orders/new`, reading per-line unit prices from the `export-xml` endpoint (since the JSON quote summary only returned totals), and navigating to `/procurement/orders/:id` on creation.
- **Evaluation:** Sharing one form across both entry points keeps the workflow consistent and prevents duplicate PO creation by filtering out already-ordered requests.
- **Verification:** I created orders successfully from both entry points (approved quotation page and Purchase Orders menu) and verified all created POs persisted after reloading the page.
- **Commit/PR:** `18875c5` on branch `feat/issue-9-quotation-ui`.

### P-19 — 14/12/2026 — Issue #9: Back/Cancel Navigation and Items Table Styling on Create PO
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > 1. Adjust the Create Purchase Order screen so Back and Cancel return to whichever page opened the form (back to the request if opened from a request, or back to the Purchase Orders list if opened from the menu). Successful creation still opens the order detail page.
  > 2. The Items section on Create PO has a double border box. Keep the Items title and table but remove the inner rounded box border while keeping all columns and data intact.
- **Follow-up prompts (with screenshots):**
  > Since clicking New Purchase Order already shows the picker of approved requests without orders, once one is selected we don't need a "Choose another request" link — clicking Back returns to that picker.
  > Just label the link "Back".
  > (with screenshot) It still looks like two nested boxes around Items — I just want the table directly inside the outer card.
- **Context provided to AI:** Shared Create Purchase Order form (P-18).
- **Output summary:** Tracked entry source via URL (`from=request`), simplified the return link to `"Back"` pointing to the right parent screen, removed `"Choose another request"`, placed `"Cancel"` beside `"Create Purchase Order"`, and made the Items table flush inside the card directly below the heading without an inner box frame.
- **Evaluation:** Making Back/Cancel context-aware, removing the redundant link, and eliminating double borders made the form much cleaner.
- **Verification:** I caught that Back returned to Purchase Orders when opened from a request and sent screenshots for the double border; after fixes, I tested Back and Cancel from both entry points and confirmed both routed correctly.
- **Commit/PR:** `18875c5` on branch `feat/issue-9-quotation-ui`.

### P-20 — 14/12/2026 — Issue #9: Footer Layout of Create Purchase Order
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Clean up the bottom section of Create Purchase Order: remove excess vertical whitespace and place the reminder note right above Cancel and Create Purchase Order.
- **Follow-up prompts:**
  > Actually, move that reminder note into the confirmation dialog when clicking Create Purchase Order rather than displaying it inline on the page.
  > (with screenshot of `"View the request's quotations"` link on PO detail) Turn that link into a styled button.
- **Context provided to AI:** Shared Create Purchase Order form (P-18, P-19).
- **Output summary:** Fixed stretched vertical layout in the bottom card, then moved the confirmation reminder directly into the Create Purchase Order confirmation modal so the page footer displays only the two action buttons. Converted `"View the request's quotations"` on the PO detail page into a secondary button with an icon.
- **Evaluation:** Moving the warning into the confirmation modal ensures users read it right before confirming order creation.
- **Verification:** I clicked Create Purchase Order and verified the reminder appeared inside the modal; clicking Cancel closed it without creating an order. Clicking the quotation lookup button on PO detail opened the approved quotation view properly.
- **Commit/PR:** `18875c5` on branch `feat/issue-9-quotation-ui`.

### P-21 — 14/12/2026 — Return and Reject Quotation Actions for Finance
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Build the Return and Reject quotation buttons for Finance Officer.
- **Follow-up prompts:**
  > Wait—if Finance rejects or returns a quotation, can neither PO nor Finance view that request anymore?
  > Nam Anh updated the backend—please re-check.
  > (with screenshot of Quotation Approval Queue Status filter) This queue should also be able to show quotations returned to procurement.
- **Context provided to AI:** Finance Review Quotations screen (P-15); Nam Anh's `POST /api/requests/{id}/quotations/return` and `/reject` APIs (requiring a reason).
- **Output summary:** Added Reject and Return to procurement buttons beside Approve Quotation (usable without selecting a quote) with mandatory reason dialogs (up to 1000 chars). After Nam Anh's backend PR #32, verified both PO and Finance could view Finance-rejected requests with reason, added Rejected filter/badge/banner, and—with Trang's explicit approval since backend is Nam Anh's area—updated backend read visibility so Finance can also view `QuotationReturned` requests read-only, updated `OrderFlowTests` and `docs/api-contract.md`, and added `"Returned to procurement"` filter/badge (29 backend tests passed).
- **Evaluation:** Adding Return and Reject enables complete quotation decision handling directly in the review screen, and keeping returned/rejected sets filterable in the queue preserves audit visibility for Finance.
- **Verification:** I manually tested both Return and Reject as Finance Officer, then signed in as both Finance Officer and Procurement Officer to confirm both roles could view the recorded reason. Claude also reported 29 passing backend tests.
- **Commit/PR:** `e150c11`

### P-22 — 14/12/2026 — Product Categories for Requester and Category-Filtered Suppliers for PO
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > 1. Requester workflow: Add product categories (such as stationery, furniture, computer peripherals, etc.) with sample items plus an "Other" option for free-text items.
  > 2. Procurement workflow: Link suppliers to product categories (at least 3 suppliers per category) so PO selects suppliers matching the request's category.
- **Follow-up prompts:**
  > Finalize both frontend and backend with this clean rule:
  > - Each purchase request selects exactly one Category and can include multiple items with individual quantities.
  > - When selecting a specific category, the Item dropdown lists catalog items for that category plus "Other" (allowing free-text entry while keeping the request in that category).
  > - When selecting "Other" as the Category, every line immediately displays a free-text item name input and quantity.
  > - Every supplier belongs to exactly one category, with 3–5 sample suppliers per category (including Other).
  > - After need approval, PO's Supplier dropdown only lists suppliers matching the request's category.
  > Backend persists category on the request, validates catalog items against that category, and rejects quotations from suppliers outside that category.
- **Context provided to AI:** Requester New Request form (P-07); PO quotation form (P-13); backend `RequestLine` and `Supplier` tables.
- **Output summary:** Discussed trade-offs between multi-category vs. single-category requests and finalized single-category per request. Added backend `ProductCategories` migration (`product_categories`, `catalog_items`, 23 initial suppliers across 7 categories including `Other`), server validation blocking cross-category items/suppliers (including XML import), frontend Category/Item/`Other` UX, category-filtered PO supplier dropdown, 3 new backend tests (32 passing), and updated `docs/api-contract.md`.
- **Evaluation:** Locking one category per request while keeping `Other` available at both item and category levels keeps procurement clean without blocking ad-hoc items.
- **Verification:** I manually tested all three scenarios: multiple Stationery catalog items, custom `"Laptop stand"` via item-level `Other` under Computer Accessories, and free-text entry under category-level `Other`. I reopened drafts, approved them as Approver, and verified Procurement's supplier dropdown matched each request's category.
- **Commit/PR:** `9c5f00f`

### P-23 — 14/12/2026 — Compact Single-Row "Other" Item Input & Preserving Queue Filters on Back
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > (with screenshots of the Other item row and Need Approval Queue) Please fix two things:
  > 1. When choosing Other in the Item dropdown, render "Other:" and the custom text input cleanly on one single row instead of stacking two lines.
  > 2. In Approver's Need Approval Queue, when I select another status (e.g. All statuses), open a detail page, and click Back, preserve the selected filter instead of resetting to Waiting.
- **Follow-up prompt:**
  > (with screenshot of Finance Quotation Approval Queue) Preserve the selected status filter on Back for Finance's queue the same way.
- **Context provided to AI:** Categorized request form (P-22); Approver Need Approval Queue and Finance Quotation Approval Queue.
- **Output summary:** Compacted item-level `Other` into a single horizontal row (`Other:` + text input) and passed queue query parameters (`status`, `page`) through detail navigation so Back and post-decision redirects preserve active filters for both Approver and Finance queues.
- **Evaluation:** Single-row `Other` saves vertical space, and preserving queue filters avoids repetitive re-filtering while reviewing historical items.
- **Verification:** I verified item-level `Other` renders on one row and confirmed changing filters, opening detail pages, and clicking Back preserved active filters on both Approver and Finance queues.
- **Commit/PR:** `9c5f00f` (compact Other row), `388fc66` (filter preservation)

### P-24 — 15/12/2026 — Atomic Category Change Without Losing Existing Items
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Fix the bug where changing a request's Category can lose existing items. Save the new category and all replacement lines in one backend database transaction; if any step fails, preserve the previous category and all previously saved items so the user can retry. Verify with a simulated mid-transaction failure test.
- **Context provided to AI:** Request form (P-22) previously saved category changes via sequential calls (delete old lines -> change category -> add new lines).
- **Output summary:** Added atomic backend endpoint `PUT /api/requests/{id}/category` validating all incoming lines and committing category + replacement lines inside a single transaction. Updated the frontend form to use it on category changes, and added backend tests simulating mid-write failure, invalid lines, and stale versions—confirming previous category, items, version, and history stay intact on failure and succeed on retry.
- **Evaluation:** Atomic category updates guarantee a draft can never end up empty or corrupted if a save fails halfway through.
- **Verification:** I asked Codex to review the code and run the full test suite: all 34 backend tests passed and frontend built cleanly; the simulated mid-write failure test confirmed zero data loss and successful retry.
- **Commit/PR:** `8a6a3c1`

### P-25 — 15/12/2026 — Categorized Suppliers Screen (5 Sample Suppliers per Category)
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Build a read-only Suppliers screen grouped by product category, and expand sample data so each category has around 5 suppliers.
- **Context provided to AI:** Screenshot of Procurement's Suppliers placeholder screen; P-22 seed data had 3–5 suppliers per category.
- **Output summary:** Built the read-only `/procurement/suppliers` page rendering grouped tables (`Code`, `Name`, `Contact email`) in category order with URL-synced category filter and search (name, code, or email). Added 12 sample suppliers (synthetic `.example` emails) via migration `MoreSampleSuppliers` so every category has exactly 5 suppliers (35 total), and updated affected tests.
- **Evaluation:** _(to be filled)_
- **Verification:** _(to be filled)_
- **Commit/PR:** `d86131c`

### P-26 — 15/12/2026 — Finance Receiving & Reconciliation Screen (Multi-Batch Goods Receipt)
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Build the Receiving & Reconciliation screen for Finance Officer. Opening an order should show Ordered, Received, and Missing quantities per item, record batch deliveries via API, and display delivery batch history. Focus on receiving only in this turn.
- **Context provided to AI:** Placeholder Receiving & Reconciliation menu; existing backend endpoints `GET /api/requests/{id}/order` and `POST /api/requests/{id}/order/receipts`.
- **Output summary:** Built the receiving queue (status filter defaulting to orders awaiting delivery, received/total counts, latest batch timestamp) and order receipt page showing Ordered/Received/Missing table, validated batch quantity inputs (positive integers not exceeding remaining), fill-remaining shortcut, confirmation modal, optimistic concurrency handling (`409` reload keeping draft inputs), and newest-first delivery history.
- **Evaluation:** _(to be filled)_
- **Verification:** _(to be filled)_
- **Commit/PR:** `c3d4944`

### P-27 — 15/12/2026 — Confirm Handover on Receiving Screen
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Add Confirm Handover for Finance Officer on the order receiving detail page. Enable it only when all items have been fully received. Clicking it opens a confirmation dialog and saves via API, then displays who confirmed and when.
- **Context provided to AI:** Receiving screen from P-26; backend endpoint `POST /api/requests/{id}/order/handover` (allowed once when `Received`, optional note up to 1000 chars).
- **Output summary:** Added the Handover card: Confirm Handover button disabled with missing-item count until fully received, confirmation modal with optional note, confirmed actor/timestamp/note display, and concurrency conflict handling without overwriting prior confirmation.
- **Evaluation:** _(to be filled)_
- **Verification:** _(to be filled)_
- **Commit/PR:** `c3d4944`

### P-28 — 15/12/2026 — Finance Officer Dashboard Layout Scaffold
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Build the Finance Officer Dashboard page layout: period filter, KPI cards, summary table, and two chart containers. Check whether a dashboard API exists yet and tell me what fields it returns. No fake numbers or deploy yet.
- **Context provided to AI:** Placeholder Dashboard menu; issue #10 (`FE-04`) and #15 (`DB-04` — Kiên's aggregation API).
- **Output summary:** Verified no dashboard API existed on `main` yet (scheduled under `DB-04`), and built the complete responsive layout: URL-synced period filter (`This month`, `Last 30 days`, `This quarter`, `This year`, `Custom range` with invalid-range check), 4 KPI cards, 2 chart panels, and category summary table displaying `"—"` with an honest notice rather than fabricated data.
- **Evaluation:** _(to be filled)_
- **Verification:** _(to be filled)_
- **Commit/PR:** `c3d4944`

### P-29 — 15/12/2026 — Preparing Cloudflare Pages Deployment Configuration
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Pause Dashboard waiting for Kiên's API. Check our Cloudflare Pages frontend deployment config, tell me the exact build settings, Railway API URL variable, and verify deep links like `/finance/receipts`. Prepare config only, do not publish yet.
- **Context provided to AI:** `frontend/` (Vite, `VITE_API_BASE_URL` in `src/api/client.ts`, `.env.example`), CORS in `Program.cs`, `docs/railway-deploy-checklist.md`.
- **Output summary:** Verified `VITE_API_BASE_URL` build-time injection and exact `Cors__AllowedOrigins__*` enforcement, pinned Node 22 via `frontend/.node-version`, wrote `docs/cloudflare-pages-deploy.md`, updated `frontend/README.md`, and verified production bundle + SPA deep-link routing (`/finance/receipts`, order receipt detail, `/procurement/suppliers`, and app 404 for unknown paths).
- **Evaluation:** _(to be filled)_
- **Verification:** _(to be filled)_
- **Commit/PR:** `7aac571`

### P-30 — 15/12/2026 — Administrator User Accounts Screen
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Build the Users page in the Admin menu showing username, display name, role, and account status. Allow Admin to create accounts, edit details, change roles, and lock/unlock accounts using available APIs (report any missing APIs). Keep English UI.
- **Context provided to AI:** Newly merged `/api/admin/users` API (PR #40): list, create, update display name/role/password, soft-delete; lock/unlock not yet implemented at that time.
- **Output summary:** Built `/admin/users` with search and role filters in URL, Create User and Edit User modals, last-Administrator demotion safeguard, self-edit sign-out handling, `409` concurrency reload preserving form inputs, and an explicit notice that lock/unlock awaited backend API support.
- **Evaluation:** Create, edit, and role updates worked properly in manual testing. I noticed the page lacked a Delete button even though soft-delete already existed on the backend, and lock/unlock was still pending.
- **Verification:** I created a test user, reloaded, tested search and role filters, changed display name and role to Approver leaving password blank, and signed in with the original password—confirming updated display name, Approver access, and 403/blocked access to Admin Users. Also tested invalid inputs and last-Administrator role protection.
- **Commit/PR:** branch `feat/admin-users-page`

### P-31 — 15/12/2026 — Delete Button on User Accounts Screen
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Add a Delete button to the User Accounts page with confirmation before calling soft-delete, updating the list on success. Disallow deleting the currently signed-in account or the last Administrator.
- **Context provided to AI:** User Accounts screen (P-30); `DELETE /api/admin/users/{username}?version=` soft-delete endpoint.
- **Output summary:** Added per-row Delete button with warning modal (account cannot sign in, cannot be restored, username cannot be reused), disabled state for current account and last Administrator with custom hover tooltip explaining why (replacing native `title` after Trang reported disabled buttons didn't show tooltips), `409` reload handling, and compact table layout fitting 1280px width.
- **Evaluation:** Added necessary account removal capability with clear warnings and accessible tooltips on disabled controls.
- **Verification:** I reported that disabled buttons did not show the reason tooltip and confirmed the custom tooltip fix. I deleted a test account, confirmed it vanished from User Accounts, and verified signing in with it was blocked.
- **Commit/PR:** branch `feat/admin-users-page`

### P-32 — 15/12/2026 — Administrator Monthly Budget Screen
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Build the Monthly Budget page in the Admin menu letting Admin choose month, year, and VND budget amount and save via API. Display the current month's balance returned by the API; if other months cannot be read yet, clearly inform the user on the form.
- **Context provided to AI:** Monthly budget APIs on `main` (PR #41, #42): `PUT /api/config/budgets/{yyyyMM}` and `GET /api/config/budgets/current` (current UTC month only).
- **Output summary:** Added `/admin/budget` showing current month remaining budget card, month/year (2000–2100) selector, comma-formatted integer VND input, replacement confirmation modal, explicit notice when choosing non-current months, and UTC month-boundary note (Vietnam 07:00 on the 1st).
- **Evaluation:** Clear replacement confirmation and non-current-month disclosure prevent accidental budget overwrites.
- **Verification:** I saved the current month's budget on Monthly Budget and confirmed the exact saved figure persisted after reloading the page.
- **Commit/PR:** branch `feat/admin-users-page`

### P-33 — 15/12/2026 — Lock and Unlock Accounts on User Accounts Screen
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Nam Anh finished adding the lock/unlock API.
- **Context provided to AI:** Follow-up to P-30 after Nam Anh merged PR #43 (`isLocked`, `PUT /api/admin/users/{username}/lock` and `/unlock` with `version`, blocking self-lock and locking the last active Administrator).
- **Output summary:** Removed the pending notice, added `Active`/`Locked` badges, status filter, per-row Lock/Unlock buttons with confirmation modals and disabled tooltips, aligned last-active-Administrator checks with backend, handled `409` concurrent lock/unlock gracefully by closing the stale modal with feedback, and shortened `Last updated` to date-only to fit 1280px width cleanly.
- **Evaluation:** Lock/Unlock lets Admin temporarily suspend login access and restore it later without resetting the user's password.
- **Verification:** I locked a test account, verified signing in with the correct password was blocked, then unlocked it and verified signing in with the same password succeeded again.
- **Commit/PR:** branch `feat/admin-users-page`

### P-34 — 15/12/2026 — Wiring Real Data into Finance Officer Dashboard
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Kiên fixed the dashboard API—please inspect and connect it again.
  > Kiên pushed another fix.
- **Context provided to AI:** Dashboard layout (P-28). After three earlier checks on Kiên's branches (`feat/issue-14-db-03`, `feat/issue-15-db-04`), commit `8a74f32` mapped `GET /api/dashboard/fo/summary` and commit `50bdd20` aligned it with `RequestDbContext` and `main` (42/42 tests passing).
- **Output summary:** Connected Dashboard to `/api/dashboard/fo/summary` across selected date ranges: 4 KPI cards (request count + unquoted/rejected-returned counts, total ordered value incl. tax/shipping, awaiting delivery + missing items, fully received orders), bar chart of ordered value by date (auto-grouping by month for ranges >62 days), horizontal bar chart of requests by status, and category summary table with totals matching KPIs. Guarded against invalid date ranges and race-condition stale responses. Verified end-to-end against Kiên's backend with SQLite across This month, Last 30 days, November, October (empty), and This year.
- **Evaluation:** _(to be filled)_
- **Verification:** _(to be filled)_
- **Commit/PR:** PR #39 (branch `feat/issue-10-receiving-dashboard`)

### P-35 — 15/12/2026 — Removing Placeholder Budget Confirmation & Approver Dashboard Screens
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Remove the two remaining empty placeholder screens: Finance Officer's Budget Confirmation and Approver's Dashboard. Make Quotation Approval Queue Finance's default screen, redirect legacy `/finance/budget` there, and redirect legacy `/approver/dashboard` to Need Approval Queue. Keep Finance's Dashboard, quotation budget check, and Admin's Monthly Budget untouched.
- **Context provided to AI:** Role navigation in `frontend/src/auth/roles.ts` and routes in `frontend/src/App.tsx`.
- **Output summary:** Removed both placeholder menu items so Finance defaults to Quotation Approval Queue, added `LEGACY_REDIRECTS` inside role-guarded areas (`/finance/budget` -> `/finance/quote-queue`, `/approver/dashboard` -> `/approver/need-queue`, still returning 403 to other roles), and preserved Finance Dashboard, quotation budget check, and Admin Monthly Budget unchanged.
- **Evaluation:** _(to be filled)_
- **Verification:** _(to be filled)_
- **Commit/PR:** `cb83ad4`

### P-36 — 15/12/2026 — Auto-Merging Duplicate Item Lines in Purchase Requests
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Update Requester's create and edit request form so that adding the same item again automatically merges it into one line and sums the quantities (e.g., Ink cartridge × 5 + Ink cartridge × 3 becomes Ink cartridge × 8). Match catalog items by item ID, and match Other items by trimmed, case-insensitive name. Persist merged lines on the backend so Procurement Officer only enters one unit price for all 8 units. Do not modify legacy already-approved/quoted records before discussing how to handle them.
- **Context provided to AI:** `RequestForm.tsx` (used for create and edit) and line endpoints in `RequestEndpoints.cs` (`CatalogItemId` null for Other items).
- **Output summary:** Updated backend line add/edit/replace endpoints to auto-merge duplicate items and sum quantities (returning `400` on `int` overflow), trim Other item names, and record `LinesReplaced` history when replacing lines without changing category. Updated `RequestForm.tsx` to display inline `"Same item as line N..."` notices, merge before save, validate summed quantities, and save atomically when swapping two rows. Added 6 backend tests in `DuplicateLineMergeTests.cs` (48/48 passing). Verified in browser across draft save, reload, edit, swap, approval, and quotation entry; left legacy records untouched pending Trang's decision.
- **Evaluation:** _(to be filled)_
- **Verification:** _(to be filled)_
- **Commit/PR:** `428b6e0` — PR #48

### P-37 — 15/12/2026 — Green Highlighting for Lowest Total and Fastest Delivery Quotations
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Also change the Lowest total and Fastest delivery badges to green, highlight the fastest supplier's lead time value in green, and highlight the lowest total price in green.
- **Context provided to AI:** Screenshot of Quotations table on Procurement's Compare Quotations screen; shared `components/QuotationTable.tsx` (also used on Finance review).
- **Output summary:** Updated Lowest total and Fastest delivery tags to green (`badge-best`) and styled the fastest lead time cell and lowest total amount cell in bold green (`best-value`) whenever 2 or more quotations exist. Verified on Compare Quotations with two test quotes.
- **Evaluation:** _(to be filled)_
- **Verification:** _(to be filled)_
- **Commit/PR:** `5c155f4` — PR #48

### P-38 — 15/12/2026 — Merging Duplicate Lines Immediately on Leaving a Row
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Why didn't duplicate items merge when I tested in the live browser? I clicked Save and viewed the request and they still hadn't merged.
- **Context provided to AI:** Deployed build after PR #48; `RequestForm.tsx` previously merged duplicates only on Save.
- **Output summary:** Verified deployed build had the updated code (older browser tab likely ran pre-deploy bundle), and enhanced `RequestForm.tsx` to merge duplicate lines immediately on blur/leaving the row with an inline `"Combined ... into line N: quantity is now ..."` notice. Verified in browser that Ink × 5 + Ink × 3 immediately became Ink × 8 upon leaving the row.
- **Evaluation:** _(to be filled)_
- **Verification:** _(to be filled)_
- **Commit/PR:** `c1e23c9` — PR #49

### P-39 — 15/12/2026 — Consistent Green Styling for All Approved Badges on Approver Screens
- **Tool:** Claude Code (Claude Opus 5.5)
- **Prompt (translated from Vietnamese):**
  > Why are some "Approved" badges green while others are gray on the Approver screen?
- **Context provided to AI:** Screenshot of live Need Approval Queue; `StatusBadge.tsx`, `approverStatus.ts`.
- **Output summary:** Explained that Approver's screens display `"Approved"` for all post-need-approval workflow states while badge colors previously followed the raw backend state (only `NeedApproved` and `QuoteApproved` were green). Added `styleAs` support to `StatusBadge` so every `"Approved"` label on Approver's queue and review screens consistently renders in green. Verified in browser with both a newly approved request and one already submitted to Finance.
- **Evaluation:** _(to be filled)_
- **Verification:** _(to be filled)_
- **Commit/PR:** `34c9260` — PR #49

## 3. Cases Where AI Suggestions Were Modified or Rejected

<!-- Course brief requires at least 3 cases across the team; detailed list maintained here for report consolidation. -->

| # | Related Prompt | What AI Suggested | Why It Was Wrong / Unsuitable | How It Was Corrected | Commit |
| --- | --- | --- | --- | --- | --- |
| 1 | P-04, P-05 | Initial UI scaffold (P-04) used Vietnamese labels, header `"SSI-03 · Mua sắm văn phòng phẩm"`, `"Demo Approver"`, text-only menu, unbolded role name; then picked dark `#e9eef7` menu background mismatched with top bar | Course is taught in English; header should show project title; `"Demo"` was unnecessary; menu lacked icons and readability; sidebar color was too dark and mismatched with header | Switched entire UI to English, set title to `"Purchase Request and Approval Management System"`, removed `"Demo"`, bolded role name, added menu icons, softened menu color to `#f4f7fc` matching header; verified in browser | `be9c361` |
| 2 | P-06 | Requester's My Requests status filter listed every backend status including quotation statuses (`"Quotation approved"`) | Requester only submits needs to Approver; pricing/quotations belong to Procurement Officer | Restricted filter strictly to need-approval statuses (`Draft`, `Submitted`, `Returned – Need change`, `Approved`, `Rejected`); verified in browser | `08679b2` |
| 3 | P-07 | New Request form only had `"Save Draft"`; submitting required reopening saved draft separately | Users frequently want to submit immediately after filling out the form, with a confirmation guard since submitted requests lock editing | Added direct `"Submit"` button with `"Submit this request?"` confirmation modal; tested Cancel vs. Confirm in browser | `7dc75a9` |
| 4 | P-06, P-08 | My Requests table showed 4 columns with untruncated full reasons and no detail view | Table became cluttered with long reasons and hid item lines & history | Narrowed table to 3 columns (`Request`, `Status`, `Last updated`) with 2-line reason clamp and clickable full detail page | `7dc75a9` |
| 5 | P-08, P-09 | Request detail page was identical and read-only across all statuses | Requester needs Edit/Submit/Delete actions on `Draft` and Edit/Resubmit on `Returned`, while other states remain read-only | Implemented status-specific action panels (`Draft`, `Returned`, read-only `Submitted`/`Rejected`, progress on `Approved`); tested all 5 statuses | `7dc75a9` |
| 6 | P-10 | Need Approval Queue filter included both `"Need approved"` and `"Quotation approved"` | Sidebar already separated Need Approval and Quotation queues, making quotation statuses redundant here | Kept only `Waiting for approval`, `Approved`, `Returned`, `Rejected`; verified in browser | `5658102` |
| 7 | P-12 | Procurement page was titled `"Quotations"`, filter `"Need quotations"`, with extra `"Need approved"` column | Unclear label and cluttered columns | Renamed heading to `"Approved Requests"`, filter to `"Quotation progress"`, and removed `"Need approved"` column | `c0beaa3` |
| 8 | P-12 | Procurement filter filtered raw request status and displayed `"2 of 2–3"` on rows | PO needs to filter by quotation entry progress and read counts naturally | Updated filter to `All`, `Not started`, `In progress`, `Ready to compare` and formatted counts as `"1 quotation"` / `"2 quotations"` | `c0beaa3` |
| 9 | P-13 | Quotation entry stacked request details, saved quotes, and popup form vertically | PO had to scroll up and down constantly to compare approved items while entering unit prices | Provided two-column mockup (approved request + saved quotes on left; always-open entry form on right); verified save, Cancel, and narrow viewport | `c0beaa3` |
| 10 | P-17 | Create Purchase Order opened only from `"Quotation approved"`; approved page kept add-quote form & compare button; unit prices missing before creation | Approved quotations must not be edited/re-compared; Purchase Orders menu lacked PO creation | Hid entry form & compare post-approval, made Create Purchase Order primary, added shared New Purchase Order flow reading line unit prices via `export-xml`; verified both paths & persistence | `18875c5` |
| 11 | P-19 | Form opened from New Purchase Order showed redundant `"Choose another request"` link and Back went to Orders list | Extra link was unnecessary when Back can return straight to the approved-request picker | Removed link, routed Back to `"Back to Approved Requests"` (while Cancel returns to Orders list); verified in browser | `18875c5` |
| 12 | P-19 | Removing double border around Items only removed border-radius, leaving inner margins and tinted header looking like two nested boxes | Misunderstood requested layout (table should sit directly inside the outer Items card) | Sent screenshot; placed table flush inside card right under title without inner box/header fill; verified in browser | `18875c5` |
| 13 | P-21 | After Finance clicked Return, queue lacked a returned filter and backend hid returned requests from Finance | Finance needs read-only visibility into quotations it returned until Procurement resubmits | Added `"Returned to procurement"` filter/badge and (with confirmation) updated backend read access, `OrderFlowTests`, and `docs/api-contract.md`; verified in browser | `e150c11` |
| 14 | P-22 | Initial design placed `Other` only as a category, let one supplier span multiple categories, and gave `Other` 0 suppliers | Did not match business rules: ad-hoc items need item-level `Other`, each supplier belongs to 1 category, and all categories including `Other` need 3–5 suppliers | Implemented both item-level and category-level `Other`, 1-category-per-supplier rule, 3–5 suppliers per category incl. `Other`, and category-filtered PO dropdown | `9c5f00f` |
| 15 | P-23 | Selecting item-level `Other` placed the text input on a second line below the select | Wasted vertical space across multi-line forms | Compacted `Other:` selector and text input onto one horizontal line; verified in browser | `9c5f00f` |
| 16 | P-23 | Clicking Back from Approver review or Finance quotation review reset queue filter to `"Waiting for approval"` | Lost user's chosen filter (e.g., `All statuses`) after inspecting a detail screen | Preserved active queue filter/page across detail navigation and Back/decision redirects for both Approver and Finance | `388fc66` |
| 17 | P-22, P-24 | Changing request category executed separate API calls (delete lines, change category, add lines) | Mid-way failure could wipe existing items or leave mismatched category/lines | Implemented single atomic backend transaction `PUT /api/requests/{id}/category` with mid-write failure integration test | `8a6a3c1` |
| 18 | P-22, P-25 | Seed data had only 3–5 suppliers per category (some had only 3) | Too few choices for realistic comparison and Suppliers directory view | Added 12 sample suppliers via `MoreSampleSuppliers` migration so every category has exactly 5 suppliers (35 total) | `d86131c` |
| 19 | P-26 | Receiving queue status filter had 6 overlapping options (`Awaiting delivery` overlapped `Nothing received yet`; `Closed` was always empty) | Confusing filter options looked like UI bugs | Trimmed filter cleanly to 4 distinct options: `Awaiting delivery`, `Partially received`, `Fully received`, `All orders` | `c3d4944` |
| 20 | P-30, P-31 | User Accounts page omitted a Delete button even though backend supported soft-delete | Admin needs ability to retire unused accounts safely | Added confirmation-guarded Delete button with self-delete and last-Admin disabled protections + custom tooltips | _(uncommitted)_ |
| 21 | P-30 | Admin sidebar retained an empty `Settings` placeholder item | No Settings feature exists; leaving dead menu items misleads users | Removed `Settings` from Admin menu, keeping `User Accounts` and `Monthly Budget`, and verified `/admin/settings` renders 404 | `a6f67cf` |
| 22 | P-35 | Finance menu still had empty `Budget Confirmation` and Approver still had empty `Dashboard` | Budget check is integrated into quotation approval and Admin owns Monthly Budget, leaving both placeholder routes obsolete | Removed both menu items, defaulted Finance to Quotation Approval Queue, and added role-guarded redirects for legacy URLs | `cb83ad4` |

## 4. Timeline

| Date | Work Completed | AI-Assisted Entries (Prompt IDs) |
| --- | --- | --- |
| 10/12 | Task summary, AI-usage log structure | P-01, P-02 |
| 11/12 | Project summary; frontend scaffold, login, role-based navigation (issue #7); English UI; menu icons | P-03, P-04, P-05 |
| 12/12 | Requester request pages; Approver Need Approval Queue (issue #8) | P-06, P-07, P-08, P-09, P-10 |
| 13/12 | Approver Quotation Queue (later removed per team decision); Procurement Approved Requests, quotation entry & comparison, send to Finance (P-14); Finance review & queue (P-15, P-16); Create Purchase Order & Purchase Orders list (P-17, P-18) (issue #9) | P-11, P-12, P-13, P-14, P-15, P-16, P-17, P-18 |
| 14/12 | Context-aware Back/Cancel on Create PO, clean Items card, streamlined footer (issue #9) | P-19, P-20 |
| 14/12 | Finance Return & Reject quotation actions | P-21 |
| 14/12 | Product categories for requests and category-filtered suppliers for PO | P-22 |
| 14/12 | Single-row `Other` input; preserving Approver & Finance queue filters on Back | P-23 |
| 15/12 | Atomic category + lines update in single backend transaction | P-24 |
| 15/12 | Categorized Suppliers screen with 5 sample suppliers per category | P-25 |
| 15/12 | Finance Receiving & Reconciliation screen (multi-batch receiving & delivery history) | P-26 |
| 15/12 | Confirm Handover on Finance receiving screen | P-27 |
| 15/12 | Finance Dashboard layout scaffold (awaiting aggregation API) | P-28 |
| 15/12 | Cloudflare Pages deployment configuration & guide | P-29 |
| 15/12 | Administrator User Accounts screen (create, edit, role change, soft-delete) | P-30, P-31 |
| 15/12 | Administrator Monthly Budget screen | P-32 |
| 15/12 | Lock and unlock accounts on User Accounts screen | P-33 |
| 15/12 | Finance Dashboard wired to real aggregation API (`DB-04`) | P-34 |
| 15/12 | Removed empty Budget Confirmation (Finance) & Dashboard (Approver) screens with legacy redirects | P-35 |
| 15/12 | Auto-merged duplicate item lines in requests (frontend form & backend) | P-36 |
| 15/12 | Green badges and value highlights for lowest total and fastest delivery quotations | P-37 |
| 15/12 | Immediate duplicate line merging on leaving a row in request form | P-38 |
| 15/12 | Unified green styling for all Approved badges on Approver screens | P-39 |

## 5. Contribution Breakdown: Self-Executed vs. AI-Assisted

| Area | Human Work & Verification | AI Assistance | Notes |
| --- | --- | --- | --- |
| Login, layout, navigation | Manually tested all 5 roles in browser, invalid login, cross-role 403 guards, and session persistence | Initial scaffold (P-04), English localization, icons, and styling (P-05) | |
| Request list / form / detail | Selected 5 filter statuses and tested each; requested Submit with confirmation and 3-column table; manually tested draft edit/submit/delete and returned resubmission; finalized single-category rule & tested both `Other` modes (P-22); reviewed compact `Other` row (P-23) | List, form, and detail screens (P-06 to P-09), product categories (P-22), compact `Other` layout (P-23) | |
| Approval queues & history | Manually tested Requester -> Approver Approve/Return/Reject flow, reasons, and audit timeline; requested & verified filter preservation on Back for both Approver and Finance queues (P-23) | Need queue & review screens (P-10), audit history (P-08), queue filter persistence (P-23) | |
| Suppliers, quotations, comparison | Specified list columns, two-column form mockup, and separating Compare from Submit; manually tested Procurement submission and Finance approval/return/reject with reasons visible to both roles (P-21); finalized 1-category-per-supplier rule and verified supplier filter (P-22) | Approved Requests (P-12), entry & comparison (P-13), Finance submission (P-14), Finance queue & review (P-15, P-16, P-21), category supplier filter (P-22) | Submission API wired in P-14; live budget read connected later |
| PO, receiving, handover | Specified shared two-entry PO creation, Back/Cancel behavior, clean Items card, and confirmation dialog; tested PO creation from both paths, persistence across reload, Back/Cancel routing, and Cancel modal | Create PO form, PO list, and PO detail (P-17 to P-20) | Additional receiving/handover notes in P-26, P-27 |
| Dashboard (KPIs, table, charts, filters) | *(To be completed by Trang)* | Layout scaffold (P-28) and real API integration (P-34) | |
| Cloudflare Pages deployment | *(To be completed by Trang)* | Deployment config & checklist (P-29) | |
| User & monthly budget administration | Manually tested create, edit, role change, delete, lock/unlock, disabled tooltips, and monthly budget persistence | User Accounts, soft-delete, lock/unlock, and Monthly Budget (P-30 to P-33) | Current-month read API only |

## 6. Reflection

<!-- Final semester reflection: where AI helped most, recurring pitfalls, and what to do differently next time. -->
