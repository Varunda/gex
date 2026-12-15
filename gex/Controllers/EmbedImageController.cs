using gex.Common.Models;
using gex.Common.Models.Options;
using gex.Models.Internal;
using gex.Services;
using gex.Services.ImageGenerator;
using gex.Services.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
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

        public EmbedImageController(ILogger<EmbedImageController> logger,
            IOptions<FileStorageOptions> options, ICurrentAccount currentUser,
            AppPermissionRepository permissionRepository,
            ClanEmbedImageGenerator clanEmbedImageGenerator) {

            _Logger = logger;
            _Options = options;
            _CurrentUser = currentUser;

            _ClanEmbedImageGenerator = clanEmbedImageGenerator;
            _PermissionRepository = permissionRepository;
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
            if (_HasImage(section, keyS) == true && bypassCache == false) {
                return _GetReadResult(section, keyS);
            }

            if (bypassCache == true) {
                _Logger.LogDebug($"user bypassed cache to load embed [section={section}] [key={key}] [user={currentUser?.Name}]");
            }

            return await _GenerateImage<T>(generator, section, key, cancel);
        }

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

        private string _GetPath(string section, string key) {
            return Path.Join(_Options.Value.EmbedLocation, section, key + ".png");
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
