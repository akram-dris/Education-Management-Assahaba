# ⚙️ Education Management Assahaba Backend

This directory contains the core logic of the Education Management Assahaba, built with **.NET 10** following **Clean Architecture** principles.

## 🏗️ Architecture

The backend is structured to ensure maintainability and testability:

1.  **Domain**: Core entities, enums, and domain logic. No external dependencies.
2.  **Application**: Use cases, MediatR commands/queries, and interfaces for infrastructure.
3.  **Infrastructure**: Implementation of persistence (EF Core), file storage, and external services.
4.  **API**: ASP.NET Core Web API controllers, middleware, and authentication.

### 🛡️ Core Features
*   **Global Soft Delete**: All entities inherit from a base `Entity` class and are hidden instead of physically deleted.
*   **Erasing students**: 30 days after a student account was deleted, `StudentEraser` removes everything about the student for good, with their files.
*   **Automated Auditing**: `CreatedAt`, `CreatedBy`, `LastModifiedAt`, and `LastModifiedBy` are handled automatically by the `ApplicationDbContext`.
*   **CQRS Pattern**: Clear separation between Read and Write operations using MediatR.

## 🚀 Running Locally

### Configuration
1.  Copy `.env.example` to `QuranSchool.API/.env`. The values work on your own computer.
2.  Start the database with `docker compose up -d postgres`, or change `DEFAULT_CONNECTION` to use another one.

### Commands
*   **Build**: `dotnet build`
*   **Run**: `dotnet run --project QuranSchool.API`
*   **Test**: `dotnet test`
*   **Add Migration**: 
    ```bash
    dotnet ef migrations add <Name> --project QuranSchool.Infrastructure --startup-project QuranSchool.API
    ```

## 🧪 Testing Strategy
*   **Unit Tests**: Focus on business rules in `Domain` and `Application`.
*   **Integration Tests**: Test the full stack from API to Database using `BaseIntegrationTest`.

## 📚 API Endpoints
Once the API is running in development, open its interactive documentation at `http://localhost:5102/scalar`.
