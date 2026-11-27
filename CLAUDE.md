# CLAUDE.md — Project Source of Truth

> Every Claude session MUST read this file first. It is the single source of truth.
> Do NOT re-ask the user for context that is already here.
> Update the STATUS section after completing any deliverable.

---

## Project Owner
**Faisal Mehmood** — Stewart NCS  
**Manager:** Tahir Akram

---

## What This Project Is

A production-quality, enterprise demo platform that combines:
- **Elsa Workflows** (workflow engine + Kogito/Drools DMN decision engine)
- **NCS TitleFlow** (NCS commercial title insurance order management app)

This is NOT just a one-time demo. It will be **used by backend teams** to design and run real workflows. Quality must be production-grade everywhere.

---

## CRITICAL — What Is In Scope vs Out of Scope

### IN SCOPE
- **Drools POC** (`D:\DotNet\elsa-drools-poc\Drools-POC\`) — Elsa + Kogito/Drools. This is our workflow engine base.
- **NCS TitleFlow** (`D:\DotNet\elsa-drools-poc\order-intake\`) — Our NCS application (Angular + ASP.NET Core).
- Building the **Stage 1–3 NCS workflow** (Customer Setup → Parties → Properties → Order Submission).
- Building a **custom Decision Files Management App** (standalone, separate from Elsa).
- Building **NCS custom Elsa activities** (the "NCS" tab in Elsa Studio).
- Writing **two documents** (technical reference + learning tutorial content).

### OUT OF SCOPE — NEVER TOUCH
- **Original Elsa POC with GoRules** (`D:\DotNet\Elsa POC\elsa-poc\elsa-poc\`) — IGNORE COMPLETELY.
- **Elsa's built-in Decision Files UI** — REPLACED by our custom app.
- Azure Service Bus POC — separate project, unrelated.

---

## Architecture (Locked — Do Not Change)

```
NCS Angular UI (port 4200)
        │
        ▼
NCS API — ASP.NET Core (port 5100)
        │                    │
        │                    ▼
        │            RabbitMQ (port 5673)
        │                    │
        ▼                    ▼
Elsa Server — Drools POC (port 5115)
        │
        ▼
Kogito/Drools DMN Engine (port 8080)
        │
        ▼
DMN Files → managed by Decision Files App
```

**Key decisions:**
1. **Workflow as a Service** — Elsa runs as a separate service, NOT embedded in NCS.
2. **NCS activities call NCS REST API via HttpClient** — NOT direct C# method calls (separate processes).
3. **Event-driven, not synchronous** — solves JBPM bottleneck (Elsa persists workflow state to DB; workflows sleep between steps, zero polling, zero blocked threads).
4. **RabbitMQ** handles all async messaging (already wired in Drools POC).

---

## Project Locations

| Component | Path |
|---|---|
| Elsa Server (Drools POC) | `D:\DotNet\Elsa POC\elsa-poc\Drools-POC\ElsaServer\` |
| Elsa Studio (Blazor WASM) | `D:\DotNet\Elsa POC\elsa-poc\Drools-POC\ElsaStudioBlazorWasm\` |
| Drools Extension (activities) | `D:\DotNet\Elsa POC\elsa-poc\Drools-POC\src\Elsa.Extensions.Drools\` |
| Drools Studio Extension | `D:\DotNet\Elsa POC\elsa-poc\Drools-POC\src\Elsa.Extensions.Drools.Studio\` |
| DMN Files | `D:\DotNet\Elsa POC\elsa-poc\Drools-POC\kogito-decisions\src\main\resources\` |
| Docker Compose | `D:\DotNet\Elsa POC\elsa-poc\Drools-POC\docker-compose.yml` |
| NCS Backend API | `D:\DotNet\NCS-TitleFlow\backend\NCS.TitleFlow.API\` |
| NCS Angular UI | `D:\DotNet\NCS-TitleFlow\ncs-ui\` |
| Technical Docs | `D:\DotNet\Elsa POC\elsa-poc\Drools-POC\Knwledge source\` |

---

## Deliverable 1 — NCS Custom Elsa Activities ("NCS" Tab)

**What:** A set of C# Elsa activity classes with `Category = "NCS"`. They appear as drag-and-drop blocks under an "NCS" tab in Elsa Studio.

**Where to create:** New project → `D:\DotNet\Elsa POC\elsa-poc\Drools-POC\src\Elsa.Extensions.NCS\`

**How activities work:**
- Each activity = one NCS operation
- Activity internally calls NCS REST API via `IHttpClientFactory`
- NCS API base URL configured in `appsettings.json` as `NCS:BaseUrl` (default: `http://localhost:5100`)
- Activity has typed input/output properties visible in Elsa Studio

**Required NCS activities (minimum):**

| Activity Name | Calls NCS Endpoint | Purpose |
|---|---|---|
| `CreateOrder` | POST `/api/orders` | Stage 1 — create the order |
| `UpdateOrder` | PATCH `/api/orders/{id}` | Update order fields |
| `AddParty` | POST `/api/orders/{id}/parties` | Stage 2 — add buyer/seller/lender |
| `AddProperty` | POST `/api/orders/{id}/properties` | Stage 3 — add property |
| `AddLoan` | POST `/api/orders/{id}/loans` | Stage 3 — add loan |
| `GetOrder` | GET `/api/orders/{id}` | Read order state |
| `RunScreening` | POST `/api/orders/{id}/screenings` | Stage 4 — OFAC/compliance check |
| `SubmitOrder` | PATCH `/api/orders/{id}` (status update) | Final submission |

**Registration pattern:** Follow `Elsa.Extensions.Drools` project as template. Register via `IModule` / Feature pattern. Add to `ElsaServer` via `elsa.UseNcsActivities()`.

---

## Deliverable 2 — Elsa Workflow (Stage 1–3 NCS Order Intake)

**Scope:** Customer Setup → Parties → Properties → Order Submission  
**Location:** `D:\DotNet\Elsa POC\elsa-poc\Drools-POC\ElsaServer\workflows\ncs-order-intake.json` (or created via Elsa Studio)

**The workflow MUST include ALL of the following:**

### Required capabilities in this ONE workflow:
1. **Call NCS REST API** — via NCS custom activities (CreateOrder, AddParty, AddProperty, etc.)
2. **User input at runtime** — workflow pauses, waits for human input (Elsa `UserTask` or HTTP trigger to resume)
3. **RabbitMQ message** — publish event at order submission (e.g. `OrderIntakeComplete` message → triggers email/notification)
4. **DMN decision making** — use Kogito/Drools to evaluate a decision at runtime (e.g. determine order routing, compliance risk level, or product eligibility based on order data)
5. **Complex DMN files** — not trivial; must have multiple inputs, conditions, hit policies

### Workflow flow design:

```
[Start]
  │
  ▼
[Set Variables] — initialize orderId, tenantId, sessionId
  │
  ▼
[Create Order via NCS] ← NCS Activity: CreateOrder
  │                      Outputs: orderId, orderNumber
  ▼
[Wait: User Provides Customer Info] ← User Input block
  │                                   Inputs: customerName, contactEmail, transactionType, purchasePrice
  ▼
[Update Order — Customer Details] ← NCS Activity: UpdateOrder
  │
  ▼
[DMN Decision: Product Routing] ← Kogito decision: "ProductEligibility.dmn"
  │                                Inputs: transactionType, purchasePrice, propertyState
  │                                Outputs: productType, requiresUnderwriting, riskLevel
  ▼
[If/Else: riskLevel == "High"] ──Yes──▶ [Set Flag: RequiresManualReview = true]
  │ No                                           │
  ▼                                              ▼
[Wait: User Adds Parties] ◄────────────────────[Merge]
  │          Inputs: party list (name, role, email, taxId)
  ▼
[For Each Party: AddParty via NCS] ← NCS Activity: AddParty (loop)
  │
  ▼
[Wait: User Adds Property] ← User Input block
  │                           Inputs: address, state, county, parcelId, legalDescription
  ▼
[AddProperty via NCS] ← NCS Activity: AddProperty
  │
  ▼
[Wait: User Adds Loan] ← User Input block (optional — skip if no loan)
  │
  ▼
[AddLoan via NCS] ← NCS Activity: AddLoan (conditional)
  │
  ▼
[DMN Decision: Order Validation] ← Kogito decision: "OrderValidation.dmn"
  │                                  Inputs: orderId, partyCount, hasProperty, hasLoan, purchasePrice
  │                                  Outputs: isValid, validationErrors[], requiredActions[]
  ▼
[If isValid == false] ──Yes──▶ [Wait: User Fixes Validation Issues]
  │ No                                   │
  ▼                                      ▼
[Submit Order — Update Status] ◄────────[Merge]
  │   NCS Activity: SubmitOrder (status = PartiesAdded / PropertyAdded)
  ▼
[Publish RabbitMQ Event: OrderIntakeComplete]
  │   Message: { orderId, orderNumber, customerName, productType, riskLevel, timestamp }
  ▼
[Send Notification — via RabbitMQ consumer]
  │   (Consumer sends email to customer contact)
  ▼
[End]
```

### Decision Files to create:

**1. `ProductEligibility.dmn`**
- Hit policy: UNIQUE
- Inputs: TransactionType (string), PurchasePrice (number), PropertyState (string)
- Outputs: ProductType (string), RequiresUnderwriting (boolean), RiskLevel (string: Low/Medium/High)
- Rules: Commercial purchases > $5M = High risk + RequiresUnderwriting; TX/CA = specific product routing; Refinance < $1M = Low risk; etc.

**2. `OrderValidation.dmn`**
- Hit policy: COLLECT (gather all validation errors)
- Inputs: HasParties (boolean), HasProperty (boolean), HasLoan (boolean), PurchasePrice (number), PartyCount (number)
- Outputs: IsValid (boolean), ValidationMessage (string)
- Rules: No parties = invalid; No property = invalid; PurchasePrice missing = invalid; etc.

---

## Deliverable 3 — Decision Files Management Application (STANDALONE)

**What:** A completely separate, standalone web application for creating, viewing, editing, and versioning DMN decision files. Replaces Elsa's built-in rules UI entirely.

**Why separate:** Elsa's built-in DMN UI has poor UX. This app gives full control over DMN files and versioning.

**UI Quality: NON-NEGOTIABLE. Enterprise-grade. Rich, beautiful, phenomenal UX.**

### Tech stack recommendation:
- **Frontend:** Angular (match NCS UI stack) OR React (if starting fresh — better component ecosystem for complex UIs)
- **Backend:** ASP.NET Core API (new, separate from NCS API and Elsa)
- **Storage:** Files on disk (`kogito-decisions/src/main/resources/`) + SQL Server for version history
- **After save:** Call Kogito `/dmn/reload` endpoint to hot-reload the new file

### Features required:

**1. Decision File List (Dashboard)**
- Grid of all DMN files with: name, type, last modified, version number, status (active/draft)
- Search, filter by type, sort
- Quick actions: Edit, View, Duplicate, Archive, View History

**2. Decision File Creator (Wizard)**
- Step 1: Choose file type
  - Decision Table (most common — rows and columns of rules)
  - Expression (single formula/FEEL expression)
  - Decision Service (multiple decisions chained)
  - Complex composite (multiple decision nodes)
- Step 2: Configure inputs (name, type: string/number/boolean/date, label)
- Step 3: Configure outputs (name, type, label)
- Step 4: Choose hit policy (UNIQUE, FIRST, COLLECT, RULE ORDER, PRIORITY, ANY, OUTPUT ORDER)
- Step 5: Edit rules in a visual table
- Step 6: Preview generated DMN XML

**3. Visual Decision Table Editor**
- Spreadsheet-like grid: inputs as columns, outputs as columns, each row = one rule
- Inline editing of cells (dropdowns for enums, number inputs, text, ranges like `>= 100`)
- Add/remove/reorder rows and columns
- Drag to reorder rules
- Hit policy selector with explanation tooltip
- Color coding: input columns (blue), output columns (green), annotation column (grey)
- Cell validation (type checking)
- FEEL expression support in cells

**4. Version History**
- Full history of every save (timestamp, changed by, version number)
- Diff view: show what changed between two versions (side-by-side)
- Restore to any previous version (creates new version, doesn't overwrite)
- Version tagging (e.g. "v1.0 — approved for production")

**5. Test/Preview Panel**
- Provide input values → run against Kogito live → see output
- Save test cases as "examples" for the file
- Show matched rule highlighted in the table

**6. XML / DMN Source View**
- Toggle between visual editor and raw DMN XML
- Syntax highlighted XML editor (Monaco Editor or CodeMirror)
- Parse and validate DMN XML on paste

**7. Import / Export**
- Import DMN file from disk (.dmn file upload)
- Export current file as .dmn
- Export version as .dmn

### API it exposes (internally):
- `GET /api/decisions` — list all files
- `GET /api/decisions/{key}` — get file + current content
- `GET /api/decisions/{key}/versions` — version history
- `GET /api/decisions/{key}/versions/{version}` — specific version content
- `POST /api/decisions` — create new file
- `PUT /api/decisions/{key}` — save new version (auto-increments version, writes to disk, calls Kogito reload)
- `POST /api/decisions/{key}/restore/{version}` — restore a version
- `POST /api/decisions/{key}/test` — test file against Kogito with given inputs
- `DELETE /api/decisions/{key}` — archive (don't delete from disk, just mark inactive)

### Where it stores files:
- DMN files: `D:\DotNet\Elsa POC\elsa-poc\Drools-POC\kogito-decisions\src\main\resources\`
- After save: POST to `http://localhost:8080/dmn/reload` (Kogito hot reload)
- Version metadata: SQL Server or SQLite (separate DB from NCS and Elsa)

---

## Deliverable 4 — Technical Reference Document (Team Document)

**Written by:** Claude (Session A or dedicated session)  
**For:** Backend developers who will use Elsa to build workflows  
**Format:** .docx or .md file, saved to `D:\DotNet\Elsa POC\elsa-poc\Drools-POC\Knwledge source\`

**Must cover (through the Stage 1–3 workflow as example):**
1. What Elsa is and how it works (Workflow as a Service pattern)
2. How Elsa solves the JBPM bottleneck (event-driven, persisted state, no polling)
3. How to create a workflow in Elsa Studio (step by step with screenshots)
4. Activity types: built-in vs custom activities
5. How to create a custom Elsa activity (C# class → appears in Studio)
6. Inputs, outputs, variables — how data flows through a workflow
7. Human-in-the-loop: how user input blocks work
8. How decision files plug in (DMN → Kogito → Elsa activity → workflow result)
9. How to read/manipulate decision output in the workflow
10. RabbitMQ integration: publishing messages from a workflow
11. How to run and monitor workflows (instances, logs, Elsa Studio)
12. The NCS "Steps" tab pattern — how the NCS custom activities were created
13. Architecture diagram of how NCS + Elsa + Kogito + RabbitMQ connect

---

## Deliverable 5 — Personal Learning Tutorial (Faisal's Document)

**Written by:** Faisal himself (Claude provides all content/detail)  
**Purpose:** Faisal's own learning — to understand and explain the system  
**Topics:**
- Step-by-step: how to manually create a workflow in Elsa Studio from scratch
- Step-by-step: how to create a DMN decision file in the Decision Files App
- How to wire them together
- How to test it end-to-end

---

## Demo Script (End-to-End)

1. Open NCS Angular UI → start new order (Stage 1)
2. Elsa Studio open side-by-side → watch blocks execute in real time
3. Workflow pauses → "Waiting for customer info" → user fills form in NCS UI → submits
4. Workflow resumes → calls NCS API → order created in NCS DB
5. DMN decision fires → Kogito evaluates ProductEligibility.dmn → routes based on result
6. Workflow pauses again → "Waiting for parties" → user adds parties
7. Workflow pauses → "Waiting for property" → user adds property
8. Final DMN validation → all checks pass
9. Order submitted → RabbitMQ message published → email sent to customer
10. Elsa Studio shows all blocks green ✓ → logs visible → instance stored in DB

---

## Status Tracker (Update This After Each Session)

| Deliverable | Status | Session |
|---|---|---|
| NCS Custom Elsa Activities | ✅ Complete | Session A |
| Stage 1–3 Workflow | ✅ Complete | Session A |
| ProductEligibility.dmn | ✅ Complete | Session A |
| OrderValidation.dmn | ✅ Complete | Session A |
| NCS UI → Elsa Integration | ✅ Complete | Session A (continued) |
| Email Notification (RabbitMQ Consumer) | ✅ Complete | Session A (continued) |
| E2E Test Verified | ✅ Complete | Session A (continued) |
| Decision Files App — Backend | ⏳ Pending | — |
| Decision Files App — Frontend | ⏳ Pending | — |
| Technical Reference Document | ⏳ Pending | — |
| Learning Tutorial Content | ⏳ Pending | — |

### Integration Notes (added after Session A continued)
- Unused workflows (discount, order-submission, order-approval, manual-review, order-review-decision) deleted — only NCS Order Intake + 4 step-resume helper workflows remain
- Angular UI `doSubmit()` now calls Elsa directly (5 sequential HTTP calls to `http://localhost:5115/workflows/ncs/...`)
- CamelCase JSON serialization fixed in CreateOrderActivity, AddPartiesActivity, SubmitOrderActivity
- `transactionType` must be a valid enum name: `Purchase`, `Refinance`, `Construction`, `HELOCEquity`, `CommercialAcquisition`, `Sale1031Exchange`, `REO`
- NCS API process must be running (`dotnet run --urls=http://localhost:5100` in `order-intake\OrderIntake.Api\`)
- Email logs appear in Elsa Server console (no SMTP needed — configure `Email:SmtpHost` for real sending)

### Critical data-flow fix (Session A — final)
- **Root cause:** Elsa Event activity `Result` (workflow variable) is always null when resumed via `IWorkflowResumer`. The EventStimulus carries no data payload.
- **Fix:** All step data must be read via `getInput('Payload')` in JS expressions (NOT `getVariable('Step1Data')` etc.). The `ResumeBookmarkOptions.Input["Payload"]` is the correct data carrier.
- **Affected expressions in ncs-order-intake.json (all fixed):**
  - `act-log-step1-recv` → `var p = getInput('Payload'); return '... Customer: ' + p.customerName + ...`
  - `act-add-parties` parties → `var p = getInput('Payload'); return p ? (p.parties || []) : [];`
  - `act-log-parties-done` text → reads `p.parties.length`
  - `act-add-property` propertyData → `type: "JavaScript", value: "getInput('Payload')"` (was `type: "Variable"`)
  - `act-add-loan` loanData → `type: "JavaScript", value: "getInput('Payload')"` (was `type: "Variable"`)
  - `act-order-valid` context → reads from `getVariable('RequestBody')` (set at workflow start, still valid)
- **Belt-and-suspenders:** AddPropertyActivity.cs and AddLoanActivity.cs have null guard (`return early with skipped:true` if raw == null)
- **PropertyType enum valid values:** `Commercial, Industrial, Office, Retail, MultiFamily, Land, Mixed` (NOT "SingleFamily")
- **Confirmed:** Workflow instance `Status=Finished, SubStatus=Finished, Incidents=0` after full E2E run

---

## Conventions & Rules

1. **Never mix Drools POC with GoRules POC** — they are separate solutions, separate folders.
2. **New projects go inside** `D:\DotNet\Elsa POC\elsa-poc\Drools-POC\` — not outside it.
3. **NCS API base URL** for Elsa activities: configured via `appsettings.json` key `NCS:BaseUrl = http://localhost:5100`
4. **Kogito base URL**: `http://localhost:8080` (or `http://kogito:8080` in Docker)
5. **Ports in use** (DO NOT conflict): Elsa 5115, Studio 6002, Kogito 8080, RabbitMQ 5673/15673, NCS API 5100, NCS UI 4200
6. **Decision Files App ports**: Backend 5200, Frontend 4300 (not in use yet)
7. **UI quality rule**: Rich, polished, enterprise-grade everywhere. No plain/basic UIs. This is non-negotiable.
8. **Document everything** in the Technical Reference as you build.

---

## Session Guide

| Session | Task | Start prompt |
|---|---|---|
| **Session A (this one)** | Build NCS activities + workflow + DMN files | Already running |
| **Session B** | Build Decision Files Management App | "Read CLAUDE.md at D:\DotNet\Elsa POC\CLAUDE.md. Build Deliverable 3 — Decision Files Management App. Full details are in that file." |
| **Session C** | Write Technical Reference Document | "Read CLAUDE.md at D:\DotNet\Elsa POC\CLAUDE.md. Write Deliverable 4 — Technical Reference Document. Full details are in that file." |
