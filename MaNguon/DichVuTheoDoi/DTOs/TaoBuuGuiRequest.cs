
namespace DichVuTheoDoi.DTOs;

/// <summary>
/// Dữ liệu yêu cầu tạo bưu gửi.
/// </summary>
public class TaoBuuGuiRequest
{
    public string NguoiGui { get; set; } = string.Empty;

    public string NguoiNhan { get; set; } = string.Empty;

    public string DiaDiemTiepNhan { get; set; } = string.Empty;
}
