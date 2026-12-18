using gex.Common.Code.ExtensionMethods;
using gex.Common.Models;
using gex.Common.Models.Match;
using gex.Common.Services.Repository;
using gex.Common.Services.Repository.Match;
using gex.Common.Services.Util;
using Microsoft.Extensions.Logging;
using SkiaSharp;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.ImageGenerator {

    public class MatchEmbedImageGenerator : AbstractImageGenerator<string> {

        private readonly ILogger<MatchEmbedImageGenerator> _Logger;
        private readonly BarMatchRepository _MatchRepository;
        private readonly IBarMatchBuilderUtil _MatchBuilder;
        private readonly BarMatchTitleUtilService _MatchTitleUtil;
        private readonly MapImageRepository _MapImageRepository;

        public MatchEmbedImageGenerator(ILogger<MatchEmbedImageGenerator> logger,
            BarMatchRepository matchRepository, IBarMatchBuilderUtil matchBuilder,
            BarMatchTitleUtilService matchTitleUtil, MapImageRepository mapImageRepository
        ) : base(480, 240) {

            _MatchRepository = matchRepository;
            _MatchBuilder = matchBuilder;
            _MatchTitleUtil = matchTitleUtil;
            _MapImageRepository = mapImageRepository;
            _Logger = logger;
        }

        protected override async Task<Result<bool, string>> Draw(string key, SKCanvas canvas, CancellationToken cancel) {
            BarMatch? match = await _MatchRepository.GetByID(key, cancel);
            if (match == null) {
                return $"missing match {key}";
            }

            Result<Maybe<BarMatch>, string> built = await _MatchBuilder.BuildMatch(key, new IBarMatchBuilderUtil.BuildOptions() {
                IncludeAllyTeams = true,
                IncludePlayers = true,
                IncludeTeams = true,
            }, null, cancel);

            if (built.IsOk == false) {
                return $"failed to build match: {built.Error}";
            }

            if (built.Value.Has() == false) {
                return $"failed to get match: Maybe returned false for match";
            }

            using SKPaint paint = new() {
                IsAntialias = true,
                Style = SKPaintStyle.Fill
            };

            BarMatch m = built.Value.Get();

            Result<string, string> mapPath = await _MapImageRepository.GetMapPath(m.MapName, "texture-mq");

            if (mapPath.IsOk == false) {
                _Logger.LogWarning($"failed to find map image for match [gameID={m.ID}] [map={m.MapName}]");
            } else {
                DrawImage(canvas, mapPath.Value, 0, -60, new SKImageInfo(480, 480));
                canvas.Save();
                canvas.Scale(-1, 1, 0, 0);
                DrawImage(canvas, mapPath.Value, 0, 0, new SKImageInfo(240, 240));
                canvas.Restore();

                using SKShader shader = SKShader.CreateLinearGradient(
                    new SKPoint(0, 120),
                    new SKPoint(480, 120),
                    colors: [
                        new SKColor(0x11, 0x11, 0x11, 0x20),
                        new SKColor(0x00, 0x00, 0x00, 0xCC),
                    ],
                    SKShaderTileMode.Clamp
                );

                using SKPaint bgPaint = new SKPaint() {
                    IsAntialias = true,
                    Shader = shader,
                };

                canvas.DrawRect(0, 0, 480, 240, bgPaint);
            }

            string title = await _MatchTitleUtil.GetTitle(m, cancel);

            DrawText(canvas, $"{m.Map}", 8, 0, size: 48, align: SKTextAlign.Left, color: SKColors.White, stroke: SKColors.Black);
            DrawText(canvas, $"{m.StartTime:yyyy-MM-dd}", 8, 48, size: 48, align: SKTextAlign.Left, color: SKColors.White, stroke: SKColors.Black);
            DrawText(canvas, $"Duration: {TimeSpan.FromSeconds(m.DurationFrameCount / 30).GetRelativeFormat()}", 8, 96, size: 36, color: SKColors.White, stroke: SKColors.Black);

            return true;
        }

    }
}
