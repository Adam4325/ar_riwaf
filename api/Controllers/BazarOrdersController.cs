using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/bazar/orders")]
public class BazarOrdersController(AppDbContext db, IFcmPushService fcm) : ControllerBase
{
    public record OrderItemRequest(int ProductId, int Qty);
    public record CreateOrderRequest(
        int ShopId, string AlamatKirim, double Latitude, double Longitude,
        string? Note, List<OrderItemRequest> Items);
    public record StatusRequest(string Status);
    public record LocationRequest(double Latitude, double Longitude);

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest request)
    {
        var buyerId = AppUserContext.GetAppUserId(User);
        if (buyerId is null) return Forbid();
        if (request.Items is null || request.Items.Count == 0)
            return BadRequest(new { message = "Item pesanan kosong." });

        var shop = await db.Shops.FirstOrDefaultAsync(s =>
            s.Id == request.ShopId && s.Status == ShopStatuses.Approved);
        if (shop is null) return BadRequest(new { message = "Toko tidak ditemukan / belum approved." });

        var productIds = request.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await db.Products
            .Where(p => productIds.Contains(p.Id) && p.ShopId == shop.Id && p.IsActive)
            .ToDictionaryAsync(p => p.Id);

        if (products.Count != productIds.Count)
            return BadRequest(new { message = "Ada produk tidak valid." });

        decimal total = 0;
        var lines = new List<OrderItem>();
        foreach (var item in request.Items)
        {
            if (item.Qty <= 0) return BadRequest(new { message = "Qty harus > 0." });
            var p = products[item.ProductId];
            if (p.Stok < item.Qty)
                return BadRequest(new { message = $"Stok {p.Nama} tidak cukup." });
            total += p.Harga * item.Qty;
            lines.Add(new OrderItem { ProductId = p.Id, Qty = item.Qty, Harga = p.Harga });
        }

        var now = DateTimeOffset.UtcNow;
        var order = new Order
        {
            BuyerId = buyerId.Value,
            ShopId = shop.Id,
            Status = OrderStatuses.Baru,
            AlamatKirim = request.AlamatKirim?.Trim() ?? string.Empty,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Total = total,
            MetodeBayar = "COD",
            Note = request.Note?.Trim() ?? string.Empty,
            CreatedAt = now,
            UpdatedAt = now,
            Items = lines
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        db.ChatThreads.Add(new ChatThread
        {
            OrderId = order.Id,
            BuyerId = buyerId.Value,
            ShopOwnerId = shop.OwnerUserId,
            CreatedAt = now,
            LastMessageAt = now
        });
        await db.SaveChangesAsync();

        await fcm.SendToUserAsync(shop.OwnerUserId, "Pesanan baru",
            $"Order #{order.Id} COD Rp {order.Total:N0}",
            new Dictionary<string, string> { ["type"] = "order", ["order_id"] = order.Id.ToString() });

        return Ok(await LoadOrderDto(order.Id));
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine()
    {
        var buyerId = AppUserContext.GetAppUserId(User);
        if (buyerId is null) return Forbid();

        var items = await db.Orders.AsNoTracking()
            .Where(o => o.BuyerId == buyerId.Value)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new
            {
                o.Id, o.ShopId, ShopName = o.Shop.NamaToko, o.Status, o.Total,
                o.AlamatKirim, o.MetodeBayar, o.CreatedAt,
                ItemCount = o.Items.Count
            })
            .ToListAsync();
        return Ok(items);
    }

    [HttpGet("shop")]
    public async Task<IActionResult> ShopOrders()
    {
        var shop = await GetApprovedShopAsync();
        if (shop is null) return BadRequest(new { message = "Toko belum approved." });

        var items = await db.Orders.AsNoTracking()
            .Where(o => o.ShopId == shop.Id)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new
            {
                o.Id, o.BuyerId, BuyerName = o.Buyer.NamaLengkap, o.Status, o.Total,
                o.AlamatKirim, o.MetodeBayar, o.CreatedAt,
                ItemCount = o.Items.Count
            })
            .ToListAsync();
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Forbid();

        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Shop)
            .Include(o => o.Buyer)
            .Include(o => o.ChatThread)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null) return NotFound();
        if (order.BuyerId != userId && order.Shop.OwnerUserId != userId)
            return Forbid();

        return Ok(MapOrder(order));
    }

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, [FromBody] StatusRequest request)
    {
        var shop = await GetApprovedShopAsync();
        if (shop is null) return BadRequest(new { message = "Toko belum approved." });

        var order = await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id && o.ShopId == shop.Id);
        if (order is null) return NotFound();

        var next = request.Status?.Trim() ?? string.Empty;
        if (!IsValidTransition(order.Status, next))
            return BadRequest(new { message = $"Tidak bisa ubah status {order.Status} → {next}." });

        if (next == OrderStatuses.Selesai && !order.StockDeducted)
            await DeductStockAsync(order);
        if (next == OrderStatuses.Batal && order.StockDeducted)
            await RestoreStockAsync(order);

        order.Status = next;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();

        await fcm.SendToUserAsync(order.BuyerId, "Update pesanan",
            $"Order #{order.Id}: {order.Status}",
            new Dictionary<string, string> { ["type"] = "order", ["order_id"] = order.Id.ToString() });

        return Ok(await LoadOrderDto(order.Id));
    }

    [HttpPost("{id:int}/location")]
    public async Task<IActionResult> PingLocation(int id, [FromBody] LocationRequest request)
    {
        var shop = await GetApprovedShopAsync();
        if (shop is null) return BadRequest(new { message = "Toko belum approved." });

        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == id && o.ShopId == shop.Id);
        if (order is null) return NotFound();
        if (order.Status != OrderStatuses.Mengantar)
            return BadRequest(new { message = "Lokasi hanya saat status Mengantar." });

        db.CourierLocations.Add(new CourierLocation
        {
            OrderId = order.Id,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            RecordedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();
        return Ok(new { message = "Lokasi tersimpan." });
    }

    [HttpGet("{id:int}/location")]
    public async Task<IActionResult> GetLocation(int id)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Forbid();

        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Shop)
            .FirstOrDefaultAsync(o => o.Id == id);
        if (order is null) return NotFound();
        if (order.BuyerId != userId && order.Shop.OwnerUserId != userId)
            return Forbid();

        var last = await db.CourierLocations.AsNoTracking()
            .Where(c => c.OrderId == id)
            .OrderByDescending(c => c.RecordedAt)
            .FirstOrDefaultAsync();

        return Ok(new
        {
            order.Id,
            order.Status,
            Destination = new { order.Latitude, order.Longitude },
            Shop = new { order.Shop.Latitude, order.Shop.Longitude },
            Courier = last is null ? null : new { last.Latitude, last.Longitude, last.RecordedAt }
        });
    }

    private static bool IsValidTransition(string current, string next) =>
        (current, next) switch
        {
            (OrderStatuses.Baru, OrderStatuses.Diproses) => true,
            (OrderStatuses.Baru, OrderStatuses.Batal) => true,
            (OrderStatuses.Diproses, OrderStatuses.Mengantar) => true,
            (OrderStatuses.Diproses, OrderStatuses.Batal) => true,
            (OrderStatuses.Mengantar, OrderStatuses.Selesai) => true,
            (OrderStatuses.Mengantar, OrderStatuses.Batal) => true,
            _ => false
        };

    private async Task DeductStockAsync(Order order)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var item in order.Items)
        {
            var product = await db.Products.FindAsync(item.ProductId);
            if (product is null) continue;
            product.Stok = Math.Max(0, product.Stok - item.Qty);
            product.UpdatedAt = now;
            db.StockMovements.Add(new StockMovement
            {
                ProductId = product.Id,
                ShopId = order.ShopId,
                Tipe = StockMovementTypes.Out,
                Qty = item.Qty,
                Note = $"Order #{order.Id} selesai",
                RefOrderId = order.Id,
                CreatedAt = now
            });
        }
        order.StockDeducted = true;
    }

    private async Task RestoreStockAsync(Order order)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var item in order.Items)
        {
            var product = await db.Products.FindAsync(item.ProductId);
            if (product is null) continue;
            product.Stok += item.Qty;
            product.UpdatedAt = now;
            db.StockMovements.Add(new StockMovement
            {
                ProductId = product.Id,
                ShopId = order.ShopId,
                Tipe = StockMovementTypes.In,
                Qty = item.Qty,
                Note = $"Order #{order.Id} batal — kembalikan stok",
                RefOrderId = order.Id,
                CreatedAt = now
            });
        }
        order.StockDeducted = false;
    }

    private async Task<object?> LoadOrderDto(int id)
    {
        var order = await db.Orders.AsNoTracking()
            .Include(o => o.Items).ThenInclude(i => i.Product)
            .Include(o => o.Shop)
            .Include(o => o.Buyer)
            .Include(o => o.ChatThread)
            .FirstOrDefaultAsync(o => o.Id == id);
        return order is null ? null : MapOrder(order);
    }

    private static object MapOrder(Order o) => new
    {
        o.Id,
        o.BuyerId,
        BuyerName = o.Buyer.NamaLengkap,
        o.ShopId,
        ShopName = o.Shop.NamaToko,
        o.Status,
        o.AlamatKirim,
        o.Latitude,
        o.Longitude,
        o.Total,
        o.MetodeBayar,
        o.Note,
        o.CreatedAt,
        o.UpdatedAt,
        ThreadId = o.ChatThread?.Id,
        Items = o.Items.Select(i => new
        {
            i.Id, i.ProductId, ProductName = i.Product.Nama, i.Qty, i.Harga, Subtotal = i.Qty * i.Harga
        })
    };

    private async Task<Shop?> GetApprovedShopAsync()
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return null;
        return await db.Shops.FirstOrDefaultAsync(s =>
            s.OwnerUserId == userId.Value && s.Status == ShopStatuses.Approved);
    }
}
