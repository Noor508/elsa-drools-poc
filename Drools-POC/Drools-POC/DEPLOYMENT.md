# Deployment Guide — Drools POC

## What DevOps Receives

Hand over the entire `Drools-POC/` folder (zip or Git repo).

```
Drools-POC/
├── docker-compose.yml          ← single file to run everything
├── dmn-files/                  ← DMN decision files (shared volume)
├── ElsaServer/                 ← .NET workflow engine  (has Dockerfile)
├── ElsaStudioBlazorWasm/       ← Blazor Studio UI      (has Dockerfile)
├── kogito-decisions/           ← Kogito/Drools engine  (has Dockerfile)
└── DEPLOYMENT.md               ← this file
```

## Prerequisites

| Requirement | Version |
|---|---|
| Docker Desktop (Windows/Mac) or Docker Engine (Linux) | 24+ |
| Docker Compose | V2 (included with Docker Desktop) |

No .NET SDK, Java, or Node required on the deployment machine.

## Deploy — 3 Steps

**Step 1: Copy files to the server**
```bash
scp -r Drools-POC/ user@server:/opt/drools-poc
```

**Step 2: Build and start**
```bash
cd /opt/drools-poc
docker compose up -d --build
```
First build takes ~5–10 minutes (Maven + .NET SDK downloads).

**Step 3: Verify**
```
Elsa Studio:   http://<server>:6002   (login: admin / password from appsettings)
Elsa Server:   http://<server>:5115
Kogito:        http://<server>:8080
RabbitMQ UI:   http://<server>:15673  (guest / guest)
```

## Ports

| Service | Port |
|---|---|
| Elsa Studio (Blazor) | 6002 |
| Elsa Server (.NET API) | 5115 |
| Kogito (DMN engine) | 8080 |
| RabbitMQ AMQP | 5673 |
| RabbitMQ Management UI | 15673 |

## Environment Configuration

Edit `ElsaServer/appsettings.json` before building, or override via environment variables in `docker-compose.yml`:

| Variable | Purpose | Default |
|---|---|---|
| `Kogito__BaseUrl` | Kogito container URL | `http://kogito:8080` |
| `Kogito__DmnSharedPath` | Shared DMN folder path | `/dmn-files` |
| `MassTransit__RabbitMq__ConnectionString` | RabbitMQ connection | `amqp://guest:guest@rabbitmq:5672/` |
| `Drools__ConnectionString` | SQLite DB path | `/app/data/elsa.sqlite.db` |

## Updating Business Rules (No Rebuild Needed)

After initial deployment, business rules can be changed without any Docker rebuild:

1. Log in to Studio → Drools Decisions
2. Click **Edit** on a decision table
3. Make changes in the visual DMN editor
4. Click **Save & Apply**
5. Rules go live in Kogito immediately (the server writes the file and calls `/reload`)

## Updating Rules Manually (Optional)

If needed, copy a DMN file directly to the server and reload:
```bash
scp DiscountTable.dmn user@server:/opt/drools-poc/dmn-files/
curl -X POST http://localhost:8080/reload
```

## Persistent Data

SQLite database is stored in a Docker named volume (`elsa-data`). It persists across restarts and rebuilds.

To back up:
```bash
docker cp drools-poc-elsa-server:/app/data/elsa.sqlite.db ./backup-$(date +%Y%m%d).db
```

## Stop / Restart

```bash
docker compose down        # stop (data preserved)
docker compose up -d       # start again
docker compose down -v     # stop + delete all data (clean slate)
```

## Update Application Code

After code changes:
```bash
docker compose up -d --build
```
Only changed images are rebuilt. Rule changes do NOT require a rebuild.
