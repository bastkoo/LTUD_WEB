using SLib23T1080004.Models.Entities;

namespace SLib23T1080004.WebApp;

/// <summary>Chuyển đổi mã tình trạng, trạng thái và vị trí của bản sao sách sang nhãn tiếng Việt.</summary>
public static class BookCopyLabels
{
    /// <summary>Trả về nhãn tiếng Việt cho tình trạng vật lý của bản sao.</summary>
    public static string ConditionText(string? condition) => condition switch
    {
        "New" => "Mới",
        "Good" => "Tốt",
        "Fair" => "Trung bình",
        "Damaged" => "Hư hỏng",
        _ => condition ?? "—"
    };

    /// <summary>Trả về nhãn tiếng Việt cho trạng thái lưu thông của bản sao.</summary>
    public static string StatusText(string? status) => status switch
    {
        "Available" => "Có sẵn",
        "OnLoan" => "Đang cho mượn",
        "Reserved" => "Đã đặt giữ",
        "Lost" => "Bị mất",
        "Withdrawn" => "Ngừng lưu hành",
        _ => status ?? "—"
    };

    /// <summary>Định dạng đầy đủ thông tin vị trí lưu trữ (Mã, Tên, Tầng, Phòng, Kệ).</summary>
    public static string FormatLocation(Location loc)
    {
        var title = string.IsNullOrWhiteSpace(loc.LocationCode)
            ? loc.LocationName
            : $"{loc.LocationCode} - {loc.LocationName}";
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(loc.Floor)) parts.Add($"Tầng {loc.Floor}");
        if (!string.IsNullOrWhiteSpace(loc.Room)) parts.Add($"Phòng {loc.Room}");
        if (!string.IsNullOrWhiteSpace(loc.Shelf)) parts.Add($"Kệ {loc.Shelf}");
        return parts.Count > 0 ? $"{title} ({string.Join(", ", parts)})" : title;
    }
}
