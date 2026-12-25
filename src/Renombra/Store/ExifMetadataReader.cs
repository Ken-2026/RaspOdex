using System.IO;
using Windows.Storage;

namespace Renombra.Core;

public static class ExifMetadataReader
{
    public static bool IsAvailable => true;

    public static async Task<IReadOnlyDictionary<string, FileMetadata>> ReadAsync(
        IReadOnlyList<string> paths, CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<string, FileMetadata>(StringComparer.OrdinalIgnoreCase);
        string[] fields = ["System.Photo.LensModel", "System.Photo.ISOSpeed", "System.Photo.FocalLength",
            "System.Photo.FNumber", "System.Photo.ExposureTime"];
        foreach (var path in paths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(path)).AsTask(cancellationToken);
                if (file.ContentType.StartsWith("video/", StringComparison.OrdinalIgnoreCase))
                {
                    var video = await file.Properties.GetVideoPropertiesAsync().AsTask(cancellationToken);
                    DateTimeOffset? encoded = null;
                    try
                    {
                        const string key = "System.Media.DateEncoded";
                        var values = await file.Properties.RetrievePropertiesAsync([key]).AsTask(cancellationToken);
                        if (values.TryGetValue(key, out var value) && value is DateTimeOffset stamp && stamp.Year > 1601)
                            encoded = stamp.ToUniversalTime();
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or System.Runtime.InteropServices.COMException)
                    {
                        // La fecha es opcional. Conservar dimensiones y GPS si Windows los entregó.
                    }
                    var latitude = video.Latitude;
                    var longitude = video.Longitude;
                    if (latitude is null && longitude is null && Mp4Location.Read(path) is { } location)
                        (latitude, longitude) = location;
                    result[path] = new FileMetadata(null,
                        Width: (int)video.Width, Height: (int)video.Height)
                        { EncodedUtc = encoded, Latitude = latitude, Longitude = longitude };
                    continue;
                }
                var photo = await file.Properties.GetImagePropertiesAsync().AsTask(cancellationToken);
                var extra = await photo.RetrievePropertiesAsync(fields).AsTask(cancellationToken);
                string Value(string key) => extra.TryGetValue("System.Photo." + key, out var item) ? item?.ToString() ?? "" : "";
                result[path] = new FileMetadata(photo.DateTaken.Year <= 1601 ? null : photo.DateTaken.DateTime,
                    photo.CameraModel ?? "", (int)photo.Width, (int)photo.Height)
                {
                    Latitude = photo.Latitude, Longitude = photo.Longitude, Make = photo.CameraManufacturer ?? "",
                    Lens = Value("LensModel"), Iso = Value("ISOSpeed"), Exposure = Value("ExposureTime"),
                    FocalLength = Value("FocalLength"), Aperture = Value("FNumber")
                };
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or System.Runtime.InteropServices.COMException)
            {
                // Un archivo sin propiedades legibles no debe impedir leer el resto.
            }
        }
        return result;
    }
}
