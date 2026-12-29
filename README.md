# 🕌 Education Management Assahaba

[![.NET CI](https://github.com/Pryassin/Education-Management-Assahaba/actions/workflows/dotnet.yml/badge.svg?branch=dev)](https://github.com/Pryassin/Education-Management-Assahaba/actions/workflows/dotnet.yml)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-blue.svg)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![React 19](https://img.shields.io/badge/React-19-61DAFB.svg?logo=react&logoColor=black)](admin/README.md)
[![PostgreSQL 17](https://img.shields.io/badge/PostgreSQL-17-4169E1.svg?logo=postgresql&logoColor=white)](docs/database_schema.md)
[![License](https://img.shields.io/badge/License-MIT-yellow.svg)](#-license)

The server and the admin website of a Quran school. They manage people, classes, homework, grades, attendance,
schedules and news.

Students, teachers and parents use the [mobile app](https://github.com/Pryassin/quran-school-app). Admins use the
website in this project.

**Status:** ready for a first trial at the school.

## 🧩 How it fits together

```mermaid
flowchart LR
    A["Mobile app<br/>Flutter"] -->|HTTPS| C["Server<br/>.NET API"]
    B["Admin website<br/>React"] -->|HTTPS| C
    C --> D[("PostgreSQL")]
    C --> E["Uploaded files"]
```

The server checks every permission itself. The app and the website only show or hide things for comfort.

## ✨ Features

### Admins, on the website
- **People:** create accounts, change contact details and passwords, link parents to their children
- **School:** classes, subjects, who teaches what, weekly lessons and news
- **Requests:** parent agreements and account deletion requests
- **Activity log:** what admins changed, and when
- English and French, light and dark mode

### Teachers, students and parents, through the app
- **Teachers** give homework with files, grade it with feedback, and mark or correct attendance
- **Students** send answers with text, photos and PDFs, and follow their grades, attendance and schedule
- **Parents** follow each of their children

### Privacy
- A parent has to agree before their child gets an account, and can withdraw later
- Everything about a student is erased 30 days after their account was deleted
- Parents only see their own children, and teachers only their own groups

### Security
- Roles are checked on every request
- Rules for strong passwords, and a pause after too many wrong ones
- Sessions that the server can end
- Limits on requests, and checks on uploaded files

## 🛠️ Technology

| Part | Technology |
| :--- | :--- |
| **Server** | .NET 10, ASP.NET Core, Clean Architecture, CQRS with MediatR |
| **Database** | PostgreSQL 17, Entity Framework Core |
| **Admin website** | React 19, TypeScript, Vite |
| **Tests** | xUnit, FluentAssertions and Testcontainers; Vitest for the website |
| **Online** | Docker, Caddy (HTTPS), daily backups |
| **Checks** | GitHub Actions, on every push to `dev` and `main` and every pull request |

## 🚥 Getting started

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0),
[Docker](https://www.docker.com/) and [Node.js](https://nodejs.org/) 24.

**1. Get the project.** Development happens on `dev`.

```bash
git clone -b dev https://github.com/Pryassin/Education-Management-Assahaba.git
cd Education-Management-Assahaba/backend
```

**2. Start the database and the server**

```bash
cp .env.example QuranSchool.API/.env      # settings for your computer
docker compose up -d postgres
dotnet run --project QuranSchool.API
```

The server creates the tables and a first account named `admin` by itself. The password for development is in
`QuranSchool.Infrastructure/Persistence/DbInitializer.cs`. It is refused online.

The server runs at `http://localhost:5102`, and its interactive documentation is at `http://localhost:5102/scalar`.

**3. Start the admin website**, in a second terminal

```bash
cd Education-Management-Assahaba/admin
npm install
npm run dev
```

Open the address it prints, and log in as `admin`.

**4. Start the mobile app** by following [its README](https://github.com/Pryassin/quran-school-app/tree/dev#readme).

## 🧪 Tests

```bash
dotnet test backend/QuranSchool.slnx      # Docker has to run, for a real test database

cd admin
npm test
npm run build
```

## 🌍 Put it online

Everything is in [`deploy/`](deploy/README.md): the start, updates, backups, and what to do when something goes wrong.
It needs a server with Docker and a domain name.

## 📂 Project structure

```text
.
├── backend/                          # Server
│   ├── QuranSchool.API               # Controllers, settings and start
│   ├── QuranSchool.Application       # Use cases and rules
│   ├── QuranSchool.Domain            # Entities
│   ├── QuranSchool.Infrastructure    # Database, files and logins
│   ├── QuranSchool.UnitTests
│   └── QuranSchool.IntegrationTests  # With a real database
├── admin/                            # Admin website
├── deploy/                           # Setup of the online server, and backups
├── docs/                             # Requirements, architecture and API
└── .github/                          # Automatic checks and updates
```

## 📖 Documentation

- [Server](backend/README.md), [admin website](admin/README.md) and [online setup](deploy/README.md)
- [Architecture](docs/backend_architecture.md), [API](docs/api_specification.md) and
  [database](docs/database_schema.md)
- [All documents](docs/README.md)

## 🤝 Contributing

- Work on `dev`. `main` only receives versions that are ready, through a pull request.
- Add tests, including for what must be refused.
- Use invented people only in tests and examples.
- Never commit `.env` files, passwords or keys.

## 📄 License

This project is licensed under the MIT License.
