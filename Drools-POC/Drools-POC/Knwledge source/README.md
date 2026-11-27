# Drools POC — Kogito/DMN with Elsa Workflows

## Overview

This is a proof-of-concept (POC) exploring **Kogito (Drools/DMN)** as an alternative rules engine to the existing **GoRules/Zen** integration in the Elsa workflow platform.

The GoRules/Zen POC was built separately and uses a proprietary JSON format with an in-process evaluator. This POC explores whether the same rules can be expressed as standard **DMN (Decision Model and Notation)** files, evaluated by a **Kogito** container, with the following additional capabilities:

- Visual DMN decision table editor (DMN-JS, bpmn.io)
- Hot-reload of rule changes without any rebuild or restart
- Full version history with timestamp, author, and comment

**This is exploratory. No business problem is being solved — the goal is to evaluate the alternative approach.**

---

## Architecture

### Discount Rule Evaluation (Drools/Kogito POC focus)

```
POST /workflows/discount
        │
        ▼
  Elsa HttpEndpoint
        │
        ▼
  EvaluateDecision activity
  (Elsa.Extensions.Drools)
        │  HTTP POST /{decisionKey}
        ▼
  Kogito container (port 8080)
  reads /dmn-files/DiscountTable.dmn
        │
        ▼
  Returns: { result: { DiscountTable: { discountPercent, freeShipping } } }
        │
        ▼
  Elsa returns result as HTTP response
```

### Order Processing (Elsa + RabbitMQ flow)

```
POST /workflows/orders
        │
        ▼
 Order Submission ──(RabbitMQ: OrderSubmitted)──► Order Approval ──► OrderApproved / OrderRejected
        │
        └────────────(RabbitMQ: OrderSubmitted)──► Manual Review (suspends, waits for decision)
                                                          ▲
                                                          │ Elsa event: OrderReviewDecision (no RabbitMQ)
                                             POST /workflows/review-decision
                                                   Order Review Decision
```

### Hot-Reload Flow (DMN Rule Update)

```
Studio UI → Edit DMN → Save & Apply
                │
                ▼
    1. Write DMN file to /dmn-files/{key}.dmn    ← Kogito live source
    2. POST /dmn/reload to Kogito                 ← rules live immediately
    3. Save version to SQLite                     ← audit trail (timestamp, author, comment)
```

---

## Workflow Instances

| Trigger | Instances Created | Count |
|---|---|---|
| POST /workflows/orders | Order Submission + Order Approval + Manual Review | 3 |
| POST /workflows/review-decision | Order Review Decision | +1 (4th total) |

**Expected instance states:**

| Workflow | State after order submit |
|---|---|
| Order Submission | Finished (immediately) |
| Order Approval | Finished — Approved (total < 1000) or Rejected (total ≥ 1000) |
| Manual Review | **Suspended** — waiting for human decision |
| Order Review Decision | Finished — created only after POST /workflows/review-decision |

> Manual Review always suspends regardless of the automatic approval/rejection outcome.

---

## How to Run

### Prerequisites
- Docker Desktop 24+ with Docker Compose V2
- No .NET SDK, Java, or Node required on the deployment machine

### Start everything

```powershell
cd "D:\DotNet\Elsa POC\elsa-poc\Drools-POC"
docker compose up -d --build
```

First build takes ~5–10 minutes (Maven + .NET SDK downloads). Subsequent starts are fast.

### Services

| Service | URL | Credentials |
|---|---|---|
| Elsa Studio (UI) | http://localhost:6002 | admin / password |
| Elsa Server (API) | http://localhost:5115 | — |
| Kogito (DMN engine) | http://localhost:8080 | — |
| RabbitMQ Management UI | http://localhost:15673 | guest / guest |

### Local development (without Docker)

Run Elsa Server directly:

```powershell
cd "D:\DotNet\Elsa POC\elsa-poc\Drools-POC\ElsaServer"
dotnet run --launch-profile https
# https://localhost:5002  /  http://localhost:5115
```

Kogito and RabbitMQ still require Docker:

```powershell
docker compose up kogito rabbitmq -d
```

---

## Test Scenarios

### Discount Rules (6 rules, FIRST hit policy)

| Test | customerType | orderTotal | Expected discountPercent | Expected freeShipping |
|---|---|---|---|---|
| Rule 1 | vip | 150 (≥ 100) | 20 | true |
| Rule 2 | vip | 50 (< 100) | 10 | true |
| Rule 3 | member | 250 (≥ 200) | 15 | true |
| Rule 4 | member | 100 (≥ 50) | 5 | false |
| Rule 5 | guest | 600 (≥ 500) | 10 | true |
| Rule 6 (catch-all) | guest | 40 (< 500) | 0 | false |
| Case insensitive | VIP | 150 | 20 | true |

The DMN uses `lower case(customerType)` so `VIP`, `Vip`, `vip` all match the same rule.

### Order Approval Thresholds

| total | Automatic result |
|---|---|
| < 1000 | Order Approval → **Approved** |
| ≥ 1000 | Order Approval → **Rejected** |

### Manual Review End-to-End

1. Submit any order → Manual Review instance is Suspended
2. POST `/workflows/review-decision` with `decision: "approve"` or `decision: "reject"`
3. Manual Review transitions Suspended → Finished; Order Review Decision instance is created

---

## Postman Collection

**Location:** `Knwledge source/Drools-POC.postman_collection.json`

Import into Postman, then run folders in order:

| Folder | Purpose | Key detail |
|---|---|---|
| 0. Auth — Login | Gets Bearer token | Auto-saved to `{{token}}` — **run this first** |
| 1. Order Workflows | Submit orders (1A approved, 1B rejected, 1C for E2E review) | Expect 202 Accepted |
| 2. Manual Review Decision | List instances (2A), approve (2B), reject (2C) | 2B/2C use different orderIds |
| 3. Discount via Elsa → Kogito | All 6 rules through the full Elsa → Kogito path | **This is the main POC proof** |
| 4. Direct Kogito | Calls Kogito directly, bypassing Elsa | Proves DMN engine works standalone |
| 5. Drools Decisions API | List decisions, get detail, list version history | Proves versioning works |

**Collection variables:** `baseUrl=https://localhost:5002`, `kogitoUrl=http://localhost:8080`

---

## Updating Business Rules (Hot-Reload — No Rebuild Required)

1. Log in to Elsa Studio → **Drools Decisions** (left sidebar)
2. Click **Edit** on `DiscountTable`
3. Modify the visual decision table (add/change/remove rows)
4. Click **Save & Apply**
5. Rules are live in Kogito immediately — no restart, no rebuild

---

## GoRules/Zen vs Kogito/DMN — Comparison

| Aspect | GoRules/Zen (existing POC) | Kogito/DMN (this POC) |
|---|---|---|
| Rule format | Proprietary JSON | Standard DMN (open standard, ISO/IEC) |
| Evaluation | In-process (.NET library) | Separate container (HTTP call) |
| Editor | Monaco (code/text) | DMN-JS (visual decision table) |
| Rule changes | Requires rebuild and redeploy | Hot-reload, no restart |
| Versioning | None | Full history with author + comment + timestamp |
| Response format | `{"discountPercent":20,"freeShipping":true}` | `{"result":{"DiscountTable":{...}},"messages":[]}` |
| Latency | Sub-ms (in-process) | ~1–5ms (HTTP round-trip) + JVM warmup on first call |

---

## Production Considerations

This POC runs as a single-node Docker Compose setup. The following must be addressed before any production deployment.

**See Section 13 of `Knwledge source/Drools-POC-Technical-Documentation.docx` for full detail, problem statements, and recommended solutions.**

| # | Concern | Short summary |
|---|---|---|
| 1 | Why three steps are needed | Kogito reads files only (not SQL); versioning needs SQL for metadata; hot-reload needs a notify call |
| 2 | Three-step atomicity | Crash mid-save leaves DB and file out of sync; fix with temp file + rename |
| 3 | SQLite → SQL Server | SQLite is single-writer; replace with SQL Server under production load |
| 4 | Multi-node file distribution | Each Kogito node has its own filesystem; DMN files must reach all nodes |
| 5 | NFS option | Shared network folder solves file visibility; still need broadcast reload to each node |
| 6 | Object Store + Queue option | Azure Blob/S3 + RabbitMQ solves both file distribution and reload notification |
| 7 | Load balancer clarification | LB routes HTTP requests only; does not sync files or trigger reload |
| 8 | Kogito startup sync | On restart, each node must load current DMN files from shared source |

---

## Project Structure

```
Drools-POC/
├── docker-compose.yml
├── DEPLOYMENT.md                       ← DevOps deployment guide
├── dmn-files/                          ← live DMN files Kogito reads from
│   └── DiscountTable.dmn
├── ElsaServer/                         ← .NET 10 Elsa workflow engine
│   ├── workflows/                      ← exported workflow JSON snapshots + README
│   └── decisions/                      ← earlier draft DMN files (not used by Kogito)
├── ElsaStudioBlazorWasm/               ← Blazor WASM Studio with DMN-JS visual editor
├── kogito-decisions/                   ← Quarkus 3.8.5 / Kogito DMN evaluation engine
├── src/
│   └── Elsa.Extensions.Drools/        ← custom Elsa extension
│       ├── Activities/EvaluateDecision.cs      ← Elsa activity that calls Kogito
│       ├── Engine/DroolsDecisionEngine.cs      ← HTTP client to Kogito
│       └── Persistence/EFCore/                 ← SQLite versioning store
└── Knwledge source/
    ├── README.md                     ← project structure and execution detail                   
    ├── Drools-POC.postman_collection.json      ← full test suite
    ├── Drools-POC-Overview.docx                ← 2-page quick reference
    └── Drools-POC-Technical-Documentation.docx ← comprehensive 13-section document
```
