# Seyara Perfume QA Automation Testing

This is the QA automation testing suite for the Seyara Perfume e-commerce web application.

## Tech Stack
- **C# & .NET 9.0**
- **NUnit**
- **Playwright** (via `Microsoft.Playwright.NUnit`)
- **Microsoft.Data.SqlClient** (for direct SQL Server database assertions)

## Requirements & Setup
1. **Seyara E-commerce Website**: Must be running locally at `http://localhost:5067`.
2. **LocalDB database**: `Server=(localdb)\MSSQLLocalDB;Database=SeyaraPerfumeDb` must be active.
3. **Database Check Constraint**: The `CK_ProductSizes_StockQuantity` CHECK constraint (`CHECK (StockQuantity >= 0)`) must be applied to the `ProductSizes` table to prevent stock from going negative when out-of-stock items are processed (added safely in our SQL migration/setup scripts).

## How to Install and Run Tests

Run the following commands in order inside the solution directory or target test project:

```powershell
# Navigate to the test project (if running from root)
cd SeyaraPerfume.Tests

# Add Playwright, NUnit, and SqlClient dependencies (Optional: already added to the .csproj)
dotnet add package Microsoft.Playwright.NUnit
dotnet add package Microsoft.Playwright
dotnet add package Microsoft.Data.SqlClient

# Build the project
dotnet build

# Install Playwright browser drivers (uses net9.0 to match target framework)
pwsh bin/Debug/net9.0/playwright.ps1 install

# Execute NUnit automation tests
dotnet test
```

## Folder Structure
- `/Pages`: Page Object Model class definitions for customer and admin portals.
- `/Tests`: Smoke tests, end-to-end customer order flows, administrative order management, and database stock updates.
- `/Helpers`: Database connection wrapper for executing transactional verification queries.
- `/Screenshots`: Failure screenshots will be automatically saved here.
