using gex.Models.Clan;
using gex.Models.Queues;
using gex.Services.Db.Clan;
using gex.Services.Queues;
using ImageMagick;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Code.Commands {

    [Command]
    public class ClanCommand {

        private readonly ILogger<ClanCommand> _Logger;
        private readonly BaseQueue<BarClanMemberUpdateQueueEntry> _Queue;
        private readonly BarClanDiscoveryDb _ClanDiscoveryDb;

        public ClanCommand(IServiceProvider services) {
            _Logger = services.GetRequiredService<ILogger<ClanCommand>>();
            _Queue = services.GetRequiredService<BaseQueue<BarClanMemberUpdateQueueEntry>>();
            _ClanDiscoveryDb = services.GetRequiredService<BarClanDiscoveryDb>();
        }

        public async Task Update(string clanId) {
            clanId = clanId.ToLower();
            _Logger.LogInformation($"performing clan member update [clanId={clanId}]");

            using CancellationTokenSource cts = new(TimeSpan.FromMinutes(3));
            List<BarClanDiscoveryEntry> discs = await _ClanDiscoveryDb.GetEntries(cts.Token);

            List<long> userIDs = discs.Where(iter => iter.Tag.ToLower() == clanId)
                .Select(iter => iter.UserID).ToList();

            if (userIDs.Count == 0) {
                _Logger.LogInformation($"ignoring clan member update due to having 0 members [clanId={clanId}]");
                return;
            }

            _Queue.Queue(new BarClanMemberUpdateQueueEntry() {
                 ClanID = clanId,
                 UserIDs = userIDs,
                 Force = true,
            });
            _Logger.LogInformation($"queued clan member update [clanId={clanId}]");
        }

        public async Task DiscoverAll() {
            _Logger.LogInformation($"performing discovery for all names");

            using CancellationTokenSource cts = new(TimeSpan.FromMinutes(3));
            List<BarClanDiscoveryEntry> discs = await _ClanDiscoveryDb.GetEntries(cts.Token);

            HashSet<string> clans = [..discs.Select(iter => iter.Tag.ToLower())];

            foreach (string clan in clans) {
                List<long> userIDs = discs.Where(iter => iter.Tag.ToLower() == clan)
                    .Select(iter => iter.UserID).ToList();

                _Queue.Queue(new BarClanMemberUpdateQueueEntry() {
                     ClanID = clan,
                     UserIDs = userIDs,
                     Force = true,
                });
            }
        }

    }
}
