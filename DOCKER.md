# FaceIdManager — Docker Deployment

This guide explains how to run FaceIdManager with Docker Compose using the prebuilt images published on Docker Hub, update an existing deployment, and optionally build the images locally from source.

## Architecture

Docker Compose starts four services:

| Service | Image | Purpose |
|---|---|---|
| `db` | `pgvector/pgvector:pg16` | PostgreSQL database with pgvector |
| `python` | `dima0mida/faceidmanager-python:latest` | Face analysis service (FastAPI, InsightFace, ONNX Runtime) |
| `api` | `dima0mida/faceidmanager-api:latest` | ASP.NET Core REST API |
| `web` | `dima0mida/faceidmanager-web:latest` | Blazor web application |

The services communicate over a private Docker network. The Web application is exposed on port `5191` and the API on port `5190` by default.

## Requirements

- Docker Engine
- Docker Compose plugin (`docker compose`)
- Git

## 1. Get the source code

```bash
git clone https://github.com/maksymborminskyi-oss/FaceIdManager.git
cd FaceIdManager
```

## 2. Configure environment variables

Create your local environment file from the example:

```bash
cp .env.example .env
```

Edit `.env` and replace every placeholder with strong, unique values. The file contains the following settings:

| Variable | Purpose |
|---|---|
| `POSTGRES_DB` | PostgreSQL database name |
| `POSTGRES_USER` | PostgreSQL application username |
| `POSTGRES_PASSWORD` | PostgreSQL application password |
| `JWT_SECRET_KEY` | Secret used to sign JWT tokens; use a random value of at least 32 characters |
| `WEB_PORT` | Host port for the Web application (default `5191`) |
| `API_PORT` | Host port for the API (default `5190`) |
| `BOOTSTRAP_ADMIN_USERNAME` | Initial administrator username |
| `BOOTSTRAP_ADMIN_EMAIL` | Initial administrator email |
| `BOOTSTRAP_ADMIN_FIRST_NAME` | Initial administrator first name |
| `BOOTSTRAP_ADMIN_LAST_NAME` | Initial administrator last name |
| `BOOTSTRAP_ADMIN_PASSWORD` | Initial administrator password |

Do not commit `.env` or share it publicly. Configure the bootstrap administrator credentials before the first initialization. Use a strong password and keep it private.

## 3. Download and start the application

Pull the published images:

```bash
docker compose pull
```

Start all services in the background:

```bash
docker compose up -d
```

Check the service status:

```bash
docker compose ps
```

Open the application:

- Web application: <http://localhost:5191>
- API: <http://localhost:5190>

The API root may return `404` because it does not serve a web page. Use the API's configured routes when checking API functionality. Interactive API documentation may not be enabled in the Production environment.

## 4. View logs and troubleshoot

Follow logs from all services:

```bash
docker compose logs -f
```

Follow logs from an individual service:

```bash
docker compose logs -f web
docker compose logs -f api
docker compose logs -f python
docker compose logs -f db
```

Check service status:

```bash
docker compose ps
```

Restart one service:

```bash
docker compose restart api
```

## 5. Update to the latest published images

From the project directory, download the latest image versions and recreate the services:

```bash
docker compose pull
docker compose up -d
```

This updates the application containers while retaining named volumes. Review the release notes or repository changes before updating a production deployment.

## 6. Stop the application

Stop and remove the containers and Compose network:

```bash
docker compose down
```

**Important:** Do not run `docker compose down -v` unless you intentionally want to delete the Compose-managed volumes, including the PostgreSQL database and persistent application data.

## 7. Build images locally from source

The repository also includes `docker-compose.build.yml`, which contains build instructions for the application images. To build and start from local source code:

```bash
docker compose -f docker-compose.build.yml up -d --build
```

Check the services:

```bash
docker compose -f docker-compose.build.yml ps
```

View logs:

```bash
docker compose -f docker-compose.build.yml logs -f
```

Stop this deployment:

```bash
docker compose -f docker-compose.build.yml down
```

The local-build Compose file uses the same service names, containers, network, and named volumes as the published-image configuration. Do not run both configurations as separate deployments at the same time.

## 8. Persistent data

Docker Compose uses named volumes to retain data between container restarts and recreations:

| Volume | Purpose |
|---|---|
| `postgres_data` | PostgreSQL database files |
| `insightface_models` | Cached InsightFace model files |
| `api_faces` | Stored face image files |
| `api_building_models` | Uploaded building model files |
| `api_data_protection` | ASP.NET Core Data Protection keys for the API |
| `web_data_protection` | ASP.NET Core Data Protection keys for the Web application |

Back up persistent volumes regularly. Protect backups because they may contain personal and biometric information.

## Security notes

- Keep `.env` private and never commit it to source control.
- Use strong, unique database, JWT, and administrator passwords.
- Restrict access to the Docker host and its published ports.
- Use HTTPS and an appropriately configured reverse proxy before exposing the application to the public internet.
- Protect database and volume backups, especially biometric data.
- Review and test configuration changes before deploying them to a production environment.
