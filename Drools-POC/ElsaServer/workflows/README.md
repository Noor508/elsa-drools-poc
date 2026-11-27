# Workflows

This folder contains exported JSON definitions of the workflows built in Elsa Studio for this POC. They are
snapshots of the definitions stored in the ElsaServer database (for documentation / version-control purposes)
and are **not** loaded from disk at startup — the server still runs whatever is published in its own storage.
If you need to recreate a workflow, re-import a file's content through Elsa Studio or the
`PUT /elsa/api/workflow-definitions/{definitionId}/import` API.

| File | Workflow name | Definition Id |
|---|---|---|
| `order-submission.json` | Order Submission | `9c937f1c153ef88e` |
| `order-approval.json` | Order Approval | `fefb847ac943dda5` |
| `manual-review.json` | Manual Review | `f8f27ecf678a134` |
| `order-review-decision.json` | Order Review Decision | `1eab74a186bbe9e1` |
| `discount-workflow.json` | DiscountWorkflow | `f3a5d9a468714971` |

## Architecture

There are two independent integration mechanisms at play:

1. **MassTransit / RabbitMQ messages** — `Order Submission` publishes an `OrderSubmitted` message. `Order Approval`
   listens for `OrderSubmitted`, evaluates the order total, and publishes either `OrderApproved` or `OrderRejected`.
   These are real AMQP messages that flow through the `elsa-rabbitmq` RabbitMQ container
   (queues `elsa-order-submitted`, `elsa-order-approved`, `elsa-order-rejected`).
2. **Elsa native events (in-process, DB-correlated)** — `Manual Review` also starts on `OrderSubmitted`, then
   suspends waiting for an Elsa **event** named `OrderReviewDecision`, correlated by `orderId`. The
   `Order Review Decision` workflow is a simple HTTP endpoint that publishes that `OrderReviewDecision` event to
   resume the matching suspended `Manual Review` instance. **This path does not use RabbitMQ at all** — it is
   Elsa's own bookmark/correlation mechanism.

```
POST /workflows/orders
        │
        ▼
 Order Submission ──(RabbitMQ: OrderSubmitted)──► Order Approval ──► OrderApproved / OrderRejected (RabbitMQ)
        │
        └────────────(RabbitMQ: OrderSubmitted)──► Manual Review (suspends, correlates on orderId)
                                                          ▲
                                                          │ Elsa event: OrderReviewDecision (correlated, no RabbitMQ)
                                                          │
                                             POST /workflows/review-decision
                                                          │
                                                Order Review Decision
```

## Prerequisites

- ElsaServer running (default: `https://localhost:5001`, `http://localhost:5114`).
- RabbitMQ container running (`elsa-rabbitmq`, AMQP on `5672`, management UI on `15672`, guest/guest).
- The four workflow definitions above published in Elsa Studio (they already are, on the running dev server).

All examples below use `-k` to accept the local self-signed dev certificate. Replace the base URL with your own
if different. **`orderId` must be a valid GUID** — `OrderSubmitted`/`OrderApproved`/`OrderRejected` declare
`OrderId` as `System.Guid` (see `ElsaServer/Messages/OrderMessages.cs`), so a non-GUID string will fail to
deserialize and the request will return `500`.

## 1. Submit an order

Triggers `Order Submission`, which fans out to both `Order Approval` (RabbitMQ) and `Manual Review` (suspends
waiting for a decision).

```bash
curl -k -X POST https://localhost:5001/workflows/orders \
  -H "Content-Type: application/json" \
  -d '{"orderId":"3fa85f64-5717-4562-b3fc-2c963f66afa6","customer":"Acme Corp","total":250}'
```

Expected response: `202 Accepted` with the submitted order echoed back.

- If `total >= 1000`, `Order Approval` will publish `OrderRejected` automatically (order total exceeds the
  approval threshold of 1000). Try:

```bash
curl -k -X POST https://localhost:5001/workflows/orders \
  -H "Content-Type: application/json" \
  -d '{"orderId":"7c1a4e2a-9b3d-4f2e-8a6b-1d2c3e4f5a6b","customer":"Big Spender Inc","total":5000}'
```

- Regardless of the automatic approval/rejection above, `Manual Review` always suspends and waits for a human
  decision via the `OrderReviewDecision` event — see step 3.

## 2. Check workflow instance status (optional)

First log in to get a bearer token:

```bash
curl -k -X POST https://localhost:5001/elsa/api/identity/login \
  -H "Content-Type: application/json" \
  -d '{"username":"admin","password":"password"}'
```

Copy the `accessToken` from the response, then list recent instances:

```bash
curl -k https://localhost:5001/elsa/api/workflow-instances?page=0^&pageSize=10^&orderBy=Created^&orderDirection=Descending \
  -H "Authorization: Bearer <ACCESS_TOKEN>"
```

(On Windows `cmd.exe`/PowerShell, use `` ` `` or quote the whole URL to escape `&`; on bash/macOS/Linux, quote the
whole URL: `"https://localhost:5001/elsa/api/workflow-instances?page=0&pageSize=10&orderBy=Created&orderDirection=Descending"`.)

You should see a `Manual Review` instance for order `3fa85f64-5717-4562-b3fc-2c963f66afa6` in the `Suspended`
status, waiting on the `OrderReviewDecision` event.

## 3. Submit a manual review decision

Resumes the suspended `Manual Review` instance that matches the given `orderId` via the `Order Review Decision`
workflow.

Approve:

```bash
curl -k -X POST https://localhost:5001/workflows/review-decision \
  -H "Content-Type: application/json" \
  -d '{"orderId":"3fa85f64-5717-4562-b3fc-2c963f66afa6","decision":"approve","reviewer":"jane.doe"}'
```

Reject:

```bash
curl -k -X POST https://localhost:5001/workflows/review-decision \
  -H "Content-Type: application/json" \
  -d '{"orderId":"3fa85f64-5717-4562-b3fc-2c963f66afa6","decision":"reject","reviewer":"jane.doe"}'
```

Expected response: `200 OK` with the review payload echoed back. The corresponding `Manual Review` instance
transitions from `Suspended` to `Finished`, logging either an "APPROVED" or "REJECTED" message depending on the
`decision` field.

## End-to-end walkthrough

```bash
# 1. Submit an order
curl -k -X POST https://localhost:5001/workflows/orders \
  -H "Content-Type: application/json" \
  -d '{"orderId":"9d8c7b6a-5e4f-4a3b-9c2d-1e0f9a8b7c6d","customer":"Acme Corp","total":300}'

# 2. (optional) confirm a Manual Review instance is Suspended, correlated on that orderId, via Elsa Studio
#    or the workflow-instances API shown above.

# 3. Submit the manual review decision to resume it
curl -k -X POST https://localhost:5001/workflows/review-decision \
  -H "Content-Type: application/json" \
  -d '{"orderId":"9d8c7b6a-5e4f-4a3b-9c2d-1e0f9a8b7c6d","decision":"approve","reviewer":"jane.doe"}'
```

## DiscountWorkflow

Unlike the four workflows above, `DiscountWorkflow` is unrelated to the order/RabbitMQ flow — it's a standalone
demo of the **Zen/DMN decision-engine integration** (`Elsa.Extensions.Zen`, see the `elsa-dmn` project) that was
part of the original POC. It's a single, synchronous request/response HTTP workflow: no MassTransit, no
suspension, no correlation.

### How it works

```
POST /workflows/discount
        │
        ▼
 HttpEndpoint1 (parses JSON body into RequestObject)
        │
        ▼
 EvaluateZenDecision1 (evaluates ElsaServer/decisions/DiscountTable.json against RequestObject)
        │
        ▼
 WriteLine1 (logs the decision result to the server console)
        │
        ▼
 WriteHttpResponse1 (returns the decision result as the HTTP response body)
```

1. `HttpEndpoint1` — an `Elsa.HttpEndpoint` activity listening on `POST /workflows/discount` (no auth). It parses
   the incoming JSON body into the `RequestObject` variable.
2. `EvaluateZenDecision1` — a `Zen.EvaluateZenDecision` activity that runs the `DiscountTable.json` decision table
   (`ElsaServer/decisions/DiscountTable.json`) using `RequestObject` as the evaluation context, storing the
   output in the `DecisionResult` variable.
3. `WriteLine1` — writes `JSON.stringify(getVariable('DecisionResult'))` to the server console/log.
4. `WriteHttpResponse1` — returns `DecisionResult` as the JSON HTTP response body.

### The decision table

`DiscountTable.json` is a GoRules/Zen decision table with two inputs and two outputs, evaluated top-to-bottom
with `hitPolicy: "first"` (first matching rule wins):

| # | Customer Type | Order Total | → Discount % | → Free Shipping |
|---|---|---|---|---|
| 1 | `vip` | `>= 100` | 20 | true |
| 2 | `vip` | (any) | 10 | true |
| 3 | `member` | `>= 200` | 15 | true |
| 4 | `member` | `>= 50` | 5 | false |
| 5 | `guest` | `>= 500` | 10 | true |
| 6 | (any) | (any) | 0 | false |

Request fields expected: `customerType` (`"vip"` / `"member"` / `"guest"`) and `orderTotal` (number).

### Executing it

```bash
curl -k -X POST https://localhost:5001/workflows/discount \
  -H "Content-Type: application/json" \
  -d '{"customerType":"vip","orderTotal":150}'
```

Expected response: `200 OK`

```json
{"discountPercent":20,"freeShipping":true}
```

A request that doesn't match any specific rule falls through to the default (rule 6):

```bash
curl -k -X POST https://localhost:5001/workflows/discount \
  -H "Content-Type: application/json" \
  -d '{"customerType":"guest","orderTotal":40}'
```

Expected response: `200 OK`, `{"discountPercent":0,"freeShipping":false}`.

The decision result is also logged to the ElsaServer console/log output by `WriteLine1` on each execution.
