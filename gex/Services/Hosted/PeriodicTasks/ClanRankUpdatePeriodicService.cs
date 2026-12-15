using gex.Services.Db.Clan;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Hosted.PeriodicTasks {

    public class ClanRankUpdatePeriodicService : AppBackgroundPeriodicService {

        private readonly BarClanDb _ClanDb;

        public ClanRankUpdatePeriodicService(ILoggerFactory loggerFactory,
            ServiceHealthMonitor healthMon, BarClanDb clanDb)
        : base("clan_rank_update", TimeSpan.FromMinutes(5), loggerFactory, healthMon) {

            _ClanDb = clanDb;
        }

        protected override async Task<string?> PerformTask(CancellationToken cancel) {
            _Logger.LogDebug($"performing clan rank update");

            await _ClanDb.UpdateRankings(cancel);
            _Logger.LogInformation($"updated clan rankings");

            return "updated clank rankings";
        }

    }
}
