using System.Globalization;
using System.Text;
using QRCoder;

namespace keymaster.Extensions;

/// <summary>
/// Tegner en QR-kode som SVG på serveren (pakken QRCoder), så der hverken skal JavaScript eller CDN til.
/// SVG'en har ingen style-attributter og overholder derfor Content-Security-Policy.
/// </summary>
public static class QrCodeHelper
{
    public static string ToSvg(string text, string label)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        var matrix = data.ModuleMatrix;
        var size = matrix.Count;

        // Én sti med en rektangel pr. sammenhængende mørkt stykke af hver række.
        var path = new StringBuilder();
        for (var y = 0; y < size; y++)
        {
            var row = matrix[y];
            var x = 0;
            while (x < size)
            {
                if (!row[x])
                {
                    x++;
                    continue;
                }

                var start = x;
                while (x < size && row[x])
                {
                    x++;
                }

                path.Append(CultureInfo.InvariantCulture, $"M{start},{y}h{x - start}v1h-{x - start}z");
            }
        }

        var encodedLabel = System.Net.WebUtility.HtmlEncode(label);
        return $"<svg xmlns=\"http://www.w3.org/2000/svg\" class=\"qr\" viewBox=\"0 0 {size} {size}\" role=\"img\" aria-label=\"{encodedLabel}\" shape-rendering=\"crispEdges\">" +
               $"<rect width=\"{size}\" height=\"{size}\" fill=\"#ffffff\"/><path d=\"{path}\" fill=\"#000000\"/></svg>";
    }
}
