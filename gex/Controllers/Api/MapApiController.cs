using gex.Code;
using gex.Common.Code.ExtensionMethods;
using gex.Common.Models;
using gex.Common.Models.Map;
using gex.Common.Models.Options;
using gex.Common.Services.Parser;
using gex.Common.Services.Repository;
using gex.Common.Services.Repository.Match;
using gex.Models;
using gex.Models.Internal;
using gex.Services.Db.Map;
using gex.Services.Migrations;
using gex.Services.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Controllers.Api {

    [ApiController]
    [Route("/api/map")]
    public class MapApiController : ApiControllerBase {

        private readonly ILogger<MapApiController> _Logger;
        private readonly BarMapRepository _MapRepository;
        private readonly StartSpotDataRepository _StartSpotDataRepository;
        private readonly BarMatchTeamRepository _TeamRepository;
        private readonly BarMatchPlayerStartSpotMigration _PlayerStartSpotMigration;
        private readonly IOptions<FileStorageOptions> _StorageOptions;
        private readonly BarMapParser _MapParser;
        private readonly BarMapDataRepository _MapDataRepository;

        public MapApiController(ILogger<MapApiController> logger,
            BarMapRepository mapRepository, StartSpotDataRepository startSpotDataRepository,
            BarMatchPlayerStartSpotMigration playerStartSpotMigration, BarMatchTeamRepository teamRepository,
            IOptions<FileStorageOptions> storageOptions, BarMapParser mapParser,
            BarMapDataRepository mapDataRepository) {

            _Logger = logger;
            _MapRepository = mapRepository;
            _StartSpotDataRepository = startSpotDataRepository;
            _PlayerStartSpotMigration = playerStartSpotMigration;
            _TeamRepository = teamRepository;
            _StorageOptions = storageOptions;
            _MapParser = mapParser;
            _MapDataRepository = mapDataRepository;
        }

        /// <summary>
        ///		get a <see cref="BarMap"/> by its <see cref="BarMap.FileName"/>
        /// </summary>
        /// <param name="filename">filename of the map to get</param>
        /// <param name="cancel">cancellation token</param>
        /// <response code="200">
        ///		the response will contain the <see cref="BarMap"/> with the <see cref="BarMap.FileName"/>
        ///		of <paramref name="filename"/>
        /// </response>
        /// <response code="204">
        ///		no <see cref="BarMap"/> with <see cref="BarMap.FileName"/> of <paramref name="filename"/> exists
        /// </response>
        [HttpGet("{filename}")]
        public async Task<ApiResponse<BarMap>> Get(string filename,
            CancellationToken cancel = default) {

            BarMap? map = await _MapRepository.GetByFileName(filename, cancel);
            if (map == null) {
                return ApiNoContent<BarMap>();
            }

            map.StartPositionData = await _StartSpotDataRepository.GetLatestByMapFilename(filename, cancel);

            return ApiOk(map);
        }

        /// <summary>
        ///     api method to get all maps that Gex knows about
        /// </summary>
        /// <param name="cancel">cancellation token</param>
        /// <response code="200">
        ///     the response will contain a list of <see cref="BarMap"/>s
        /// </response>
        [HttpGet("all")]
        public async Task<ApiResponse<List<BarMap>>> GetAll(CancellationToken cancel) {
            List<BarMap> maps = await _MapRepository.GetAll(cancel);
            return ApiOk(maps);
        }

        /// <summary>
        ///     get the <see cref="BarMapData"/> for a specific map
        /// </summary>
        /// <param name="mapFilename">filename of the map (without the .sd7). case insensitive</param>
        /// <param name="includeHeader">will the <see cref="BarMapData.Header"/> be populated? defaults to true</param>
        /// <param name="includeHeightMap">
        ///     will <see cref="BarMapFileHeader.HeightMap"/> be populated?
        ///     implies <paramref name="includeHeader"/> of true, defaults to false
        /// </param>
        /// <param name="includeMetalSpots">will <see cref="BarMapData.MetalSpots"/> be populated? defaults to false</param>
        /// <param name="includeGeothermals">
        ///     will <see cref="BarMapData.GeothermalCount"/> be provided, and <see cref="BarMapData.Features"/> include ONLY
        ///     geothermal vents? this parameter is ignored if <paramref name="includeFeatures"/> or <paramref name="includeFeatureList"/> is true.
        ///     defaults to false
        /// </param>
        /// <param name="includeFeatures">
        ///     will the features of the map be parsed, providing the following? 
        ///     <see cref="BarMapData.FeatureSet"/>, <see cref="BarMapData.ReclaimableEnergy"/>,
        ///     <see cref="BarMapData.ReclaimableMetal"/> and <see cref="BarMapData.GeothermalCount"/>?
        ///     NOTE: <see cref="BarMapData.Features"/> is NOT included in this, set <paramref name="includeFeatureList"/>
        ///     if this data is wanted.
        ///     <br/>
        ///     defaults to false
        /// </param>
        /// <param name="includeFeatureList">
        ///     will <see cref="BarMapData.Features"/> be returned? implies <paramref name="includeFeatures"/> of true.
        ///     defaults to false
        /// </param>
        /// <param name="cancel">cancellation token</param>
        /// 
        /// <response code="200">
        ///     the response will contain the <see cref="BarMapData"/> for the <see cref="BarMapData.FileName"/>
        ///     of <paramref name="mapFilename"/>
        /// </response>
        /// <response code="404">
        ///     no file matching <paramref name="mapFilename"/> was found
        /// </response>
        /// <response code="500">
        ///     the map parser failed in some way
        /// </response>
        [HttpGet("{mapFilename}/data")]
        public async Task<ApiResponse<BarMapData>> GetMapData(string mapFilename,
            [FromQuery] bool includeHeader = true,
            [FromQuery] bool includeHeightMap = false,
            [FromQuery] bool includeMetalSpots = false,
            [FromQuery] bool includeGeothermals = false,
            [FromQuery] bool includeFeatures = false,
            [FromQuery] bool includeFeatureList = false,
            CancellationToken cancel = default
        ) {

            BarMapData? data = await _MapDataRepository.GetByMapFilename(mapFilename, cancel);
            if (data == null) {
                return ApiNotFound<BarMapData>($"{nameof(BarMap)} {mapFilename}");
            }

            BarMapData copy = new(data);

            if (includeHeader == false) {
                copy.Header = new BarMapFileHeader();
            }

            if (includeHeightMap == false) {
                copy.Header.HeightMap = [];
            }

            if (includeMetalSpots == false) {
                copy.MetalSpots = null;
            }

            if (includeFeatureList == false) {
                copy.Features = [];
                copy.FeatureSet = null;
            } else if (includeGeothermals == true) {
                copy.Features = copy.Features.Where(iter => iter.Geothermal == true).ToList();

                HashSet<string> geoventNames = new HashSet<string>(copy.Features.Select(iter => iter.Name));

                copy.FeatureSet!.ObjectList = copy.FeatureSet.ObjectList
                    .Where(iter => geoventNames.Contains(iter.FeatureName)).ToList();
            }

            return ApiOk<BarMapData>(copy);
        }

        /// <summary>
        ///     get the height map of a map
        /// </summary>
        /// <param name="mapFilename"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        [HttpGet("{mapFilename}/height-map")]
        public async Task<IActionResult> GetHeightMap(string mapFilename, CancellationToken cancel = default) {
            Directory.CreateDirectory(Path.Join(_StorageOptions.Value.MapLocation, "height-map"));

            string texturePath = Path.Join(_StorageOptions.Value.MapLocation, "height-map", $"{mapFilename}.png");
            if (System.IO.File.Exists(texturePath)) {
                return File(System.IO.File.OpenRead(texturePath), "image/png");
            }

            string mapPath = Path.Join(_StorageOptions.Value.MapLocation, "maps", (mapFilename + ".sd7").EscapeRecoilFilesytemCharacters());
            if (System.IO.File.Exists(mapPath) == false) {
                return NotFound($"{nameof(BarMap)} {mapFilename}");
            }

            _Logger.LogInformation($"missing texture map for map [mapFilename={mapFilename}]");
            Stopwatch timer = Stopwatch.StartNew();

            Result<BarMapData, string> result = await _MapParser.Parse(mapPath, new BarMapParser.ParseOptions() {
                HeightMap = true,
                Header = true,
                Smts = false,
            }, cancel);

            if (result.IsOk == false) {
                _Logger.LogWarning($"failed to parse map [mapFilename={mapFilename}] [error={result.Error}]");
                return ApiInternalError($"failed to parse map: {result.Error}");
            }

            BarMapData data = result.Value;
            SKBitmap bitmap = new(data.Header.Width + 1, data.Header.Height + 1);
            for (int i = 0; i < data.Header.HeightMap.Length; ++i) {
                int col = i % (data.Header.Width + 1);
                int row = i / (data.Header.Width + 1);

                ushort h = data.Header.HeightMap[i];

                float percent = h / 65536f;
                bitmap.SetPixel(col, row, new SKColor(
                    red: (byte)(percent * 255),
                    green: (byte)(percent * 255),
                    blue: (byte)(percent * 255)
                ));
            }

            long parseMs = timer.ElapsedMilliseconds; timer.Restart();

            SKData png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            await System.IO.File.WriteAllBytesAsync(texturePath, png.ToArray(), CancellationToken.None);
            long saveMs = timer.ElapsedMilliseconds;
            _Logger.LogInformation($"successfully saved map height map [mapFilename={mapFilename}] [parse={parseMs}ms] [save={saveMs}ms]");

            return File(System.IO.File.OpenRead(texturePath), "image/png");
        }

        /// <summary>
        ///     get the texture image of a map
        /// </summary>
        /// <param name="mapFilename"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        [HttpGet("{mapFilename}/texture")]
        public async Task<IActionResult> GetMapTexture(string mapFilename, CancellationToken cancel = default) {
            Directory.CreateDirectory(Path.Join(_StorageOptions.Value.MapLocation, "texture"));

            string texturePath = Path.Join(_StorageOptions.Value.MapLocation, "texture", $"{mapFilename}.png");
            if (System.IO.File.Exists(texturePath)) {
                return File(System.IO.File.OpenRead(texturePath), "image/png");
            }

            string mapPath = Path.Join(_StorageOptions.Value.MapLocation, "maps", (mapFilename + ".sd7").EscapeRecoilFilesytemCharacters());
            if (System.IO.File.Exists(mapPath) == false) {
                return NotFound($"{nameof(BarMap)} {mapFilename}");
            }

            _Logger.LogInformation($"missing texture map for map [mapFilename={mapFilename}]");
            Stopwatch timer = Stopwatch.StartNew();

            Result<BarMapData, string> result = await _MapParser.Parse(mapPath, new BarMapParser.ParseOptions() {
                HeightMap = false,
                Header = true,
                Smts = true,
            }, cancel);

            if (result.IsOk == false) {
                _Logger.LogWarning($"failed to parse map [mapFilename={mapFilename}] [error={result.Error}]");
                return ApiInternalError($"failed to parse map: {result.Error}");
            }

            if (result.Value.Smt is null) {
                throw new InvalidOperationException($"Smt cannot be null");
            }

            long parseMs = timer.ElapsedMilliseconds; timer.Restart();

            SKData png = result.Value.Smt.Bitmap.Encode(SKEncodedImageFormat.Png, 100);
            await System.IO.File.WriteAllBytesAsync(texturePath, png.ToArray(), CancellationToken.None);
            long saveMs = timer.ElapsedMilliseconds;
            _Logger.LogInformation($"successfully saved map texture image [mapFilename={mapFilename}] [parse={parseMs}ms] [save={saveMs}ms]");

            return File(System.IO.File.OpenRead(texturePath), "image/png");
        }

        /// <summary>
        ///     get the normal image of a map
        /// </summary>
        /// <param name="mapFilename"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        [HttpGet("{mapFilename}/normal")]
        public async Task<IActionResult> GetMapNormal(string mapFilename, CancellationToken cancel = default) {
            Directory.CreateDirectory(Path.Join(_StorageOptions.Value.MapLocation, "normal"));

            string texturePath = Path.Join(_StorageOptions.Value.MapLocation, "normal", $"{mapFilename}.png");
            if (System.IO.File.Exists(texturePath)) {
                return File(System.IO.File.OpenRead(texturePath), "image/png");
            }

            string mapPath = Path.Join(_StorageOptions.Value.MapLocation, "maps", (mapFilename + ".sd7").EscapeRecoilFilesytemCharacters());
            if (System.IO.File.Exists(mapPath) == false) {
                return NotFound($"{nameof(BarMap)} {mapFilename}");
            }

            _Logger.LogInformation($"missing normal map for map [mapFilename={mapFilename}]");
            Stopwatch timer = Stopwatch.StartNew();

            Result<BarMapData, string> result = await _MapParser.Parse(mapPath, new BarMapParser.ParseOptions() {
                HeightMap = false,
                Header = true,
                Smts = false,
                Normals = true,
            }, cancel);

            if (result.IsOk == false) {
                _Logger.LogWarning($"failed to parse map [mapFilename={mapFilename}] [error={result.Error}]");
                return ApiInternalError($"failed to parse map: {result.Error}");
            }

            if (result.Value.NormalMap == null) {
                throw new InvalidOperationException($"missing NormalMap");
            }

            long parseMs = timer.ElapsedMilliseconds; timer.Restart();

            using SKData png = result.Value.NormalMap.Encode(SKEncodedImageFormat.Png, 100);
            await System.IO.File.WriteAllBytesAsync(texturePath, png.ToArray(), CancellationToken.None);
            long saveMs = timer.ElapsedMilliseconds;
            _Logger.LogInformation($"successfully saved normal map image [mapFilename={mapFilename}] [parse={parseMs}ms] [save={saveMs}ms]");

            return File(System.IO.File.OpenRead(texturePath), "image/png");
        }

        /// <summary>
        ///     get the specular image for a map
        /// </summary>
        /// <param name="mapFilename"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        [HttpGet("{mapFilename}/specular")]
        public async Task<IActionResult> GetMapSpecular(string mapFilename, CancellationToken cancel = default) {
            Directory.CreateDirectory(Path.Join(_StorageOptions.Value.MapLocation, "specular"));

            string texturePath = Path.Join(_StorageOptions.Value.MapLocation, "specular", $"{mapFilename}.png");
            if (System.IO.File.Exists(texturePath)) {
                return File(System.IO.File.OpenRead(texturePath), "image/png");
            }

            string mapPath = Path.Join(_StorageOptions.Value.MapLocation, "maps", (mapFilename + ".sd7").EscapeRecoilFilesytemCharacters());
            if (System.IO.File.Exists(mapPath) == false) {
                return NotFound($"{nameof(BarMap)} {mapFilename}");
            }

            _Logger.LogInformation($"missing normal map for map [mapFilename={mapFilename}]");
            Stopwatch timer = Stopwatch.StartNew();

            Result<BarMapData, string> result = await _MapParser.Parse(mapPath, new BarMapParser.ParseOptions() {
                HeightMap = false,
                Header = true,
                Specular = true,
            }, cancel);

            if (result.IsOk == false) {
                _Logger.LogWarning($"failed to parse map [mapFilename={mapFilename}] [error={result.Error}]");
                return ApiInternalError($"failed to parse map: {result.Error}");
            }

            if (result.Value.SpeculaMap == null) {
                throw new InvalidOperationException($"missing SpecularMap");
            }

            long parseMs = timer.ElapsedMilliseconds; timer.Restart();

            using SKData png = result.Value.SpeculaMap.Encode(SKEncodedImageFormat.Png, 100);
            await System.IO.File.WriteAllBytesAsync(texturePath, png.ToArray(), CancellationToken.None);
            long saveMs = timer.ElapsedMilliseconds;
            _Logger.LogInformation($"successfully saved normal map image [mapFilename={mapFilename}] [parse={parseMs}ms] [save={saveMs}ms]");

            return File(System.IO.File.OpenRead(texturePath), "image/png");
        }

        /// <summary>
        ///     get the metal map for a map
        /// </summary>
        /// <param name="mapFilename"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        [HttpGet("{mapFilename}/metal")]
        public async Task<IActionResult> GetMetalMap(string mapFilename, CancellationToken cancel = default) {
            Directory.CreateDirectory(Path.Join(_StorageOptions.Value.MapLocation, "metal"));

            string texturePath = Path.Join(_StorageOptions.Value.MapLocation, "metal", $"{mapFilename}.png");
            if (System.IO.File.Exists(texturePath)) {
                return File(System.IO.File.OpenRead(texturePath), "image/png");
            }

            string mapPath = Path.Join(_StorageOptions.Value.MapLocation, "maps", (mapFilename + ".sd7").EscapeRecoilFilesytemCharacters());
            if (System.IO.File.Exists(mapPath) == false) {
                return NotFound($"{nameof(BarMap)} {mapFilename}");
            }

            _Logger.LogInformation($"missing normal map for map [mapFilename={mapFilename}]");
            Stopwatch timer = Stopwatch.StartNew();

            Result<BarMapData, string> result = await _MapParser.Parse(mapPath, new BarMapParser.ParseOptions() {
                HeightMap = false,
                Header = true,
                Specular = false,
                Metal = true,
            }, cancel);

            if (result.IsOk == false) {
                _Logger.LogWarning($"failed to parse map [mapFilename={mapFilename}] [error={result.Error}]");
                return ApiInternalError($"failed to parse map: {result.Error}");
            }

            if (result.Value.Header.MetalMap == null) {
                throw new InvalidOperationException($"missing SpecularMap");
            }

            BarMapData data = result.Value;
            SKBitmap bitmap = new((data.Header.Width / 2), (data.Header.Height / 2));
            for (int i = 0; i < data.Header.MetalMap.Length; ++i) {
                int col = i % (data.Header.Width / 2);
                int row = i / (data.Header.Width / 2);

                byte h = data.Header.MetalMap[i];
                bitmap.SetPixel(col, row, new SKColor(
                    red: h,
                    green: 0,
                    blue: 0
                ));
            }

            long parseMs = timer.ElapsedMilliseconds; timer.Restart();

            using SKData png = bitmap.Encode(SKEncodedImageFormat.Png, 100);
            await System.IO.File.WriteAllBytesAsync(texturePath, png.ToArray(), CancellationToken.None);
            long saveMs = timer.ElapsedMilliseconds;
            _Logger.LogInformation($"successfully saved metal map image [mapFilename={mapFilename}] [parse={parseMs}ms] [save={saveMs}ms]");

            return File(System.IO.File.OpenRead(texturePath), "image/png");
        }

        /// <summary>
        ///     upsert a <see cref="StartSpotSideStartRoleOverride"/>
        /// </summary>
        /// <param name="mapFilename"><see cref="BarMap.FileName"/> to create the override for</param>
        /// <param name="version">version of the <see cref="StartSpotData"/> to create the override for</param>
        /// <param name="position">position to update the role for</param>
        /// <param name="role">role override</param>
        /// <param name="maxRadius">max radius away from the position that can be used</param>
        /// <param name="cancel">cancellation token</param>
        /// <response code="200">
        ///     the <see cref="StartSpotSideStartRoleOverride"/> created
        /// </response>
        /// <response code="404">
        ///     no start spot data exists for the map and version combo given
        /// </response>
        [HttpPost("start-spot-position-role-override")]
        [PermissionNeeded(AppPermission.GEX_MAP_START_SPOT_EDITOR)]
        public async Task<ApiResponse<StartSpotSideStartRoleOverride>> UpdateStartSpotPositionRoleOverrides(
            [FromQuery] string mapFilename,
            [FromQuery] int version,
            [FromQuery] string position,
            [FromQuery] string role,
            [FromQuery] float? maxRadius,
            CancellationToken cancel = default
        ) {

            StartSpotData? data = await _StartSpotDataRepository.GetByVersionAndMapFilename(mapFilename, version, cancel);
            if (data == null) {
                return ApiNotFound<StartSpotSideStartRoleOverride>($"{nameof(StartSpotData)} {mapFilename} {version}");
            }

            StartSpotSideStartRoleOverride @override = new() {
                MapFilename = mapFilename,
                Version = version,
                Position = position,
                Role = role,
                MaxRadius = maxRadius
            };

            await _StartSpotDataRepository.UpsertStartSpotPositionRoleOverride(@override, cancel);
            _Logger.LogInformation($"created override for position [map={mapFilename}] [version={version}] [position={position}] [role={role}]");

            Stopwatch timer = Stopwatch.StartNew();
            await _TeamRepository.UpdateStartSpotRole(@override, cancel);
            _Logger.LogInformation($"updated start spot role names [mapFilename={mapFilename}] [version={version}] "
                + $"[position={position}] [role={role}] [timer={timer.ElapsedMilliseconds}ms]");

            return ApiOk(@override);
        }

        /// <summary>
        ///     recalculate player start spots for a map
        /// </summary>
        /// <param name="mapFilename">name of the map</param>
        /// <param name="cancel">cancellation token</param>
        /// <response code="200">
        ///     the stats for the map were recalculated
        /// </response>
        [HttpPost("{mapFilename}/recalculate-player-start-spots")]
        [Authorize]
        [PermissionNeeded(AppPermission.GEX_DEV)]
        public async Task<ApiResponse> RecalculatePlayerStartSpots(string mapFilename, CancellationToken cancel) {
            BarMap? map = await _MapRepository.GetByFileName(mapFilename, cancel);
            if (map == null) {
                return ApiNotFound($"{nameof(BarMap)} {mapFilename}");
            }

            _Logger.LogDebug($"starting fixing start spots in a thread [map={mapFilename}]");
            // put this task into a different thread, we don't want to wait it
            _ = Task.Run(async () => {
                try {
                    _Logger.LogDebug($"fixing start spot [map={mapFilename}]");
                    using CancellationTokenSource cts = new(TimeSpan.FromMinutes(15));
                    await _PlayerStartSpotMigration.FixMap(map, cts.Token);
                    _Logger.LogInformation($"fixed start spots for map [map={mapFilename}]");
                } catch (Exception ex) {
                    _Logger.LogError(ex, $"failed to fix map start spots [map={mapFilename}]");
                }
            }, CancellationToken.None);

            return ApiOk();
        }

    }
}
