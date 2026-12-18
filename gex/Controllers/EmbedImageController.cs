using gex.Common.Models;
using gex.Common.Models.Options;
using gex.Models.Internal;
using gex.Services;
using gex.Services.ImageGenerator;
using gex.Services.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Controllers {

    [Route("embed-image")]
    public class EmbedImageController : ControllerBase {

        private readonly ILogger<EmbedImageController> _Logger;
        private readonly IOptions<FileStorageOptions> _Options;
        private readonly ICurrentAccount _CurrentUser;
        private readonly AppPermissionRepository _PermissionRepository;

        private readonly ClanEmbedImageGenerator _ClanEmbedImageGenerator;
        private readonly MatchEmbedImageGenerator _MatchEmbedImageGenerator;

        public EmbedImageController(ILogger<EmbedImageController> logger,
            IOptions<FileStorageOptions> options, ICurrentAccount currentUser,
            AppPermissionRepository permissionRepository, ClanEmbedImageGenerator clanEmbedImageGenerator,
            MatchEmbedImageGenerator matchEmbedImageGenerator) {

            _Logger = logger;
            _Options = options;
            _CurrentUser = currentUser;

            _ClanEmbedImageGenerator = clanEmbedImageGenerator;
            _PermissionRepository = permissionRepository;
            _MatchEmbedImageGenerator = matchEmbedImageGenerator;
        }

        /// <summary>
        ///     get clan embed image
        /// </summary>
        /// <param name="clanID">ID of the clan</param>
        /// <param name="bypassCache"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        [HttpGet("clan/{clanID}")]
        public async Task<IActionResult> Clan(string clanID,
            [FromQuery] bool bypassCache = false,
            CancellationToken cancel = default
        ) {

            return await _Process(_ClanEmbedImageGenerator, "clan", clanID, bypassCache, cancel);
        }

        /// <summary>
        ///     get match embed image
        /// </summary>
        /// <param name="gameID">ID of the match</param>
        /// <param name="bypassCache"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        [HttpGet("match/{gameID}")]
        public async Task<IActionResult> Match(string gameID,
            [FromQuery] bool bypassCache = false,
            CancellationToken cancel = default
        ) {

            return await _Process(_MatchEmbedImageGenerator, "match", gameID, bypassCache, cancel);
        }

        /////////////////////////////////////////////////////////////////////
        // helper methods
        /////////////////////////////////////////////////////////////////////

        private async Task<IActionResult> _Process<T>(AbstractImageGenerator<T> generator,
            string section, T key, bool bypassCache, CancellationToken cancel) {

            AppAccount? currentUser = null;
            if (bypassCache == true) {
                currentUser = await _CurrentUser.Get(cancel);

                bypassCache = currentUser != null;
                if (currentUser != null) {
                    bypassCache = await _PermissionRepository.HasPermission(currentUser.ID, [AppPermission.GEX_DEV], cancel);
                }
            }

            string keyS = key!.ToString()!;
            if (_NeedsRedraw(section, keyS) == true && bypassCache == false) {
                return _GetReadResult(section, keyS);
            }

            if (bypassCache == true) {
                _Logger.LogDebug($"user bypassed cache to load embed [section={section}] [key={key}] [user={currentUser?.Name}]");
            }

            return await _GenerateImage<T>(generator, section, key, cancel);
        }

        /// <summary>
        ///     generate an image given a generator, section and key
        /// </summary>
        /// <typeparam name="T">type of the key</typeparam>
        /// <param name="generator">generator that will create the image</param>
        /// <param name="section">section this type of image is, such as "clan"</param>
        /// <param name="key">unique key within this section that uniquely identifies the entry</param>
        /// <param name="cancel">cancellation token</param>
        /// <returns></returns>
        private async Task<IActionResult> _GenerateImage<T>(AbstractImageGenerator<T> generator, string section, T key, CancellationToken cancel) {
            Result<byte[], string> ret = await generator.Generate(key, cancel);

            if (ret.IsOk == false) {
                return BadRequest($"failed to generate image: {ret.Error}");
            }

            string keyS = key!.ToString()!;

            string path = _GetPath(section, keyS);
            await _SaveImage(section, keyS, ret.Value, cancel);

            FileStream image = System.IO.File.OpenRead(path);
            return File(image, "image/png", null, false);
        }

        /// <summary>
        ///     get the path that an image for a section and key would exist
        /// </summary>
        /// <param name="section"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        private string _GetPath(string section, string key) {
            return Path.Join(_Options.Value.EmbedLocation, section, key + ".png");
        }

        /// <summary>
        ///     check if an image needs a redraw
        /// </summary>
        /// <param name="section"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        private bool _NeedsRedraw(string section, string key) {
            if (_HasImage(section, key) == false) {
                return true;
            }

            string path = _GetPath(section, key);
            FileInfo fi = new(path);

            return (DateTime.UtcNow - fi.CreationTimeUtc) > TimeSpan.FromMinutes(60);
        }

        private IActionResult _GetReadResult(string section, string key) {
            FileStream image = System.IO.File.OpenRead(_GetPath(section, key));
            return File(image, "image/png", null, false);
        }

        private async Task _SaveImage(string section, string key, byte[] data, CancellationToken cancel) {
            string path = _GetPath(section, key);
            Directory.CreateDirectory(Path.Join(_Options.Value.EmbedLocation, section));
            await System.IO.File.WriteAllBytesAsync(path, data, cancel);
            _Logger.LogDebug($"wrote embed image [path={path}] [section={section}] [key={key}] [size={data.Length}]");
        }

        private bool _HasImage(string section, string key) {
            string path = _GetPath(section, key);
            return System.IO.File.Exists(path);
        }

    }
}
