
namespace DichVuTheoDoi.DTOs;

/// <summary>
/// Du lieu yeu cau cap nhat trang thai buu gui.
/// </summary>
public class CapNhatTrangThaiRequest
{
    public string TrangThai { get; set; } = string.Empty;

    public string DiaDiem { get; set; } = string.Empty;

    public string? GhiChu { get; set; }
}
