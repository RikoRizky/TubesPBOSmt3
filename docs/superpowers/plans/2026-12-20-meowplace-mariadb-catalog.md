# MeowPlace MariaDB Catalog Integration Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Use XAMPP MariaDB as the source of truth for the 23 storefront products and inventory, with consistent stock updates at checkout.

**Architecture:** Keep the ASP.NET Core .NET 10 API, switch EF Core from SQLite to an EF Core 10-compatible MySQL provider, and seed the existing homepage catalog into MariaDB. The storefront and admin use the same API; the backend performs stock changes and order persistence transactionally.

**Tech Stack:** ASP.NET Core .NET 10, EF Core 10, `Microting.EntityFrameworkCore.MySql` 10.0.16, XAMPP MariaDB, TypeScript, esbuild.

**Spec:** [2026-12-20-meowplace-mariadb-catalog-design.md](../specs/2026-12-20-meowplace-mariadb-catalog-design.md)

## Global Constraints

- Keep the API on `net10.0` and use an EF Core 10-compatible MariaDB provider.
- Read database credentials from `ConnectionStrings__DefaultConnection`; do not commit credentials.
- Seed catalog data from the 23 products in `Frontend/src/services/mock/mockData.ts`; do not import SQLite records.
- Never drop or reset a populated MariaDB schema; seed missing product IDs without overwriting existing product values.
- Delete `meowplace.db`, `meowplace.db-shm`, and `meowplace.db-wal` only after MariaDB catalog and stock smoke checks pass.
- Support exact stock totals and positive stock-in quantities for existing products; do not add product creation.
- Keep cart and favorites in browser `localStorage`; do not move static homepage content into the database.
- Preserve unrelated existing worktree changes, including generated outputs and the deleted tracked path.
- Admin API authorization is not part of this local integration; do not expose the API publicly.

## Review Focus

- **Fresh versus populated MariaDB:** migrations and repeat seeding must not drop tables or overwrite existing product stock. Test a second seed run and preserve a sentinel/product edit in Task 1.
- **Product display metadata:** API products must include pet type and image path so filters and product cards stay correct. Test p07 dog metadata and p01 image mapping in Task 1.
- **Invalid inventory input:** negative exact stock and non-positive stock-in quantities must return validation errors; unknown IDs must return 404. Test each in Task 2.
- **Concurrent or failed checkout:** stock cannot go negative or be partially reduced when one item is unavailable. Test rollback and concurrent requests in Task 3 and Task 5.
- **Unavailable backend:** API mode must report catalog failures instead of silently showing stale mock products. Verify retry/error UI in Task 4.

---

### Task 1: Configure MariaDB and Seed the Storefront Catalog

**Files:**
- Modify: `Backend/MeowPlace.Api/MeowPlace.Api.csproj`
- Modify: `Backend/MeowPlace.Api/Program.cs`
- Modify: `Backend/MeowPlace.Api/appsettings.json`
- Modify: `Backend/MeowPlace.Api/Models/Entities/Product.cs`
- Modify: `Backend/MeowPlace.Api/Models/DTOs/Dtos.cs`
- Modify: `Backend/MeowPlace.Api/Data/MeowPlaceDbContext.cs`
- Modify: `Backend/MeowPlace.Api/Data/DataSeeder.cs`
- Modify: `Backend/MeowPlace.Api/Services/ModelMappingExtensions.cs`
- Create: `Backend/MeowPlace.Api/Migrations/` EF Core migration files
- Create: `Backend/MeowPlace.Api.Tests/MeowPlace.Api.Tests.csproj`
- Create: `Backend/MeowPlace.Api.Tests/Services/ProductMappingTests.cs`
- Create: `Backend/MeowPlace.Api.Tests/Data/DataSeederTests.cs`

**Interfaces:**
- Produces `Product.Pet` and `Product.Image` persisted properties.
- Produces camelCase `ProductDto.pet` and `ProductDto.image` for `GET /api/products`.
- Keeps category values `makanan`, `camilan`, `mainan`, and `perlengkapan`.
- Configures `ConnectionStrings:DefaultConnection` through the EF Core 10-compatible MariaDB provider.
- Applies EF Core migrations before seeding; the seeder inserts missing catalog IDs only and does not overwrite existing products.

- [ ] **Step 1: Add failing product mapping and seed tests**

Create a `net10.0` xUnit test project referencing the API project and
`Microsoft.EntityFrameworkCore.InMemory`. Add
`ProductMappingIncludesPetAndImage` asserting that a product with
`Pet = "anjing"` and
`Image = "assets/images/products/p07.jpg"` maps to the same DTO values.

Add `SeedCreatesTwentyThreeProductsAndDoesNotOverwriteExistingStock`:
seed into an empty EF in-memory context, assert 23 products, change p01 stock,
seed again, and assert there are still 23 products and p01 stock is unchanged.

- [ ] **Step 2: Run focused tests and confirm they fail**

Run:
`dotnet test Backend/MeowPlace.Api.Tests/MeowPlace.Api.Tests.csproj --filter "FullyQualifiedName~ProductMappingIncludesPetAndImage|FullyQualifiedName~SeedCreatesTwentyThreeProductsAndDoesNotOverwriteExistingStock"`

Expected: FAIL because the entity/DTO lack pet and image and the existing seed
contains only 12 products.

- [ ] **Step 3: Add persisted catalog fields and replace the SQLite provider**

Add `Pet` and `Image` to `Product` and `ProductDto`; map both in
`ModelMappingExtensions.ToDto`. Replace the SQLite package and `UseSqlite`
configuration with `Microting.EntityFrameworkCore.MySql` 10.0.16 and
`UseMySql` with MariaDB server auto-detection. Add the EF Core Design package
needed for migrations. Keep the existing .NET 10 target. Remove the SQLite
fallback connection from `Program.cs` and update `appsettings.json` with a
local MariaDB example that contains no password.

- [ ] **Step 4: Add migrations and safe startup initialization**

Replace `EnsureCreated` with `Database.Migrate()` (or its async equivalent) and
generate a full initial migration for all current entities. Configure the
connection through `ConnectionStrings__DefaultConnection`; do not embed a
password in `appsettings.json`. Create the empty `meowplace` schema through
XAMPP/phpMyAdmin before the first API run. Generate the migration with
`dotnet ef migrations add InitialMySqlSchema --project Backend/MeowPlace.Api`.

- [ ] **Step 5: Seed the 23 homepage products**

Replace the 12 product seed definitions with the 23 records from
`MOCK_PRODUCTS`, preserving each ID, name, pet, category, price, old price,
rating, review count, badge, stock, and `assets/images/products/pXX.jpg` path.
Seed missing IDs only; do not update a product that already exists.

Keep seeded order items and reviews linked to valid products in the new
catalog; adjust their product references and totals/text where required.

- [ ] **Step 6: Run backend tests and build**

Run:
`dotnet test Backend/MeowPlace.Api.Tests/MeowPlace.Api.Tests.csproj`

Expected: PASS.

Run:
`dotnet build Backend/MeowPlace.Api/MeowPlace.Api.csproj`

Expected: build succeeds with the selected EF Core provider.

- [ ] **Step 7: Verify MariaDB migration and seeding**

With XAMPP MariaDB running and an empty `meowplace` schema, start the API twice.
Verify `GET /api/products` returns exactly 23 products, including p07 pet
`anjing` and p01 image `assets/images/products/p01.jpg`. Verify a repeated run
does not duplicate products and does not overwrite a changed stock value.

### Task 2: Complete Existing-Product Stock Management

**Files:**
- Modify: `Backend/MeowPlace.Api/Models/DTOs/Dtos.cs`
- Modify: `Backend/MeowPlace.Api/Services/InventoryService.cs`
- Modify: `Backend/MeowPlace.Api/Controllers/AdminController.cs`
- Modify: `Frontend/admin.html`
- Create: `Backend/MeowPlace.Api.Tests/Services/InventoryServiceTests.cs`

**Interfaces:**
- `IInventoryService.AddStockAsync(string productId, int quantity) -> Task<ProductDto?>`
- `POST /api/admin/inventory/{id}/add-stock` accepts `{ "quantity": number }`.
- Success returns the updated `ProductDto`; unknown ID returns `404`; quantity
  below 1 and exact stock below 0 return `400`.
- Existing `PUT /api/admin/inventory/{id}` continues to set an exact stock total.

- [ ] **Step 1: Add failing stock service tests**

Add tests for successful stock-in (12 + 5 = 17), unknown product (null/404 at
the controller), non-positive stock-in (rejected without save), and negative
exact total (rejected without save).

- [ ] **Step 2: Run focused tests and confirm they fail**

Run:
`dotnet test Backend/MeowPlace.Api.Tests/MeowPlace.Api.Tests.csproj --filter "FullyQualifiedName~InventoryServiceTests"`

Expected: FAIL because the stock-in service endpoint and validation are absent.

- [ ] **Step 3: Implement stock-in and exact-stock validation**

Implement `AddStockAsync` using the domain `Product.AddStock(quantity)` rule
and persist the updated product. Add a request DTO with positive-quantity
`[Range(1, int.MaxValue)]` validation and a controller action at
`POST /api/admin/inventory/{id}/add-stock`. Validate exact stock is at least
zero with `[Range(0, int.MaxValue)]`; rely on `[ApiController]` to return 400
for invalid request values. Return 404 for a missing product and keep error
messages explicit.

- [ ] **Step 4: Run stock tests**

Run:
`dotnet test Backend/MeowPlace.Api.Tests/MeowPlace.Api.Tests.csproj --filter "FullyQualifiedName~InventoryServiceTests"`

Expected: PASS for positive stock-in, invalid quantities, negative exact
stock, and unknown product behavior.

- [ ] **Step 5: Add an incoming-stock action to the admin table**

Keep the current editable exact-total stock field and Save button. Add a
separate positive quantity input and “Tambah Stok” action per existing product.
Call the new endpoint, reload inventory after success, and show API validation
or connection errors without a success-shaped fallback. Do not add a new
product form.

- [ ] **Step 6: Verify both stock actions through the API**

Against MariaDB, set p01 stock to 12, add 5, and verify `/api/admin/inventory`
and `/api/products` both return 17. Verify quantity 0 and exact stock -1 are
rejected and an unknown product returns 404.

### Task 3: Make Checkout Stock Updates Atomic

**Files:**
- Modify: `Backend/MeowPlace.Api/Services/OrderService.cs`
- Modify: `Backend/MeowPlace.Api/Repositories/ProductRepository.cs`
- Modify: `Backend/MeowPlace.Api/Repositories/OrderRepository.cs`
- Modify: `Backend/MeowPlace.Api/Controllers/OrdersController.cs`
- Modify: `Backend/MeowPlace.Api.Tests/Services/OrderServiceTests.cs`

**Interfaces:**
- Checkout either persists the complete order and all stock reductions, or
  persists neither.
- Insufficient stock returns `400` with the existing `{ "message": ... }`
  response shape, identifying the product and available/requested quantities.
- Concurrent checkout requests cannot oversell stock.

- [ ] **Step 1: Add failing checkout consistency tests**

Add tests proving an invalid second item does not leave the first item's stock
reduced and an insufficient-stock order is not persisted. Include a MariaDB
integration case for two concurrent checkouts competing for the final units.

- [ ] **Step 2: Run focused tests and confirm they fail**

Run:
`dotnet test Backend/MeowPlace.Api.Tests/MeowPlace.Api.Tests.csproj --filter "FullyQualifiedName~OrderServiceTests"`

Expected: FAIL because stock updates currently save before the order and are
not protected as one transaction.

- [ ] **Step 3: Make stock reduction and order creation transactional**

Use one EF Core transaction for product stock reductions and order insertion.
Guard each reduction in the database so a concurrent request cannot decrement
below zero. Roll back every stock change if any item is missing or has
insufficient stock; return a clear `400` message with product, available, and
requested quantities.

- [ ] **Step 4: Run checkout consistency tests**

Run:
`dotnet test Backend/MeowPlace.Api.Tests/MeowPlace.Api.Tests.csproj --filter "FullyQualifiedName~OrderServiceTests"`

Expected: unit tests pass; the MariaDB concurrent-checkout case passes with
only one successful order for the available stock.

### Task 4: Connect the Storefront and Document Local Setup

**Files:**
- Modify: `Frontend/src/config.ts`
- Modify: `Frontend/src/models/dto.ts`
- Create: `Backend/README.md`
- Modify: `README.md`

**Interfaces:**
- Frontend catalog uses `ApiProductRepository` with `useApi: true`.
- `ProductDTO` exposes optional nullable `pet` and `image`.
- If the product API is unavailable, the existing retry/error state is shown;
  API mode does not silently use the mock product catalog.

- [ ] **Step 1: Add API fields to the TypeScript product DTO**

Add `pet?: string | null` and `image?: string | null` to `ProductDTO`, matching
the backend JSON fields while preserving existing model fallbacks for other
consumers.

- [ ] **Step 2: Enable the API catalog**

Set `useApi: true` and retain `apiBaseUrl: 'http://localhost:5000/api'`.
Verify `ApiProductRepository` receives all required data and the existing
`ProductFactory` preserves pet filters, images, ratings, prices, badges, and
zero-stock availability.

- [ ] **Step 3: Type-check and bundle without replacing dirty generated files**

Run:
`cd Frontend && npm run typecheck`

Expected: PASS.

Run from `Frontend`:
`./node_modules/.bin/esbuild src/main.ts --bundle --format=iife --target=es2022 --sourcemap --outfile=/tmp/meowplace-app.js`

Expected: bundle succeeds without overwriting the pre-existing modified
`assets/js/app.js` or `assets/js/app.js.map`.

- [ ] **Step 4: Document XAMPP setup and the run flow**

Create `Backend/README.md` with steps to start XAMPP MariaDB, create the
`meowplace` schema in phpMyAdmin, configure `ConnectionStrings__DefaultConnection`
locally, and run the API. Update the root README to replace “connect backend
later” with the integrated API/MariaDB/frontend flow.

- [ ] **Step 5: Verify the storefront uses the live catalog**

With MariaDB and the API running, load the homepage and verify product cards
use `/api/products`, pet filters and image paths are correct, and a zero-stock
product cannot be added to the cart. Stop the API and verify the retry/error
state appears instead of mock products.

### Task 5: Final Verification and SQLite Cleanup

**Files:**
- Delete after successful MariaDB verification: `Backend/MeowPlace.Api/meowplace.db`
- Delete after successful MariaDB verification: `Backend/MeowPlace.Api/meowplace.db-shm`
- Delete after successful MariaDB verification: `Backend/MeowPlace.Api/meowplace.db-wal`

- [ ] **Step 1: Run final code checks**

Run the backend test project, backend build, and frontend type-check. Expected:
all pass. Inspect `git status --short` and preserve unrelated modified,
untracked, or deleted files.

- [ ] **Step 2: Complete MariaDB end-to-end checks**

Verify API catalog count is 23, stock changes are visible from both admin and
storefront API reads, failed checkouts roll back, and concurrent checkout does
not oversell. Verify the app reports connection errors instead of showing
stale product data.

- [ ] **Step 3: Delete the old SQLite files**

Only after Step 2 passes, remove the three exact SQLite files listed above.
Do not delete build outputs, migrations, or other database files.

- [ ] **Step 4: Confirm final worktree contents**

Run `git status --short`; verify the SQLite files are the only intentional
deletions and all unrelated pre-existing changes remain untouched.
