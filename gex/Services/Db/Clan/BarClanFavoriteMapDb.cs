using Dapper;
using gex.Common.Code.ExtensionMethods;
using gex.Common.Services.Db;
using gex.Models.Clan;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Db.Clan {

    public class BarClanFavoriteMapDb {

        private readonly ILogger<BarClanFavoriteMapDb> _Logger;
        private readonly IDbHelper _DbHelper;

        public BarClanFavoriteMapDb(ILogger<BarClanFavoriteMapDb> logger,
            IDbHelper dbHelper) {

            _Logger = logger;
            _DbHelper = dbHelper;
        }

        public async Task<List<BarClanFavoriteMap>> GetByClanID(string clanID, CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            return await conn.QueryListAsync<BarClanFavoriteMap>(
                @"SELECT * FROM bar_clan_favorite_map WHERE clan_id = @ClanID;",
                new { ClanID = clanID.ToLower() },
                cancel
            );
        }

        public async Task UpdateList(List<BarClanFavoriteMap> favs, CancellationToken cancel) {
            if (favs.Count == 0) {
                return;
            }

            string clan = favs[0].ClanID;
            if (favs.FirstOrDefault(iter => iter.ClanID != clan) != null) {
                throw new ArgumentException($"can only submit an update for a single clan");
            }

            await DeleteByClanID(clan, cancel);

            foreach (BarClanFavoriteMap fav in favs) {
                await Insert(fav, cancel);
            }
        }

        private async Task Insert(BarClanFavoriteMap fav, CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            using DbCommand cmd = await _DbHelper.Command(conn, @"
                INSERT INTO bar_clan_favorite_map (
                    clan_id, map_name, play_count, last_played, win_count, loss_count
                ) VALUES (
                    @ClanID, @MapName, @PlayCount, @LastPlayed, @WinCount, @LossCount
                );
            ", cancel);

            cmd.AddParameter("ClanID", fav.ClanID.ToLower());
            cmd.AddParameter("MapName", fav.MapName);
            cmd.AddParameter("PlayCount", fav.PlayCount);
            cmd.AddParameter("LastPlayed", fav.LastPlayed);
            cmd.AddParameter("WinCount", fav.WinCount);
            cmd.AddParameter("LossCount", fav.LossCount);
            await cmd.PrepareAsync(cancel);

            await cmd.ExecuteNonQueryAsync(cancel);
            await conn.CloseAsync();
        }

        private async Task DeleteByClanID(string clanID, CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            using DbCommand cmd = await _DbHelper.Command(conn, @"
                DELETE FROM bar_clan_favorite_map
                    WHERE clan_id = @ClanID;
            ", cancel);

            cmd.AddParameter("ClanID", clanID.ToLower());
            await cmd.PrepareAsync(cancel);

            await cmd.ExecuteNonQueryAsync(cancel);
            await conn.CloseAsync();
        }

    }
}
