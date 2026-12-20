using System.Text.Json;
using MeowPlace.Api.Models.Entities;
using MeowPlace.Api.Models.Enums;

namespace MeowPlace.Api.Data;

public static class DataSeeder
{
    public static void Seed(MeowPlaceDbContext context)
    {
        var catalogProducts = new[]
        {
            new Product { Id = "p01", Pet = "kucing", Category = ProductCategory.Makanan, Name = "Makanan Kering Kitten Salmon 1,5 kg", Price = 145000, OldPrice = 189000, Rating = 4.9, ReviewsCount = 1240, Stock = 32, Image = "assets/images/products/p01.jpg" },
            new Product { Id = "p02", Pet = "kucing", Category = ProductCategory.Makanan, Name = "Makanan Basah Kucing Tuna 400 g", Price = 28500, Rating = 4.8, ReviewsCount = 3410, Badge = "Terlaris", Stock = 120, Image = "assets/images/products/p02.jpg" },
            new Product { Id = "p03", Pet = "kucing", Category = ProductCategory.Camilan, Name = "Camilan Creamy Tuna isi 4", Price = 32000, OldPrice = 40000, Rating = 4.8, ReviewsCount = 2120, Stock = 85, Image = "assets/images/products/p03.jpg" },
            new Product { Id = "p04", Pet = "kucing", Category = ProductCategory.Mainan, Name = "Tongkat Bulu Interaktif", Price = 35000, OldPrice = 45000, Rating = 4.7, ReviewsCount = 1500, Stock = 40, Image = "assets/images/products/p04.jpg" },
            new Product { Id = "p05", Pet = "kucing", Category = ProductCategory.Perlengkapan, Name = "Kasur Donat Fluffy", Price = 175000, Rating = 4.9, ReviewsCount = 1930, Badge = "Terlaris", Stock = 18, Image = "assets/images/products/p05.jpg" },
            new Product { Id = "p06", Pet = "kucing", Category = ProductCategory.Perlengkapan, Name = "Pasir Kayu Pinus 10 L", Price = 89000, OldPrice = 105000, Rating = 4.8, ReviewsCount = 2710, Stock = 60, Image = "assets/images/products/p06.jpg" },
            new Product { Id = "p07", Pet = "anjing", Category = ProductCategory.Makanan, Name = "Makanan Kering Anjing Dewasa 3 kg", Price = 189000, OldPrice = 229000, Rating = 4.8, ReviewsCount = 980, Stock = 25, Image = "assets/images/products/p07.jpg" },
            new Product { Id = "p08", Pet = "anjing", Category = ProductCategory.Makanan, Name = "Makanan Basah Anjing Chicken Stew", Price = 32000, Rating = 4.7, ReviewsCount = 640, Badge = "Baru", Stock = 70, Image = "assets/images/products/p08.jpg" },
            new Product { Id = "p09", Pet = "anjing", Category = ProductCategory.Camilan, Name = "Biskuit Tulang Keju & Bacon 500 g", Price = 45000, Rating = 4.9, ReviewsCount = 1820, Badge = "Terlaris", Stock = 55, Image = "assets/images/products/p09.jpg" },
            new Product { Id = "p10", Pet = "anjing", Category = ProductCategory.Mainan, Name = "Boneka Gajah Squeaky", Price = 59000, Rating = 4.8, ReviewsCount = 760, Stock = 30, Image = "assets/images/products/p10.jpg" },
            new Product { Id = "p11", Pet = "anjing", Category = ProductCategory.Mainan, Name = "Mainan Tulang Karet Anti Gigit", Price = 69000, OldPrice = 85000, Rating = 4.7, ReviewsCount = 530, Stock = 22, Image = "assets/images/products/p11.jpg" },
            new Product { Id = "p12", Pet = "anjing", Category = ProductCategory.Perlengkapan, Name = "Tali Tuntun Nilon 1,5 m", Price = 55000, Rating = 4.6, ReviewsCount = 410, Stock = 48, Image = "assets/images/products/p12.jpg" },
            new Product { Id = "p13", Pet = "anjing", Category = ProductCategory.Perlengkapan, Name = "Kasur Anjing Ortopedi Ukuran M", Price = 329000, OldPrice = 389000, Rating = 4.9, ReviewsCount = 690, Stock = 9, Image = "assets/images/products/p13.jpg" },
            new Product { Id = "p14", Pet = "burung", Category = ProductCategory.Makanan, Name = "Pakan Biji Campur Lovebird 1 kg", Price = 38000, Rating = 4.8, ReviewsCount = 1340, Badge = "Terlaris", Stock = 140, Image = "assets/images/products/p14.jpg" },
            new Product { Id = "p15", Pet = "burung", Category = ProductCategory.Camilan, Name = "Millet Tangkai 250 g", Price = 22000, Rating = 4.7, ReviewsCount = 620, Stock = 90, Image = "assets/images/products/p15.jpg" },
            new Product { Id = "p16", Pet = "burung", Category = ProductCategory.Camilan, Name = "Biji Bunga Matahari 500 g", Price = 27000, OldPrice = 32000, Rating = 4.6, ReviewsCount = 480, Stock = 75, Image = "assets/images/products/p16.jpg" },
            new Product { Id = "p17", Pet = "burung", Category = ProductCategory.Perlengkapan, Name = "Sangkar Burung Bulat Antik", Price = 245000, Rating = 4.8, ReviewsCount = 210, Stock = 6, Image = "assets/images/products/p17.jpg" },
            new Product { Id = "p18", Pet = "burung", Category = ProductCategory.Perlengkapan, Name = "Tempat Pakan Gantung Anti Tumpah", Price = 49000, Rating = 4.5, ReviewsCount = 330, Badge = "Baru", Stock = 40, Image = "assets/images/products/p18.jpg" },
            new Product { Id = "p19", Pet = "ikan", Category = ProductCategory.Makanan, Name = "Pelet Ikan Hias Tropis 100 g", Price = 25000, Rating = 4.8, ReviewsCount = 1890, Badge = "Terlaris", Stock = 200, Image = "assets/images/products/p19.jpg" },
            new Product { Id = "p20", Pet = "ikan", Category = ProductCategory.Makanan, Name = "Pelet Koi Pewarna 1 kg", Price = 78000, OldPrice = 92000, Rating = 4.8, ReviewsCount = 760, Stock = 50, Image = "assets/images/products/p20.jpg" },
            new Product { Id = "p21", Pet = "ikan", Category = ProductCategory.Camilan, Name = "Udang Kering Premium 200 g", Price = 35000, Rating = 4.7, ReviewsCount = 390, Stock = 65, Image = "assets/images/products/p21.jpg" },
            new Product { Id = "p22", Pet = "ikan", Category = ProductCategory.Perlengkapan, Name = "Akuarium Bulat 5 L", Price = 129000, Rating = 4.6, ReviewsCount = 270, Badge = "Baru", Stock = 0, Image = "assets/images/products/p22.jpg" },
            new Product { Id = "p23", Pet = "ikan", Category = ProductCategory.Perlengkapan, Name = "Akuarium Set 60 cm + Lampu LED", Price = 689000, OldPrice = 799000, Rating = 4.9, ReviewsCount = 180, Stock = 7, Image = "assets/images/products/p23.jpg" }
        };

        var existingIds = context.Products
            .Select(product => product.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        context.Products.AddRange(catalogProducts.Where(product => !existingIds.Contains(product.Id)));
        context.SaveChanges();

        if (!context.Orders.Any())
        {
            var timeline1 = new Dictionary<string, string>
            {
                ["dibuat"] = "2026-11-06T09:12:00+07:00",
                ["dibayar"] = "2026-11-06T09:15:00+07:00",
                ["dikemas"] = "2026-11-06T10:40:00+07:00"
            };

            var order1 = new Order
            {
                Id = "MP-261106",
                CustomerName = "Budi Santoso",
                Email = "demo@meowplace.id",
                Status = OrderStatus.Dikemas,
                Courier = "Kurir MeowPlace (Same Day)",
                Resi = null,
                Eta = "Jumat, 7 Nov 2026",
                Address = "Jl. Me**** No. 12, Jakarta Timur",
                Subtotal = 323000,
                ShippingFee = 0,
                Total = 323000,
                TimelineJson = JsonSerializer.Serialize(timeline1),
                Items = new List<OrderItem>
                {
                    new() { ProductId = "p01", Qty = 1, UnitPrice = 145000 },
                    new() { ProductId = "p08", Qty = 2, UnitPrice = 89000 }
                }
            };

            var timeline2 = new Dictionary<string, string>
            {
                ["dibuat"] = "2026-11-04T19:02:00+07:00",
                ["dibayar"] = "2026-11-04T19:09:00+07:00",
                ["dikemas"] = "2026-11-05T08:30:00+07:00",
                ["dikirim"] = "2026-11-05T16:45:00+07:00"
            };

            var order2 = new Order
            {
                Id = "MP-261104",
                CustomerName = "Siti Rahma",
                Email = "demo@meowplace.id",
                Status = OrderStatus.Dikirim,
                Courier = "JNE REG",
                Resi = "JNE0012345678",
                Eta = "Sabtu, 8 Nov 2026",
                Address = "Jl. Ce***** Raya No. 4, Bandung",
                Subtotal = 239000,
                ShippingFee = 15000,
                Total = 254000,
                TimelineJson = JsonSerializer.Serialize(timeline2),
                Items = new List<OrderItem>
                {
                    new() { ProductId = "p06", Qty = 1, UnitPrice = 175000 },
                    new() { ProductId = "p03", Qty = 2, UnitPrice = 32000 }
                }
            };

            var timeline3 = new Dictionary<string, string>
            {
                ["dibuat"] = "2026-10-28T11:20:00+07:00",
                ["dibayar"] = "2026-10-28T11:22:00+07:00",
                ["dikemas"] = "2026-10-28T14:05:00+07:00",
                ["dikirim"] = "2026-10-29T09:10:00+07:00",
                ["sampai"] = "2026-10-30T13:05:00+07:00"
            };

            var order3 = new Order
            {
                Id = "MP-261028",
                CustomerName = "Ahmad Dani",
                Email = "demo@meowplace.id",
                Status = OrderStatus.Sampai,
                Courier = "SiCepat BEST",
                Resi = "SCP0098765432",
                Eta = "Diterima 30 Okt 2026",
                Address = "Jl. An***** No. 7, Depok",
                Subtotal = 126000,
                ShippingFee = 10000,
                Total = 136000,
                TimelineJson = JsonSerializer.Serialize(timeline3),
                Items = new List<OrderItem>
                {
                    new() { ProductId = "p02", Qty = 6, UnitPrice = 18500 },
                    new() { ProductId = "p12", Qty = 1, UnitPrice = 15000 }
                }
            };

            context.Orders.AddRange(order1, order2, order3);
            context.SaveChanges();
        }

        if (!context.Reviews.Any())
        {
            var initialReviews = new List<Review>
            {
                new()
                {
                    ProductId = "p02",
                    OrderId = "MP-261028",
                    CustomerName = "Ahmad Dani",
                    Email = "demo@meowplace.id",
                    ProductRating = 5,
                    ServiceRating = 5,
                    Comment = "Kucing saya langsung lahap makannya! Pâté-nya basah dan wangi daging asli. Pengiriman juga cepat sekali."
                },
                new()
                {
                    ProductId = "p01",
                    CustomerName = "Clara Anggraini",
                    Email = "clara@gmail.com",
                    ProductRating = 5,
                    ServiceRating = 4,
                    Comment = "Kitten bulunya makin halus dan gemuk setelah 2 minggu makan ini. Recommended banget!"
                },
                new()
                {
                    ProductId = "p05",
                    CustomerName = "Reza Fahlevi",
                    Email = "reza@yahoo.com",
                    ProductRating = 4,
                    ServiceRating = 5,
                    Comment = "Tinggi menara pas, tali sisalnya kuat ga gampang lepas pas dicakar kucing."
                }
            };

            context.Reviews.AddRange(initialReviews);
            context.SaveChanges();
        }

        if (!context.AdminUsers.Any())
        {
            var defaultAdmin = new AdminUser
            {
                Username = "admin",
                FullName = "Administrator MeowPlace",
                Role = "SuperAdmin"
            };
            defaultAdmin.SetPassword("admin123");

            context.AdminUsers.Add(defaultAdmin);
            context.SaveChanges();
        }

        if (!context.OperationalLogs.Any())
        {
            context.OperationalLogs.AddRange(
                new OperationalLog
                {
                    ActivityType = "STOK_AWAL",
                    Category = "inventaris",
                    ReferenceId = "KATALOG-23",
                    Actor = "Sistem",
                    Description = "Inisialisasi 23 produk katalog MeowPlace ke database MySQL",
                    QuantityDelta = catalogProducts.Sum(p => p.Stock),
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                },
                new OperationalLog
                {
                    ActivityType = "PESANAN_STATUS",
                    Category = "pesanan",
                    ReferenceId = "MP-261106",
                    Actor = "Admin",
                    Description = "Pesanan MP-261106 (Budi Santoso) berstatus 'dikemas'",
                    Amount = 323000,
                    CreatedAt = DateTime.UtcNow.AddDays(-1)
                },
                new OperationalLog
                {
                    ActivityType = "PESANAN_STATUS",
                    Category = "pesanan",
                    ReferenceId = "MP-261104",
                    Actor = "Admin",
                    Description = "Pesanan MP-261104 (Siti Rahma) dikirim via JNE REG (Resi: JNE0012345678)",
                    Amount = 254000,
                    CreatedAt = DateTime.UtcNow.AddHours(-12)
                },
                new OperationalLog
                {
                    ActivityType = "PESANAN_STATUS",
                    Category = "pesanan",
                    ReferenceId = "MP-261028",
                    Actor = "Admin",
                    Description = "Pesanan MP-261028 (Ahmad Dani) telah sampai di tujuan (Resi: SCP99887766)",
                    Amount = 197000,
                    CreatedAt = DateTime.UtcNow.AddHours(-6)
                }
            );
            context.SaveChanges();
        }
    }
}
