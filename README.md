# .NET 10 Minimal API with GitHub Actions CI/CD

![CI](https://github.com/TahaAsefnia/github-actions-lab/actions/workflows/ci.yml/badge.svg)

A small ASP.NET Core (.NET 10) Minimal API used to practice a complete CI/CD pipeline: formatting check, automated tests with coverage, CodeQL security analysis, a multi-architecture Docker image and publishing to GitHub Container Registry (GHCR).

## Table of Contents

- [Features](#features)
- [API endpoints](#api-endpoints)
- [Requirements](#requirements)
- [Run locally](#run-locally)
- [Run the tests](#run-the-tests)
- [Code style](#code-style)
- [Run with Docker](#run-with-docker)
- [CI/CD pipeline](#cicd-pipeline)
- [Use the published image](#use-the-published-image)
- [Project structure](#project-structure)
- [Configuration](#configuration)

## Features

- Minimal API with two endpoints (`/health` and `/calculate`).
- Integration tests with xUnit and `WebApplicationFactory`.
- Multi-stage `Dockerfile`; the final image runs as a non-root user.
- GitHub Actions pipeline split into a **quality gate** job and a **build and push** job.
- Code analysis with CodeQL and a dependency vulnerability scan.
- Multi-platform image (`linux/amd64` and `linux/arm64`) published to GHCR.

## API endpoints

| Method | Path                   | Description                    | Example response       |
| ------ | ---------------------- | ------------------------------ | ---------------------- |
| GET    | `/health`              | Health check                   | `{"status":"healthy"}` |
| GET    | `/calculate?a=10&b=20` | Returns the sum of `a` and `b` | `{"result":30}`        |

Both `a` and `b` are required integers. If one is missing or is not a number, the API returns `400 Bad Request`.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Git](https://git-scm.com/)
- [Docker](https://www.docker.com/) (only for running the container)

## Run locally

```bash
git clone https://github.com/TahaAsefnia/github-actions-lab.git
cd github-actions-lab
dotnet run --project src/Api --launch-profile http
```

The API starts on **http://localhost:5146**. Try it:

```bash
curl http://localhost:5146/health
curl "http://localhost:5146/calculate?a=10&b=20"
```

## Run the tests

The repository has a solution file (`GitHubActions.slnx`), so you can run everything from the root folder:

```bash
dotnet test
```

With code coverage (the same command the pipeline uses):

```bash
dotnet test --configuration Release --collect:"XPlat Code Coverage" --results-directory ./TestResults
```

## Code style

Formatting rules are defined in `.editorconfig` (LF line endings, 4 spaces, UTF-8). `.gitattributes` makes Git keep LF line endings.

The pipeline fails if the code is not formatted. Check and fix locally with:

```bash
dotnet format --verify-no-changes   # check only
dotnet format                       # fix automatically
```

## Run with Docker

Build and run the image:

```bash
docker build -t dotnet-api .
docker run --rm -p 8080:8080 dotnet-api
```

Then open **http://localhost:8080/health**.

The Dockerfile has two stages:

1. **build**: uses the .NET SDK image to restore and publish the app.
2. **final**: uses the smaller ASP.NET runtime image, copies the published output and runs as the non-root `app` user on port `8080`.

## CI/CD pipeline

The workflow is defined in [`.github/workflows/ci.yml`](.github/workflows/ci.yml).

### Triggers

| Event               | Condition               |
| ------------------- | ----------------------- |
| `push`              | branch `main`           |
| `pull_request`      | target branch `main`    |
| `workflow_dispatch` | manual run              |

### Job 1: Quality Gate

| Step                 | What happens                                                           |
| -------------------- | ---------------------------------------------------------------------- |
| Setup                | Checkout, install .NET 10, `dotnet restore`                            |
| Verify formatting    | `dotnet format --verify-no-changes`                                    |
| Run tests            | `dotnet test` in Release mode with code coverage                       |
| Upload coverage      | Saves the coverage results as the `coverage-report` artifact           |
| CodeQL               | Initializes CodeQL for C# (`build-mode: none`) and runs the analysis   |
| Scan dependencies    | `dotnet list package --vulnerable --include-transitive` (prints a report in the log; it does not fail the build) |

### Job 2: Build and Push Docker Image

This job starts only if the quality gate passes (`needs: quality-gate`).

| Step                  | What happens                                                          |
| --------------------- | --------------------------------------------------------------------- |
| Setup                 | Checkout, QEMU (for arm64) and Docker Buildx                          |
| Build images          | Builds `linux/amd64` and `linux/arm64` images tagged with the commit SHA |
| Test image            | Starts the amd64 container and calls `/health` (up to 15 tries, 2 seconds apart). The job fails if it never becomes healthy |
| Login and push        | On `main` only: logs in to GHCR and pushes both images              |
| Publish manifest      | Creates one multi-platform image with the tags `<sha>` and `latest`  |
| Verify and cleanup    | Inspects the published manifest and logs out from GHCR               |

Images are published only for pushes (or manual runs) on the `main` branch. Pull requests build and test the images but do not publish them.

### Image tags

| Tag                           | Meaning                              |
| ----------------------------- | ------------------------------------ |
| `<commit-sha>`                | Multi-platform image for that commit |
| `latest`                      | Newest build from `main`             |
| `<sha>-amd64` / `<sha>-arm64` | Single-architecture images           |

## Use the published image

```bash
docker pull ghcr.io/tahaasefnia/github-actions-lab:latest
docker run --rm -p 8080:8080 ghcr.io/tahaasefnia/github-actions-lab:latest
```

The image name must be lowercase. If the package is private, log in first:

```bash
echo <YOUR_TOKEN> | docker login ghcr.io -u TahaAsefnia --password-stdin
```

## Project structure

```
.
├── .github/
│   └── workflows/
│       └── ci.yml               # CI/CD pipeline
├── src/
│   └── Api/
│       ├── Program.cs           # endpoints
│       ├── Api.csproj
│       ├── appsettings.json
│       └── Properties/launchSettings.json
├── tests/
│   └── api.Tests/
│       ├── ProgramTests.cs      # endpoint tests
│       └── api.Tests.csproj
├── GitHubActions.slnx           # solution file
├── Dockerfile
├── .dockerignore
├── .editorconfig                # code style rules
├── .gitattributes               # line ending rules
└── .gitignore
```

## Configuration

| Setting                | Where                                    | Default                 |
| ---------------------- | ---------------------------------------- | ----------------------- |
| Listening URL (local)  | `src/Api/Properties/launchSettings.json` | `http://localhost:5146` |
| Listening URL (Docker) | `ASPNETCORE_URLS` in `Dockerfile`        | `http://+:8080`         |
| Log levels             | `src/Api/appsettings.json`               | `Information`           |
