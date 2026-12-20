# Menjalankan Backend MeowPlace

Backend menggunakan ASP.NET Core .NET 10 dan MariaDB/MySQL dari XAMPP.

## Persiapan MariaDB

1. Start **MySQL** dari XAMPP Control Panel.
2. Buka `http://localhost/phpmyadmin`.
3. Buat database kosong bernama `meowplace`.
4. Jangan mengimpor file SQLite lama.

## Konfigurasi koneksi

Konfigurasi lokal dapat memakai environment variable:

```bash
export ConnectionStrings__DefaultConnection='Server=localhost;Port=3306;Database=meowplace;User=root;'
```

Jika akun MariaDB memakai password atau port berbeda, ubah nilai environment
tersebut di shell lokal. Jangan menaruh password nyata di `appsettings.json`.

## Jalankan API

```bash
cd Backend/MeowPlace.Api
dotnet run
```

API akan memakai migration EF Core saat startup, membuat tabel yang diperlukan,
dan menambah 23 produk katalog tanpa menimpa produk yang sudah ada.

Endpoint utama:

- `GET http://localhost:5000/api/products`
- `GET http://localhost:5000/api/admin/inventory`
- `PUT http://localhost:5000/api/admin/inventory/{id}`
- `POST http://localhost:5000/api/admin/inventory/{id}/add-stock`
- `POST http://localhost:5000/api/orders/checkout`

## Jalankan frontend

```bash
cd Frontend
npm install
npm run build
python -m http.server 5500
```

Buka `http://localhost:5500`. `Frontend/src/config.ts` sudah memakai
`useApi: true`; jika API tidak tersedia, storefront menampilkan state error dan
retry, bukan fallback produk mock lama.
