using System.Net;
using System.Text;

namespace SLib23T1080004.WebApp;

/// <summary>Tạo mã vạch chuẩn Code 128B dạng vector SVG phục vụ hiển thị và in hàng loạt.</summary>
public static class BarcodeHelper
{
    private static readonly string[] Patterns =
    {
        "212222","222122","222221","121223","121322","131222","122213","122312","132212","221213",
        "221312","231212","112232","122132","122231","113222","123122","123221","223211","221132",
        "221231","213212","223112","312131","311222","321122","321221","312212","322112","322211",
        "212123","212321","232121","111323","131123","131321","112313","132113","132311","211313",
        "231113","231311","112133","112331","132131","113123","113321","133121","313121","211331",
        "231131","213113","213311","213131","311123","311321","331121","312113","312311","332111",
        "314111","221411","431111","111224","111422","121124","121421","141122","141221","112214",
        "112412","122114","122411","142112","142211","241211","221114","413111","241112","134111",
        "111242","121142","121241","114212","124112","124211","411212","421112","421211","212141",
        "214121","412121","111143","111341","131141","114113","114311","411113","411311","113141",
        "114131","311141","411131","211412","211214","211232","2331112"
    };

    /// <summary>Sinh chuỗi SVG mã vạch Code 128B cho giá trị đầu vào.</summary>
    public static string RenderCode128Svg(string? text, int barHeight = 52)
    {
        var value = (text ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(value)) return string.Empty;

        var codes = new List<int> { 104 }; // Start Code B
        int checksum = 104;
        int pos = 1;

        foreach (char ch in value)
        {
            int ascii = ch;
            int code = ascii is >= 32 and <= 126 ? ascii - 32 : 0;
            codes.Add(code);
            checksum += code * pos++;
        }

        codes.Add(checksum % 103);
        codes.Add(106); // Stop

        const int quietZone = 10;
        int totalUnits = quietZone * 2;
        foreach (int c in codes)
            foreach (char w in Patterns[c])
                totalUnits += w - '0';

        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {totalUnits} {barHeight}\" preserveAspectRatio=\"none\" style=\"width:100%;height:{barHeight}px;display:block;\" role=\"img\" aria-label=\"{WebUtility.HtmlEncode(value)}\">");
        sb.Append($"<rect width=\"{totalUnits}\" height=\"{barHeight}\" fill=\"#ffffff\"/>");

        int x = quietZone;
        foreach (int c in codes)
        {
            string pattern = Patterns[c];
            for (int i = 0; i < pattern.Length; i++)
            {
                int w = pattern[i] - '0';
                if (i % 2 == 0)
                    sb.Append($"<rect x=\"{x}\" y=\"0\" width=\"{w}\" height=\"{barHeight}\" fill=\"#000000\"/>");
                x += w;
            }
        }

        sb.Append("</svg>");
        return sb.ToString();
    }
}

