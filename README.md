# FaceIdManager

**FaceIdManager** is a facial-recognition-based access management system for managing employees, biometric face data, buildings, access points, permissions, and access events.

The project uses a web application, a REST API, and a separate Python computer-vision service. PostgreSQL stores application data, while Docker Compose provides a reproducible way to run the services together.

> **Project status:** This README describes the current project structure and implemented components. Hardware integrations and production deployment details should be treated as environment-dependent unless explicitly configured.

## Table of contents

- [Features](#features)
- [Architecture](#architecture)
- [Technology stack](#technology-stack)
- [Project structure](#project-structure)
- [Requirements](#requirements)
- [Getting started](#getting-started)
- [Environment configuration](#environment-configuration)
- [Docker commands](#docker-commands)
- [Docker deployment guide](DOCKER.md)
- [Data persistence](#data-persistence)
- [Face analysis service](#face-analysis-service)
- [3D building models](#3d-building-models)
- [Security notes](#security-notes)
- [Roadmap](#roadmap)
- [License](#license)

## Features

- **Authentication and authorization** — JWT-based API authentication and cookie-based authentication in the web application.
- **Role-based access** — role-aware access to application functionality.
- **Employee and account management** — manage employee profiles and accounts.
- **Face data management** — register and manage biometric face data.
- **Face analysis** — detect faces and generate face embeddings through the Python service.
- **Building management** — manage buildings and their access points.
- **Access permissions** — assign employee permissions for access points.
- **Access logs** — record and review access events and their statuses.
- **Virtual access controller** — demonstrate access-control flows without physical door hardware.
- **3D building visualization** — display building models and associate model nodes with access points.
- **Dashboard and notifications** — provide an overview of system activity and user notifications.

## Architecture

FaceIdManager consists of three application services and a database:

| Component | Responsibility |
|---|---|
| `FaceIdManager.Web` | Blazor web interface and user interaction |
| `FaceIdManager.Api` | ASP.NET Core REST API, application logic, authentication, authorization, and data access |
| `FaceIdManager.Python` | FastAPI service for face detection and embedding generation |
| PostgreSQL | Persistent relational data storage |
| pgvector | Vector storage and similarity-search support for embeddings |

### Service communication

- The browser communicates with the **Web** application.
- The **Web** application sends authenticated requests to the **API**.
- The **API** communicates with **PostgreSQL**.
- The **API** sends face-analysis requests to the **Python** service.
- Docker Compose places the services on a shared internal network.

## Technology stack

| Area | Technologies |
|---|---|
| Backend | C#, ASP.NET Core 10, Entity Framework Core |
| Web application | Blazor, JavaScript, Bootstrap |
| Database | PostgreSQL 16, pgvector |
| Computer vision | Python, FastAPI, InsightFace, ONNX Runtime, OpenCV |
| 3D models | GLB/glTF, SharpGLTF |
| Infrastructure | Docker, Docker Compose |

## Project structure

```text
FaceIdManager/
├── FaceIdManager.Api/       # ASP.NET Core REST API
├── FaceIdManager.Web/       # Blazor web application
├── FaceIdManager.Python/    # Python face-analysis service
├── docker-compose.yml       # Compose configuration using Docker Hub images
├── docker-compose.build.yml # Compose configuration for local image builds
├── DOCKER.md                # Detailed Docker deployment guide
├── .dockerignore
├── .gitignore
├── .env.example             # Example environment configuration
└── README.md
```

The API and Web projects contain their own Dockerfiles. The Python service has a separate Dockerfile in `FaceIdManager.Python/`.

## Requirements

For the Docker-based setup, install:

- Docker Engine
- Docker Compose plugin
- Git

The application is configured to use the following host ports by default:

| Service | Default URL |
|---|---|
| Web application | `http://localhost:5191` |
| REST API | `http://localhost:5190` |

The ports can be changed through the environment variables described below.

## Getting started

### 1. Clone the repository

```bash
git clone https://github.com/maksymborminskyi-oss/FaceIdManager.git
cd FaceIdManager
```

### 2. Create the environment file

Copy the example configuration:

```bash
cp .env.example .env
```

Open `.env` and replace all placeholder values. Use strong, unique secrets and passwords. Do not commit `.env` to source control.

### 3. Pull the Docker images

The prebuilt application images are published on Docker Hub. Pull them with:

```bash
docker compose pull
```

### 4. Start the application

```bash
docker compose up -d
```

### 5. Check service status

```bash
docker compose ps
```

View service logs:

```bash
docker compose logs -f
```

### 6. Open the application

Open the Web application in your browser:

```text
http://localhost:5191
```

The API is exposed on:

```text
http://localhost:5190
```

The API root may not provide a web page. Use the application's configured API routes when checking API functionality.

### Initial administrator

The API can create an initial administrator using the `BOOTSTRAP_ADMIN_*` environment variables. Configure these values in `.env` before the first application initialization. Use a strong password and do not publish it.

## Environment configuration

The `.env.example` file documents the environment variables consumed by Docker Compose.

| Variable | Description |
|---|---|
| `POSTGRES_DB` | PostgreSQL database name |
| `POSTGRES_USER` | PostgreSQL application user |
| `POSTGRES_PASSWORD` | PostgreSQL application user's password |
| `JWT_SECRET_KEY` | Secret key used to sign JWT tokens |
| `WEB_PORT` | Host port mapped to the Web container |
| `API_PORT` | Host port mapped to the API container |
| `BOOTSTRAP_ADMIN_USERNAME` | Initial administrator username |
| `BOOTSTRAP_ADMIN_EMAIL` | Initial administrator email |
| `BOOTSTRAP_ADMIN_FIRST_NAME` | Initial administrator first name |
| `BOOTSTRAP_ADMIN_LAST_NAME` | Initial administrator last name |
| `BOOTSTRAP_ADMIN_PASSWORD` | Initial administrator password |

Use the supplied `.env.example` as the source of truth for variable names. Replace every `CHANGE_ME` value before starting the application.

## Docker commands

Start services in the background:

```bash
docker compose up -d
```

Stop and remove containers and the Compose network:

```bash
docker compose down
```

Pull the latest published images:

```bash
docker compose pull
```

Update and recreate services using the latest images:

```bash
docker compose pull
docker compose up -d
```

Build images locally from source:

```bash
docker compose -f docker-compose.build.yml up -d --build
```

Follow logs for one service:

```bash
docker compose logs -f api
docker compose logs -f web
docker compose logs -f python
docker compose logs -f db
```

Restart one service:

```bash
docker compose restart api
```

> **Important — persistent data:** Do not use `docker compose down -v` unless you intentionally want to delete the Compose-managed volumes. The volumes contain the PostgreSQL database and other persistent application data.

## Docker deployment

For detailed instructions on running, configuring, updating, and building FaceIdManager with Docker, see the [Docker deployment guide](DOCKER.md).

## Data persistence

The Docker Compose configuration uses named volumes for persistent data:

| Volume | Purpose |
|---|---|
| `postgres_data` | PostgreSQL database files |
| `insightface_models` | Cached InsightFace model files |
| `api_faces` | Stored face image files |
| `api_building_models` | Uploaded building model files |
| `api_data_protection` | ASP.NET Core Data Protection keys for the API |
| `web_data_protection` | ASP.NET Core Data Protection keys for the Web application |

Back up persistent volumes regularly. Protect backups because they may contain personal and biometric information.

## Face analysis service

The Python service is implemented with FastAPI and uses InsightFace and ONNX Runtime for computer-vision processing.

The service provides these documented endpoints:

| Method | Endpoint | Purpose |
|---|---|---|
| `GET` | `/health` | Service health check |
| `POST` | `/api/faces/analyze` | Analyze an image and return detected-face information and embeddings |

The face-analysis endpoint accepts JPEG and PNG images. The current application configuration limits uploaded face images to 5 MB.

The Python service is intended to be called by the API over the internal Docker network. Its container exposes port `8000` to other services in that network.

## 3D building models

The application supports GLB building models for 3D visualization and access-point representation.

The model metadata conventions used by the application include:

- `fim_building_code` — identifies the building associated with the model.
- `fim_schema_version` — model metadata schema version; currently `1`.
- `fim_type` — identifies special nodes; access-point nodes use `access_point`.
- Access-point node metadata includes its code, name, floor, and enabled state.

A model must follow the application's metadata conventions to associate its 3D nodes with configured access points.

## Security notes

Before exposing the application beyond a local development environment:

- Replace every placeholder secret and password in `.env`.
- Keep `.env`, private keys, database backups, biometric images, and uploaded models out of the Git repository.
- Use HTTPS and secure reverse-proxy configuration.
- Restrict database and internal service ports from public access.
- Use strong administrator credentials and change default credentials where applicable.
- Restrict access to biometric data and protect backups.
- Review authentication, authorization, retention, and consent requirements applicable to your deployment.

JWT authentication is used for API access. The Web application uses cookie authentication and communicates with the API using its authenticated session context.

## Roadmap

Potential areas for future development include:

- Integration with physical access-control devices.
- Integration with real cameras and camera streams.
- Expanded operational analytics and monitoring.
- Additional deployment and backup documentation.
- Further improvements to access-event reporting.

Items in this section are potential future improvements, not a claim that they are already implemented.

## License

No license has been specified for this repository yet. Unless and until a license is added, all rights are reserved by the copyright holder. Add a `LICENSE` file if you decide to distribute the project under an open-source license.
