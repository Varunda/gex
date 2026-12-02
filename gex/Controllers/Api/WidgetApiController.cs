using gex.Code;
using gex.Common.Models.Bar;
using gex.Common.Services.Db.Match;
using gex.Models;
using gex.Models.Internal;
using gex.Services.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Controllers.Api {

    [ApiController]
    [Route("/api/widget")]
    public class WidgetApiController : ApiControllerBase {

        private readonly ILogger<WidgetApiController> _Logger;
        private readonly BarWidgetIgnoredHashRepository _IgnoredWidgetRepository;
        private readonly IBarMatchPlayerWidgetDb _PlayerWidgetDb;

        public WidgetApiController(ILogger<WidgetApiController> logger,
            BarWidgetIgnoredHashRepository ignoredWidgetRepository, IBarMatchPlayerWidgetDb playerWidgetDb) {

            _Logger = logger;
            _IgnoredWidgetRepository = ignoredWidgetRepository;
            _PlayerWidgetDb = playerWidgetDb;
        }

        /// <summary>
        ///     get all <see cref="BarWidgetIgnoredHash"/>s
        /// </summary>
        /// <param name="cancel"></param>
        /// <response code="200">
        ///     the response will contain a list of <see cref="BarWidgetIgnoredHash"/>s
        /// </response>
        [HttpGet("ignored")]
        [PermissionNeeded(AppPermission.GEX_DEV)]
        [Authorize]
        public async Task<ApiResponse<List<BarWidgetIgnoredHash>>> GetAll(CancellationToken cancel = default) {
            List<BarWidgetIgnoredHash> all = await _IgnoredWidgetRepository.GetAll(cancel);

            return ApiOk(all);
        }

        /// <summary>
        ///     create a new <see cref="BarWidgetIgnoredHash"/> entry
        /// </summary>
        /// <param name="hash">hash of the widget, case-sensitive</param>
        /// <param name="note">note describing why this widget is ignored</param>
        /// <param name="cancel">cancellation token</param>
        /// <response code="200">
        ///     the new <see cref="BarWidgetIgnoredHash"/> was created
        /// </response>
        /// <response code="400">
        ///     one of the following validation errors occured:
        ///     <ul>
        ///         <li><paramref name="hash"/> was empty</li>
        ///         <li><paramref name="hash"/> is a hash that is already in the DB</li>
        ///     </ul>
        /// </response>
        [HttpPost("ignored")]
        [PermissionNeeded(AppPermission.GEX_DEV)]
        [Authorize]
        public async Task<ApiResponse> Insert(
            [FromQuery] string hash,
            [FromQuery] string note,
            CancellationToken cancel = default
        ) {
            if (string.IsNullOrEmpty(hash)) {
                return ApiBadRequest($"{nameof(hash)} cannot be empty");
            }

            List<BarWidgetIgnoredHash> all = await _IgnoredWidgetRepository.GetAll(cancel);
            if (all.FirstOrDefault(iter => iter.Hash == hash) != null) {
                return ApiBadRequest($"hash {hash} already ignored");
            }

            BarWidgetIgnoredHash ignoredHash = new();
            ignoredHash.Hash = hash;
            ignoredHash.Note = note;
            ignoredHash.Timestamp = DateTime.UtcNow;

            await _IgnoredWidgetRepository.Insert(ignoredHash, cancel);

            return ApiOk();
        }

        /// <summary>
        ///     delete a <see cref="BarWidgetIgnoredHash"/> by hash
        /// </summary>
        /// <param name="hash">hash to delete</param>
        /// <param name="cancel">cancellation token</param>
        /// <response code="200">
        ///     if a <see cref="BarWidgetIgnoredHash"/> with <see cref="BarWidgetIgnoredHash.Hash"/> of <paramref name="hash"/>
        ///     exists, it was deleted. if there is no matching hash, this is also returned
        /// </response>
        [HttpDelete("ignored")]
        [PermissionNeeded(AppPermission.GEX_DEV)]
        [Authorize]
        public async Task<ApiResponse> Delete(string hash, CancellationToken cancel = default) {
            await _IgnoredWidgetRepository.Delete(hash, cancel);

            return ApiOk();
        }

    }
}
