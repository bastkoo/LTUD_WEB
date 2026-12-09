using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.Models.DTOs;

/// <summary>DTO mở rộng của bản sao sách (BookCopy) kèm thông tin đầu sách và vị trí lưu trữ.</summary>
public class BookCopyDTO : BookCopy
{
    /// <summary>Tên đầu sách tương ứng.</summary>
    public string? BookTitle { get; set; }
    /// <summary>Mã vị trí lưu trữ.</summary>
    public string? LocationCode { get; set; }
    /// <summary>Tên vị trí lưu trữ.</summary>
    public string? LocationName { get; set; }
    /// <summary>Tầng đặt sách.</summary>
    public string? LocationFloor { get; set; }
    /// <summary>Phòng đặt sách.</summary>
    public string? LocationRoom { get; set; }
    /// <summary>Kệ đặt sách.</summary>
    public string? LocationShelf { get; set; }

    /// <summary>Chuỗi mô tả đầy đủ vị trí lưu trữ (Mã - Tên, Tầng, Phòng, Kệ).</summary>
    public string LocationFullDisplay
    {
        get
        {
            if (string.IsNullOrWhiteSpace(LocationName) && string.IsNullOrWhiteSpace(LocationCode))
                return "Chưa xếp vị trí";
            var title = string.IsNullOrWhiteSpace(LocationCode)
                ? LocationName!
                : $"{LocationCode} - {LocationName}";
            var details = new List<string>();
            if (!string.IsNullOrWhiteSpace(LocationFloor)) details.Add($"Tầng {LocationFloor}");
            if (!string.IsNullOrWhiteSpace(LocationRoom)) details.Add($"Phòng {LocationRoom}");
            if (!string.IsNullOrWhiteSpace(LocationShelf)) details.Add($"Kệ {LocationShelf}");
            return details.Count > 0 ? $"{title} ({string.Join(", ", details)})" : title;
        }
    }
}
