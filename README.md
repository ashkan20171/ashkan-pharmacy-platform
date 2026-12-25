# Ashkan Pharmacy

### Modern Pharmacy Management & E-Commerce Platform

A full-stack pharmacy platform designed to bring pharmacy operations, inventory management, prescription workflows, and online shopping together in one modern and extensible system.

**Ashkan Pharmacy** demonstrates practical software engineering across frontend development, backend architecture, database design, security, testing, and deployment automation.

---

## Project Overview

Ashkan Pharmacy is an evolving pharmacy management and e-commerce solution built with a modern web technology stack.

The platform aims to streamline pharmacy operations while providing a responsive shopping experience for customers and dedicated workspaces for pharmacists and administrators.

The system supports Persian and English interfaces, including RTL/LTR layout handling.

## Technology Stack

| Layer | Technologies |
|---|---|
| Frontend | Next.js 15, React 19 |
| Backend | ASP.NET Core Web API |
| Language | C# / JavaScript |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core |
| Authentication | JWT-based authentication |
| API Architecture | RESTful APIs |
| Web Server | Nginx |
| Containers | Docker, Docker Compose |
| CI/CD | GitHub Actions |
| Testing | Node.js automated tests, Playwright test setup |

## Key Features

### Pharmacy Management
- Product and medicine catalog management
- Inventory and stock monitoring
- Batch and expiration-date tracking
- Low-stock and expiration alerts
- Purchasing and supplier workflows

### E-Commerce
- Product browsing, search, and filtering
- Shopping cart and wishlist
- Checkout and order management
- Coupon and discount support

### Prescription Management
- Prescription submission workflows
- Prescription review and pharmacist approval
- Prescription-related file handling
- Restrictions on purchasing prescription-required products before approval

### Administration & Operations
- Role-based access control
- Administrator and pharmacist dashboards
- Order and inventory management
- Accounting-related workflows

### Internationalization
- Persian and English language support
- RTL and LTR layout support
- Extensible localization architecture

### Security & Infrastructure
- JWT-based authentication
- Reverse proxy architecture with Nginx
- HTTPS and security headers
- Health-check endpoints
- Structured JSON logging
- Persistent storage configuration
- Production deployment configuration

## Architecture

```text
                    Client Browser
                          |
                          v
                   Nginx Reverse Proxy
                          |
                 +--------+--------+
                 |                 |
                 v                 v
           Next.js Frontend   ASP.NET Core API
                                   |
                                   v
                            Entity Framework Core
                                   |
                                   v
                              SQL Server
```

The application is organized to separate the frontend, API, infrastructure, and persistence concerns.

## Quality Engineering

The project includes automated regression and source-integrity checks, deployment validation, and browser-test infrastructure.

Engineering priorities include:

- Clean Code principles
- Separation of concerns
- Maintainable architecture
- Secure handling of sensitive data
- Automated regression testing
- CI workflow integration
- Controlled deployment and recovery procedures

## Project Structure

```text
ashkan-pharmacy/
├── app/                         # Next.js application
├── backend/
│   └── src/
│       └── Ashkan.Pharmacy.Api/
├── deploy/
│   └── nginx/
├── scripts/                     # Deployment and validation scripts
├── tests/                       # Automated tests
├── .github/
│   └── workflows/               # CI workflows
├── docker-compose.yml
├── docker-compose.production.yml
└── README.md
```

## Getting Started

### Prerequisites

- Node.js (compatible with the project configuration)
- .NET 10 SDK
- Microsoft SQL Server
- Docker Desktop (optional, for containerized deployment)

### Frontend

```bash
npm install
npm run dev
```

### Backend

```bash
dotnet restore
dotnet run --project backend/src/Ashkan.Pharmacy.Api/Ashkan.Pharmacy.Api.csproj
```

Configure the database connection and required environment variables before running the application.

Refer to the deployment documentation for production configuration.

## Production & Deployment

The repository includes a production-oriented deployment setup featuring:

- Docker Compose production topology
- Nginx reverse proxy
- HTTPS configuration
- Environment validation
- Health checks
- Persistent application and database storage
- Backup and recovery guidance

**Important:** Production deployment requires environment-specific secrets, valid TLS certificates, and a reviewed and applied EF Core migration baseline. A complete production go-live has not yet been verified.

## Current Development Status

**Status: Active Development**

The core platform, application modules, automated quality checks, and deployment foundations are under active development.

Some integrations and production validation steps remain outstanding, including:

- Final EF Core migration generation and database schema validation
- Real payment gateway integration
- Production email/SMS provider configuration
- Licensed Stimulsoft reporting integration
- Full production environment and end-to-end verification

The repository does not claim these pending integrations are already operational.

## Engineering Goals

Ashkan Pharmacy is being developed with a focus on:

- Scalable and maintainable application architecture
- Reliable business workflows
- Secure API development
- Modern and accessible user interfaces
- Automated quality assurance
- Deployment readiness
- Internationalization and localization

## Author

**Ashkan**

Software Engineering Project

GitHub: [Add your GitHub profile URL]

LinkedIn: [Add your LinkedIn profile URL]

## License

Choose and add an appropriate open-source or proprietary license before public distribution.

---

*Built with a focus on modern software engineering, maintainability, and real-world business workflows.*
