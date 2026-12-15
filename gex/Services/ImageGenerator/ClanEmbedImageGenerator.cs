using gex.Common.Code.ExtensionMethods;
using gex.Common.Models;
using gex.Common.Models.Map;
using gex.Common.Models.Options;
using gex.Common.Services.Repository;
using gex.Models.Clan;
using gex.Services.Db.Clan;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SkiaSharp;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.ImageGenerator {

    public class ClanEmbedImageGenerator : AbstractImageGenerator<string> {

        private readonly ILogger<ClanEmbedImageGenerator> _Logger;
        private readonly IOptions<FileStorageOptions> _StorageOptions;

        private readonly BarClanDb _ClanDb;
        private readonly MapImageRepository _MapImageRepository;
        private readonly BarMapRepository _MapRepository;

        public ClanEmbedImageGenerator(ILogger<ClanEmbedImageGenerator> logger,
            BarClanDb clanDb, IOptions<FileStorageOptions> storageOptions,
            MapImageRepository mapImageRepository, BarMapRepository mapRepository)
        : base(480, 280) {

            _Logger = logger;
            _ClanDb = clanDb;
            _StorageOptions = storageOptions;
            _MapImageRepository = mapImageRepository;
            _MapRepository = mapRepository;
        }

        protected override async Task<Result<bool, string>> Draw(string key, SKCanvas canvas, CancellationToken cancel) {
            BarClan? clan = await _ClanDb.GetByID(key.ToLower(), cancel);
            if (clan == null) {
                return $"missing clan {key}";
            }

            using SKPaint circlePaint = new() {
                IsAntialias = true,
                Style = SKPaintStyle.Fill
            };

            if (clan.FavoriteMap != "") {
                BarMap? map = await _MapRepository.GetByName(clan.FavoriteMap, cancel);
                if (map == null) {
                    _Logger.LogWarning($"failed to get map of favorite map for clan [clanID={key}] [map={clan.FavoriteMap}]");
                } else {
                    Result<string, string> mapPath = await _MapImageRepository.GetMapPath(map.FileName, "texture-mq");

                    if (mapPath.IsOk == false) {
                        _Logger.LogWarning($"failed to get map image of favorite map for clan [clanID={key}] [map={clan.FavoriteMap}] [error={mapPath.Error}]");
                    } else {
                        DrawImage(canvas, mapPath.Value, 0, -100, new SKImageInfo(480, 480));
                    }
                }
            }

            circlePaint.Color = SKColors.White;
            circlePaint.Color = circlePaint.Color.WithAlpha(0x80);
            canvas.DrawRect(0, 0, 480, 124, circlePaint);

            DrawText(canvas, clan.Tag, (480 / 2), -24, size: 124, align: SKTextAlign.Center);
            DrawText(canvas, $"Members: {clan.PlayerCount}", 8, 120, size: 36, color: SKColors.White, stroke: SKColors.Black);
            DrawText(canvas, $"Rank: {clan.Rank}{clan.Rank.GetOrdinal()}", 8, 158, size: 36, color: SKColors.White, stroke: SKColors.Black);
            DrawText(canvas, $"Map: {clan.FavoriteMap}", 8, 196, size: 36, color: SKColors.White, stroke: SKColors.Black);

            return true;
        }

    }
}
