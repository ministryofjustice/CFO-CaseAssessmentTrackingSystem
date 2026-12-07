# CFO Case Assessment Tracking System (CATS)
[![Ministry of Justice Repository Compliance Badge](https://github-community.service.justice.gov.uk/repository-standards/api/CFO-CaseAssessmentTrackingSystem/badge?style=flat)](https://github-community.service.justice.gov.uk/repository-standards/CFO-CaseAssessmentTrackingSystem)
[![Docker Repository on ghcr](https://img.shields.io/badge/ghcr.io-repository-2496ED.svg?logo=docker)](https://ghcr.io/ministryofjustice/hmpps-cfo-cats)
[![Pipeline](https://github.com/ministryofjustice/CFO-CaseAssessmentTrackingSystem/actions/workflows/pipeline.yml/badge.svg?branch=main)](https://github.com/ministryofjustice/CFO-CaseAssessmentTrackingSystem/actions/workflows/pipeline.yml)
[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)

## Contents

- [About this project](#about-this-project)
  - [External dependencies](#external-dependencies)
  <!-- - [Infrastructure](#infrastructure) -->

- [Get started](#get-started)
  - [Prerequisites](#prerequisites)

- [Usage](#usage)
  - [Running the application locally](#running-the-application-locally)
  - [Build automation with Cake](#build-automation-with-cake)

## About this project

HMPPS Creating Future Opportunities (CFO) uses the Case Assessment and Tracking System (CATS) to support delivery of [CFO Evolution](https://www.CreatingFutureOpportunities.gov.uk), a programme funded externally to deliver rehabilitative services with offenders in custody and the community. Approx. 600 users (100 concurrent) from non-government organisations use CATS to record work performed with offenders, creating an evidence base that supports performance management, payments to providers, ongoing research and audits from external bodies.

It is built using [ASP.NET](https://dotnet.microsoft.com/en-us/apps/aspnet) (for cross-platform development), and relies on the following technologies:
* C#
* Blazor Server & [MudBlazor](https://mudblazor.com/) (UI framework & components)
* Entity Framework Core & Microsoft SQL Server, with [SQL Project](https://learn.microsoft.com/en-us/sql/tools/sql-database-projects/sql-database-projects) for schema management
* [Quartz](https://www.quartz-scheduler.net/) (background jobs)
* [Rebus](https://github.com/rebus-org/Rebus) with RabbitMQ (messaging/outbox)
* [.NET Aspire](https://learn.microsoft.com/en-us/dotnet/aspire/) (local orchestration)

### External dependencies
This solution is dependent on:
- [CFO Data Management System (DMS)](https://github.com/ministryofjustice/CFO-DataManagementSystem) for information sourced from the National Offender Management Information System (NOMIS) via Offloc, and nDelius via the cfoextract. DMS aggregates this information and exposes it to CATS via the DMS API.

<!-- ### Infrastructure

This service is deployed to the [MoJ Cloud Platform](https://user-guide.cloud-platform.service.justice.gov.uk) using the shared [generic-service Helm chart](https://github.com/ministryofjustice/hmpps-helm-charts/tree/main/charts/generic-service), see [`helm_deploy`](helm_deploy/) for configuration. -->

## Get started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://docs.docker.com/engine/install/)
- **Visual Studio Code users**:
    - [C# Dev Kit Extension](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit)
    - [Aspire Extension (& CLI)](https://marketplace.visualstudio.com/items?itemName=microsoft-aspire.aspire-vscode)

## Usage

### Running the application locally
The recommended way to run and debug the application is using .NET Aspire.
- **Using Visual Studio Code**: open the project and press `F5`, selecting the *Default Configuration*.
- **Using Visual Studio or other IDEs**: From the debug configuration dropdown, select `Cats.AppHost` and start the application.

On startup, Aspire automatically applies the [CatsDb SQL Project](src/Database/CatsDb/) schema to the local SQL Server container before starting the application. The [Database Seeding](src/DatabaseSeeding/) project seeds any required reference data.

### AWS Emulator for local SNS/SQS development

The optional Aspire resource builds the official AWS Emulator Linux package in Docker. Enable it by setting `Features__AwsEmulator__Enabled=true` in the AppHost environment before starting Aspire; set `Features__AwsEmulator__Port` to change the default port `9297`. The resource is only added during local runs, not publishing. Docker, AWS CLI v2 and Python 3 are required for the commands below.

For example, from a macOS/Linux terminal, with no standalone emulator using the port:

```bash
Features__AwsEmulator__Enabled=true dotnet run --project src/Aspire/Cats.AppHost/Cats.AppHost.csproj
```

In PowerShell, set `$env:Features__AwsEmulator__Enabled = "true"` before starting the AppHost.

The emulator is **not** a replacement for the CATS message transport: CATS still publishes to and consumes from RabbitMQ. It has no SNS/SQS adapter, and its S3 configuration is unchanged. The commands below target only the emulator; do not set global AWS endpoint or credentials variables for the application.

The emulator stores per-run credentials and a certificate under `~/.cats/aws-emulator/<port>/` and keeps its resources only in memory. Treat the credentials as secrets. The emulator generates new credentials and a certificate on restart. The included CLI wrapper isolates AWS configuration and credentials, verifies TLS and uses `us-east-1` for the local emulator:

```bash
bash src/Aspire/Cats.AppHost/AwsEmulator/aws-local.sh sts get-caller-identity
bash src/Aspire/Cats.AppHost/AwsEmulator/aws-local.sh sns list-topics
bash src/Aspire/Cats.AppHost/AwsEmulator/smoke-test.sh
```

Set `CATS_AWS_EMULATOR_PORT` for these commands if the Aspire port differs from `9297`. The smoke test creates and removes its own topic and queue and checks filtered SNS-to-SQS delivery.

On Aspire startup, `aws-emulator-setup` waits for the emulator and creates the `cats-integration-events` SNS topic and five queues (`cats-overnight-service`, `cats-tasks-service`, `cats-payment-service`, `cats-document-service` and `cats-telemetry-service`). Their filters use the `eventName` SNS message attribute. The queue names and event names are a provisional local example in [local-topology.json](src/Aspire/Cats.AwsEmulatorSetup/local-topology.json), based on the earlier messaging prototype; they are not derived from current Rebus registrations and may be changed or removed as the AWS design evolves. SNS delivers raw messages, and each queue has a policy allowing that topic to send to it. Check the setup resource's Aspire logs if provisioning fails. Restart the setup resource after an emulator restart to recreate the in-memory topology.

To provision a standalone emulator or run the .NET fan-out verification (replace `9297` if necessary):

```bash
export CATS_AWS_EMULATOR_ENDPOINT=https://127.0.0.1:9297
export CATS_AWS_EMULATOR_FILES="$HOME/.cats/aws-emulator/9297"
dotnet run --project src/Aspire/Cats.AwsEmulatorSetup/Cats.AwsEmulatorSetup.csproj
dotnet run --project src/Aspire/Cats.AwsEmulatorSetup/Cats.AwsEmulatorSetup.csproj -- --verify
```

In PowerShell, use `$env:CATS_AWS_EMULATOR_ENDPOINT` and `$env:CATS_AWS_EMULATOR_FILES` instead. The verification creates isolated resources, provisions twice, tests every configured event against matching and nonmatching subscriptions, and deletes its resources. It does not consume application queues. The setup process uses emulator-only credentials and scoped certificate trust, without affecting S3 or other HTTPS connections.

The local topology is not an agreed or deployed AWS contract. A future SNS/SQS transport must agree event naming and serialization and handle per-instance CATS broadcasts, retries, visibility, dead-lettering, duplicate delivery, ordering and payment single-active semantics. Validate IAM, queue policies and delivery on AWS: the emulator does not faithfully enforce IAM or reproduce every AWS behavior. `SSL_CERT_FILE` alone may not establish .NET trust on macOS; do not disable certificate validation.

For standalone use, instead of the Aspire resource:

```bash
docker build -t cats-aws-emulator:1.0.583 src/Aspire/Cats.AppHost/AwsEmulator
mkdir -p "$HOME/.cats/aws-emulator"
docker run --rm --name cats-aws-emulator --memory=2g --memory-swap=2g \
  -p 127.0.0.1:9297:9297 \
  -v "$HOME/.cats/aws-emulator:/home/emulator/.aws/emulator" \
  cats-aws-emulator:1.0.583 -p 9297
```

On Linux, add `--user "$(id -u):$(id -g)"` to `docker run` so generated files belong to your user. Stop the standalone container (`docker stop cats-aws-emulator`) before enabling the Aspire resource on the same port. Emulator telemetry is enabled by default; see the [AWS Emulator documentation](https://docs.aws.amazon.com/emulator/latest/userguide/getting-started-docker.html) for telemetry and security details.

### Build automation with Cake

This repository includes a file-based Cake script at `cake.cs`. Run it from the repository root with:

```bash
dotnet cake.cs
```

By default this runs the `Publish` target with the `Release` configuration. The full target chain is:

`Clean -> Restore -> Build -> Test -> Publish`

You can run a specific target or change the configuration by passing arguments to the script:

```bash
# Build without publishing
dotnet cake.cs --target=Build

# Run tests
dotnet cake.cs --target=Test

# Publish using Debug configuration
dotnet cake.cs --target=Publish --configuration=Debug
```

Available targets:

- `Clean`
- `Restore`
- `Build`
- `Test`
- `Publish`

The `Publish` target writes output to:

- `artifacts/Server.UI`
- `artifacts/DatabaseSeeding`
- `artifacts/CatsDb.dacpac`