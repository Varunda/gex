using gex.Common.Models;
using SkiaSharp;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.ImageGenerator {

    public abstract class AbstractImageGenerator<T> {

        private static SKTypeface? _AtkinsonHyperlegible = null;
        static AbstractImageGenerator() {
            try {
                _AtkinsonHyperlegible = SKFontManager.Default.CreateTypeface(Path.Join(".", "wwwroot", "font", "AtkinsonHyperlegible-Regular.ttf"));
                if (_AtkinsonHyperlegible == null) {
                    Debug.Fail("failed to load Atkinson Hyperlegible");
                }
            } catch (Exception ex) {
                Console.WriteLine($"failed to create AtkinsonHyperlegible-Regular typeface: {ex.Message}\n{ex}");
            }
        }

        private int _Width;
        private int _Height;

        public AbstractImageGenerator(int width, int height) {
            _Width = width;
            _Height = height;
        }

        public async Task<Result<byte[], string>> Generate(T key, CancellationToken cancel) {
            SKImageInfo info = new(_Width, _Height);
            using SKSurface surface = SKSurface.Create(info);

            SKCanvas canvas = surface.Canvas;
            canvas.Clear(SKColors.White);

            Result<bool, string> success = await Draw(key, canvas, cancel);
            if (success.IsOk == false) {
                return $"failed to draw image: {success.Error}";
            }

            using SKImage image = surface.Snapshot();
            using SKData data = image.Encode(SKEncodedImageFormat.Png, 100);

            return data.ToArray();
        }

        /// <summary>
        ///     perform the actual drawing of the image onto the passed <see cref="SKCanvas"/>
        /// </summary>
        /// <param name="key">key the generator will use to know what to draw</param>
        /// <param name="canvas">canvas to be drawn onto</param>
        /// <param name="cancel">cancellation token</param>
        /// <returns>
        ///     if the draw was successful given the <paramref name="key"/>
        /// </returns>
        protected abstract Task<Result<bool, string>> Draw(T key, SKCanvas canvas, CancellationToken cancel);

        protected void DrawText(SKCanvas canvas, string text, float x, float y,
            SKColor? color = null, float size = 16, SKTextAlign align = SKTextAlign.Left,
            SKColor? stroke = null
        ) {
            using SKFont font = new() {
                Size = size,
                Typeface = _AtkinsonHyperlegible,
            };


            using SKPaint textPaint = new() {
                IsAntialias = true,
                Color = color ?? SKColors.Black,
                Style = SKPaintStyle.Fill,
            };

            canvas.DrawText(text, x, y + size, align, font, textPaint);

            if (stroke != null) {
                using SKPaint strokePaint = new() {
                    IsAntialias = true,
                    Color = stroke.Value,
                    Style = SKPaintStyle.Stroke,
                    BlendMode = SKBlendMode.Darken
                };

                canvas.DrawText(text, x, y + size, align, font, strokePaint);
            }
        }

        protected void DrawImage(SKCanvas canvas, string path, float x, float y, SKImageInfo? resize = null) {
            if (File.Exists(path) == false) {
                throw new ArgumentException($"image at path '{path}' does not exist");
            }

            SKBitmap bitmap = SKBitmap.Decode(path);
            if (resize != null) {
                bitmap = bitmap.Resize(resize.Value, SKSamplingOptions.Default);
            }
            using SKImage img = SKImage.FromBitmap(bitmap);

            canvas.DrawImage(img, x, y);
            bitmap.Dispose();
        }


    }
}
