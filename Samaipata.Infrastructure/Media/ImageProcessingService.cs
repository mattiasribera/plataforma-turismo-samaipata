using Samaipata.Application.Interfaces;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;
using System.IO;
using System.Threading.Tasks;

namespace Samaipata.Infrastructure.Media;

public class ImageProcessingService : IImageProcessingService
{
    public async Task<Stream> ConvertToWebPAsync(Stream imageStream, int quality = 80, int? maxWidth = null)
    {
        var outputStream = new MemoryStream();
        
        using (var image = await Image.LoadAsync(imageStream))
        {
            if (maxWidth.HasValue && image.Width > maxWidth.Value)
            {
                image.Mutate(x => x.Resize(new ResizeOptions
                {
                    Size = new Size(maxWidth.Value, 0),
                    Mode = ResizeMode.Max
                }));
            }

            var encoder = new WebpEncoder { Quality = quality };
            await image.SaveAsWebpAsync(outputStream, encoder);
        }

        outputStream.Position = 0;
        return outputStream;
    }

    public async Task<Stream> CreateThumbnailAsync(Stream imageStream)
    {
        var outputStream = new MemoryStream();
        
        using (var image = await Image.LoadAsync(imageStream))
        {
            // Miniatura 400x300 usando Crop para consistencia visual
            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(400, 300),
                Mode = ResizeMode.Crop
            }));

            var encoder = new WebpEncoder { Quality = 80 };
            await image.SaveAsWebpAsync(outputStream, encoder);
        }

        outputStream.Position = 0;
        return outputStream;
    }
}
