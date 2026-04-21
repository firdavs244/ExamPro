# ExamPro

Full-stack online exam platform with face-recognition authentication, real-time monitoring, and a production-grade observability stack (Prometheus + Grafana).

## Stack

- **ASP.NET Core 9 MVC** (Razor Views + Identity + SignalR)
- **EF Core 9** + **PostgreSQL 16**
- **Redis 7** for cache / SignalR backplane
- **face-api.js** for biometric authentication
- **Docker Compose** with **11 services**:
  - `web` · `postgres` · `redis` · `pgadmin` · `seq` · `mailhog`
  - `prometheus` · `grafana` · `node-exporter` · `cadvisor` · `postgres-exporter` · `redis-exporter`

## Quick start (local)

```bash
cp .env.example .env
docker compose up -d --build
```

Open:
| Service | URL |
|-------------------|---------------------------------------|
| ExamPro Web | http://localhost:8080 |
| Grafana | http://localhost:3000 |
| Prometheus | http://localhost:9090 |
| Seq logs | http://localhost:5341 |
| MailHog | http://localhost:8025 |
| pgAdmin | http://localhost:5050 |

## Monitoring

Grafana auto-provisions a `Prometheus` datasource and **5 dashboards** in the `ExamPro` folder:

1. **Application Overview** — request rate, latency p50/p95/p99, errors, .NET runtime
2. **PostgreSQL** — connections, tx, cache hit ratio, deadlocks
3. **Redis** — clients, memory, hit/miss, ops/s
4. **Host (Node Exporter)** — CPU, memory, disk, network
5. **Containers (cAdvisor)** — per-container CPU/mem/net

The ASP.NET app exposes `/metrics` (prometheus-net) including `dotnet_*`, `http_requests_received_total`, `http_request_duration_seconds_bucket`, plus health checks.

## Deploy on remote server

When ports `8080`/`9090`/`3000` etc. are taken by other containers, override them in `.env`:

```bash
WEB_PORT=18080
POSTGRES_PORT=15432
REDIS_PORT=16379
PGADMIN_PORT=15050
SEQ_UI_PORT=15341
SEQ_INGEST_PORT=15342
MAILHOG_SMTP_PORT=11025
MAILHOG_UI_PORT=18025
PROMETHEUS_PORT=19090
GRAFANA_PORT=13000
```

Then:

```bash
git clone https://github.com/firdavs244/ExamPro.git
cd ExamPro
cp .env.example .env  &&  $EDITOR .env
docker compose up -d --build
docker compose ps
```

## Development

Face-api.js model weights (~6 MB) are downloaded automatically inside the Docker image during build. For local non-Docker development, run:

```bash
./download-models.sh        # Linux/macOS
./download-models.ps1       # Windows
```
