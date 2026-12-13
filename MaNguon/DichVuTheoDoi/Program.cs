
using DichVuTheoDoi.Data;
using DichVuTheoDoi.DTOs;
using DichVuTheoDoi.Events;
using DichVuTheoDoi.Models;
using DichVuTheoDoi.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Dang ky cac dich vu RabbitMQ
builder.Services.AddSingleton<RabbitMqConnectionService>();
builder.Services.AddSingleton<RabbitMqPublisherService>();

// Dang ky PostgreSQL va Entity Framework Core
builder.Services.AddDbContext<BuuGuiDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("PostgreSQL")));

// OpenAPI
builder.Services.AddOpenApi();

var app = builder.Build();

// OpenAPI trong moi truong Development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// API tao buu gui
app.MapPost("/shipments", async (
    TaoBuuGuiRequest request,
    BuuGuiDbContext db) =>
{
    // Kiem tra du lieu dau vao
    if (string.IsNullOrWhiteSpace(request.NguoiGui))
    {
        return Results.BadRequest(new
        {
            message = "Nguoi gui khong duoc de trong."
        });
    }

    if (string.IsNullOrWhiteSpace(request.NguoiNhan))
    {
        return Results.BadRequest(new
        {
            message = "Nguoi nhan khong duoc de trong."
        });
    }

    if (string.IsNullOrWhiteSpace(request.DiaDiemTiepNhan))
    {
        return Results.BadRequest(new
        {
            message = "Dia diem tiep nhan khong duoc de trong."
        });
    }

    if (request.NguoiGui.Trim().Length > 200 ||
        request.NguoiNhan.Trim().Length > 200 ||
        request.DiaDiemTiepNhan.Trim().Length > 300)
    {
        return Results.BadRequest(new
        {
            message = "Du lieu vuot qua do dai cho phep."
        });
    }

    // Sinh ma van don
    var maVanDon = "BG"
        + DateTime.UtcNow.ToString("yyyyMMddHHmmss")
        + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    var thoiGianHienTai = DateTime.UtcNow;

    // Tao thong tin buu gui
    var buuGui = new BuuGui
    {
        MaVanDon = maVanDon,
        NguoiGui = request.NguoiGui.Trim(),
        NguoiNhan = request.NguoiNhan.Trim(),
        DiaDiemHienTai = request.DiaDiemTiepNhan.Trim(),
        TrangThai = TrangThaiBuuGui.Created,
        ThoiGianTao = thoiGianHienTai,
        ThoiGianCapNhat = thoiGianHienTai
    };

    // Tao lich su tiep nhan ban dau
    var lichSu = new LichSuBuuGui
    {
        MaVanDon = maVanDon,
        DiaDiem = request.DiaDiemTiepNhan.Trim(),
        TrangThai = TrangThaiBuuGui.Created,
        ThoiGian = thoiGianHienTai,
        GhiChu = "Tao buu gui va tiep nhan tai diem gui."
    };

    // Luu ca thong tin buu gui va lich su
    db.BuuGuis.Add(buuGui);
    db.LichSuBuuGuis.Add(lichSu);

    await db.SaveChangesAsync();

    // Tra ket qua
    return Results.Created(
        $"/shipments/{maVanDon}",
        new
        {
            message = "Tao buu gui thanh cong.",
            trackingCode = buuGui.MaVanDon,
            sender = buuGui.NguoiGui,
            receiver = buuGui.NguoiNhan,
            currentLocation = buuGui.DiaDiemHienTai,
            status = buuGui.TrangThai.ToString(),
            createdAt = buuGui.ThoiGianTao
        });
});


// API tra cuu thong tin buu gui theo ma van don
app.MapGet("/shipments/{trackingCode}", async (
    string trackingCode,
    BuuGuiDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(trackingCode))
    {
        return Results.BadRequest(new
        {
            message = "Ma van don khong duoc de trong."
        });
    }

    var buuGui = await db.BuuGuis
        .AsNoTracking()
        .FirstOrDefaultAsync(x => x.MaVanDon == trackingCode.Trim());

    if (buuGui == null)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay buu gui voi ma van don nay."
        });
    }

    return Results.Ok(new
    {
        trackingCode = buuGui.MaVanDon,
        sender = buuGui.NguoiGui,
        receiver = buuGui.NguoiNhan,
        currentLocation = buuGui.DiaDiemHienTai,
        status = buuGui.TrangThai.ToString(),
        createdAt = buuGui.ThoiGianTao,
        updatedAt = buuGui.ThoiGianCapNhat
    });
});


// API cap nhat trang thai va ghi nhan lich su buu gui
app.MapPost("/shipments/{trackingCode}/events", async (
    string trackingCode,
    CapNhatTrangThaiRequest request,
    BuuGuiDbContext db,
    RabbitMqPublisherService publisher,
    CancellationToken cancellationToken) =>
{
    // Kiem tra ma van don
    if (string.IsNullOrWhiteSpace(trackingCode))
    {
        return Results.BadRequest(new
        {
            message = "Ma van don khong duoc de trong."
        });
    }

    // Kiem tra trang thai
    if (string.IsNullOrWhiteSpace(request.TrangThai))
    {
        return Results.BadRequest(new
        {
            message = "Trang thai khong duoc de trong."
        });
    }

    var tenTrangThai = request.TrangThai.Trim();

    // Chi chap nhan dung cac gia tri enum da quy dinh
    if (!Enum.GetNames<TrangThaiBuuGui>()
        .Contains(tenTrangThai, StringComparer.Ordinal))
    {
        return Results.BadRequest(new
        {
            message = "Trang thai khong hop le. Cac trang thai cho phep: Created, InTransit, AtHub, Delivered, Failed."
        });
    }

    // Kiem tra dia diem
    if (string.IsNullOrWhiteSpace(request.DiaDiem))
    {
        return Results.BadRequest(new
        {
            message = "Dia diem khong duoc de trong."
        });
    }

    if (request.DiaDiem.Trim().Length > 300)
    {
        return Results.BadRequest(new
        {
            message = "Dia diem vuot qua 300 ky tu."
        });
    }

    if (request.GhiChu?.Trim().Length > 500)
    {
        return Results.BadRequest(new
        {
            message = "Ghi chu vuot qua 500 ky tu."
        });
    }

    // Tim buu gui trong PostgreSQL
    var buuGui = await db.BuuGuis.FirstOrDefaultAsync(
        x => x.MaVanDon == trackingCode.Trim());

    if (buuGui == null)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay buu gui voi ma van don nay."
        });
    }

    // Chuyen doi trang thai
    var trangThaiMoi = Enum.Parse<TrangThaiBuuGui>(
        tenTrangThai,
        ignoreCase: false);

    // Luu trang thai cu de xac dinh co thay doi hay khong
    var trangThaiCu = buuGui.TrangThai;
    var coThayDoiTrangThai = trangThaiCu != trangThaiMoi;

    var thoiGianCapNhat = DateTime.UtcNow;
    var diaDiemMoi = request.DiaDiem.Trim();

    // Cap nhat thong tin hien tai
    buuGui.TrangThai = trangThaiMoi;
    buuGui.DiaDiemHienTai = diaDiemMoi;
    buuGui.ThoiGianCapNhat = thoiGianCapNhat;

    // Tao ban ghi lich su moi
    var lichSu = new LichSuBuuGui
    {
        MaVanDon = buuGui.MaVanDon,
        DiaDiem = diaDiemMoi,
        TrangThai = trangThaiMoi,
        ThoiGian = thoiGianCapNhat,
        GhiChu = string.IsNullOrWhiteSpace(request.GhiChu)
            ? null
            : request.GhiChu.Trim()
    };

    db.LichSuBuuGuis.Add(lichSu);

    // Luu thay doi vao PostgreSQL
    await db.SaveChangesAsync();

    // Chi phat su kien khi trang thai thuc su thay doi
    if (coThayDoiTrangThai)
    {
        var suKien = new BuuGuiStatusChangedEvent
        {
            TrackingCode = buuGui.MaVanDon,
            Sender = buuGui.NguoiGui,
            Receiver = buuGui.NguoiNhan,
            Location = lichSu.DiaDiem,
            Status = lichSu.TrangThai.ToString(),
            Time = lichSu.ThoiGian,
            Note = lichSu.GhiChu
        };

        await publisher.PublishAsync(suKien, cancellationToken);
    }

    return Results.Ok(new
    {
        message = "Cap nhat trang thai buu gui thanh cong.",
        trackingCode = buuGui.MaVanDon,
        currentLocation = buuGui.DiaDiemHienTai,
        status = buuGui.TrangThai.ToString(),
        updatedAt = buuGui.ThoiGianCapNhat,
        historyId = lichSu.Id
    });
});


// API tra cuu toan bo lich su hanh trinh buu gui
app.MapGet("/shipments/{trackingCode}/history", async (
    string trackingCode,
    BuuGuiDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(trackingCode))
    {
        return Results.BadRequest(new
        {
            message = "Ma van don khong duoc de trong."
        });
    }

    // Kiem tra buu gui co ton tai hay khong
    var buuGuiTonTai = await db.BuuGuis
        .AsNoTracking()
        .AnyAsync(x => x.MaVanDon == trackingCode.Trim());

    if (!buuGuiTonTai)
    {
        return Results.NotFound(new
        {
            message = "Khong tim thay buu gui voi ma van don nay."
        });
    }

    // Lay toan bo lich su theo thu tu thoi gian
    var lichSu = await db.LichSuBuuGuis
        .AsNoTracking()
        .Where(x => x.MaVanDon == trackingCode.Trim())
        .OrderBy(x => x.ThoiGian)
        .ThenBy(x => x.Id)
        .Select(x => new
        {
            historyId = x.Id,
            trackingCode = x.MaVanDon,
            location = x.DiaDiem,
            status = x.TrangThai.ToString(),
            time = x.ThoiGian,
            note = x.GhiChu
        })
        .ToListAsync();

    return Results.Ok(new
    {
        trackingCode = trackingCode.Trim(),
        totalEvents = lichSu.Count,
        history = lichSu
    });
});


// API kiem tra ket noi RabbitMQ
app.MapGet("/rabbitmq/health", async (
    RabbitMqConnectionService rabbitMq,
    CancellationToken cancellationToken) =>
{
    try
    {
        var connection = await rabbitMq.GetConnectionAsync(
            cancellationToken);

        return Results.Ok(new
        {
            service = "RabbitMQ",
            connected = connection.IsOpen,
            message = "Ket noi RabbitMQ thanh cong"
        });
    }
    catch (Exception ex)
    {
        return Results.Problem(
            title: "Khong the ket noi RabbitMQ",
            detail: ex.Message,
            statusCode: 503
        );
    }
});

app.Run();
