# MeowPlace MariaDB Catalog Integration

## Intent

Make the storefront and admin inventory use one authoritative catalog so that
product details and stock shown to shoppers agree with the stock managed by the
admin. The project owner selected the 23-product storefront catalog, XAMPP's
MySQL-compatible database, and stock management for existing products only.

## Goals

- Connect the ASP.NET Core .NET 10 API to the MariaDB service shipped with XAMPP
  using an EF Core 10-compatible MySQL provider.
- Store the 23 existing storefront products in the database with the existing
  IDs, category, pet type, price, stock, and local product image path.
- Make the public products API return all fields needed by the storefront.
- Configure the storefront to load products from the API rather than its mock
  repository.
- Let admins both set an exact stock total and add an incoming quantity for
  existing products; do not add a product-creation flow.
- Keep checkout stock reduction and out-of-stock storefront behavior consistent
  with database stock, including concurrent checkouts and failed orders.
- Document local setup: start XAMPP's database service, create the application
  database, configure the connection, and run the API and frontend.

## Non-goals

- Importing any data from the current SQLite database. Use the 23 products
  already shown by the storefront as MariaDB's initial catalog instead of the
  12 different SQLite seed products.
- Moving static homepage copy, promotional layout, or decorative assets into
  database-managed content. This integration covers the 23 product cards and
  their catalog fields.
- Moving anonymous visitor carts or favorites into the database. Those remain
  browser-local because the application has no customer/session identity.
- Deleting the SQLite database before MySQL connectivity, catalog reads, and
  stock updates have been verified against MariaDB.
- Real-time push updates to a storefront tab that is already open. The product
  catalog is loaded from the API when the page loads; reload to see later admin
  changes.
- Reworking order, newsletter, review, or authentication features.
- Deploying the application to a public host.

## Anti-goals

- Do not leave mock products as an offline fallback; stale stock could mislead
  shoppers.
- Do not automatically delete or overwrite an existing MariaDB database.
- Do not delete the old SQLite files until the MariaDB-backed application has
  passed its database and stock smoke checks.
- Do not commit real database credentials.
- Do not silently show a success state when the API or database update fails.

## Current state and constraints

- `Backend/MeowPlace.Api` targets `net10.0` and currently configures
  `Microsoft.EntityFrameworkCore.Sqlite`; database initialization uses
  `EnsureCreated`.
- XAMPP's service labeled MySQL is MariaDB in typical installations. The
  provider must target that server while remaining compatible with EF Core 10.
  The upstream Pomelo provider currently documents support through EF Core 9;
  its EF Core 10-compatible continuation is `Microting.EntityFrameworkCore.MySql`.
- The existing backend seed has 12 products. `Frontend/src/services/mock/mockData.ts`
  has 23 products (`p01`–`p23`), and the overlapping IDs do not consistently
  identify the same item. Only the 23 storefront products will seed MariaDB;
  no SQLite records will be migrated.
- `ProductDto` currently omits pet and image values. The TypeScript model expects
  both; without them it uses the cat fallback photo and category filters cannot
  correctly classify backend products by pet.
- The admin already reads `/api/admin/inventory` and sets an absolute stock via
  `PUT /api/admin/inventory/{id}`. The domain entity already provides
  `Product.AddStock(quantity)`, but the inventory service does not use it.
- Checkout currently reduces and saves each item's stock before creating the
  order, without a transaction. A later invalid item or concurrent checkout
  can leave stock inconsistent or oversell.
- The storefront's `ProductCatalog` caches the API result for the current page
  lifetime. The existing product-grid error state already offers retry.
- The worktree currently has unrelated modified generated build outputs, a
  modified SQLite database, and a deleted tracked path. These are pre-existing
  changes and must not be reverted or included in this work.

## Approaches

1. **MariaDB as the single source of truth (selected).** Keep .NET 10, use an
   EF Core 10-compatible MariaDB provider, seed the storefront's 23 products,
   and have both admin and storefront use the same ASP.NET API. This directly
   satisfies catalog and stock alignment.
2. **MariaDB with mock fallback.** The storefront could show mock products if
   the API is offline, but those products can have stale stock and conflicting
   IDs. This conflicts with the requirement that the admin and buyer see the
   same inventory.
3. **Downgrade to .NET 9 and use upstream Pomelo.** This uses the upstream
   provider line but requires downgrading the API and its EF Core dependencies.
   The owner selected the EF Core 10-compatible provider to avoid that unrelated
   platform downgrade.

## Design

### Database and API

- Replace SQLite provider configuration with the EF Core 10-compatible
  `Microting.EntityFrameworkCore.MySql` provider and configure the server as
  MariaDB (XAMPP's database service).
- Keep the connection string configurable outside source control, supporting
  the standard ASP.NET configuration key
  `ConnectionStrings__DefaultConnection`. Document a local XAMPP example using
  `localhost:3306` and the `meowplace` schema; users with a non-default root
  password provide it through their local environment.
- Replace `EnsureCreated` with EF Core migrations. The developer creates the
  empty `meowplace` schema in phpMyAdmin first, then applies migrations. Do not
  drop tables or migrate the old SQLite file.
- After successful MariaDB verification, remove the old SQLite database files
  (`meowplace.db`, `meowplace.db-shm`, and `meowplace.db-wal`) as requested.
- Seed the storefront catalog idempotently by product ID: add missing catalog
  records, but never overwrite an existing product's price, metadata, or stock.
  Never drop or reset a populated MariaDB schema.
- Extend the persisted product data and `ProductDto` with pet type and image
  path. Seed the 23 storefront records with IDs `p01`–`p23`, using
  `assets/images/products/pXX.jpg` for each corresponding local image. Keep the
  existing category values, prices, discounts, ratings, badges, and stock values
  from the storefront mock catalog.
- Make seeding repeatable and non-destructive: create the selected catalog for a
  fresh database; do not delete or reset a populated MariaDB schema automatically.
- Keep the bundled demo orders and reviews usable after changing product
  identities: update their product references and order totals/text where
  necessary so they still describe the new catalog.
- Keep `GET /api/products` as the public catalog source and preserve the
  existing response category strings expected by `ProductFactory`.

### Storefront

- Set the frontend service configuration to use `ApiProductRepository` with the
  existing `http://localhost:5000/api` base URL.
- Map the returned pet and image fields into the current `Product` model so
  pet/category filters, product images, prices, badges, and zero-stock behavior
  continue to work.
- If the API is unavailable, show the existing error/retry state rather than
  falling back to mock catalog data.
- Admin changes are reflected after the next storefront page load; no polling
  or WebSocket behavior is added.

### Admin stock actions

- Preserve the current exact-total stock update behavior and its endpoint.
- Add a separate positive-quantity stock-in action backed by a dedicated API
  request. The service must call `Product.AddStock(quantity)` and return the
  updated product. Reject zero/negative quantities and missing product IDs
  clearly.
- Use `POST /api/admin/inventory/{id}/add-stock` with `{ "quantity": number }`;
  return the updated product on success, `404` for an unknown product, and
  `400` for a non-positive quantity.
- Exact-stock updates must reject negative values with `400`; never clamp a
  negative value to zero. Keep the existing minimum of zero for valid stock.
- The stock-in action changes stock for an existing product only; creating new
  catalog products is outside this scope.
- In the inventory table, show both ways to adjust inventory: setting the exact
  final stock and entering an incoming quantity to add. Refresh the table after
  a successful save; show API errors on failure.
- The storefront's existing `isAvailable` behavior continues to disable
  out-of-stock products. Checkout continues reducing database stock.
- Make checkout stock reductions and order creation one database transaction.
  A checkout must not oversell: if stock is insufficient, including when
  another checkout consumes it concurrently, reject the order and roll back all
  stock changes for that order. Return `400` with a clear message identifying
  the unavailable product and its available/requested quantities; preserve the
  existing checkout error response shape.

## Validation

- Build the .NET API and run available backend tests.
- Build/type-check the frontend.
- Against a running local XAMPP MariaDB database, apply migrations and verify
  that `GET /api/products` returns 23 products with non-empty pet/image values.
- Verify set-stock and add-stock each persist the expected value and are
  reflected by a fresh product API request.
- Verify checkout cannot oversell under concurrent requests and that a failed
  multi-item checkout does not leave any partial stock reductions.
- Verify negative exact-stock values are rejected and insufficient-stock
  checkout errors identify the affected product without saving an order.
- Verify zero stock remains unavailable in the storefront, while positive
  stock can be added to the cart.
- Verify database connection failures are reported rather than silently
  replaced with mock products.

## Known issue outside this change

The current dashboard login is client-side session state, and admin API routes
do not enforce authorization. Protecting admin endpoints is important before
public deployment, but is a separate security change and is not included in
this catalog/database integration.

## Decisions left to the implementer

- Choose the compatible provider patch version aligned with EF Core 10 packages.
- Choose EF migration names and commands following existing repository style.
- Keep request/response field names in camelCase to match the current frontend
  contracts.
- Do not alter unrelated pre-existing worktree changes.

## References

- [Pomelo provider compatibility notice](https://github.com/PomeloFoundation/Pomelo.EntityFrameworkCore.MySql)
- [EF Core 10-compatible MySQL/MariaDB provider](https://github.com/microting/Pomelo.EntityFrameworkCore.MySql)
- [Provider package versions](https://api.nuget.org/v3-flatcontainer/microting.entityframeworkcore.mysql/index.json)
