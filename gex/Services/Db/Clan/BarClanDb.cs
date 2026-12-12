using gex.Common.Code.ExtensionMethods;
using gex.Common.Services.Db;
using gex.Models.Clan;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Db.Clan {

    public class BarClanDb {

        private readonly ILogger<BarClanDb> _Logger;
        private readonly IDbHelper _DbHelper;

        public BarClanDb(ILogger<BarClanDb> logger,
            IDbHelper dbHelper) {

            _Logger = logger;
            _DbHelper = dbHelper;
        }

        public async Task<List<BarClan>> GetAll(CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            return await conn.QueryListAsync<BarClan>(@"SELECT * FROM bar_clan;", cancel);
        }

        public async Task<List<BarClan>> GetVisible(CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            return await conn.QueryListAsync<BarClan>(@"SELECT * FROM bar_clan WHERE visible IS TRUE OR force_visible IS TRUE;", cancel);
        }

        public async Task<BarClan?> GetByID(string clanId, CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            return await conn.QuerySingleAsync<BarClan>(
                @"SELECT * FROM bar_clan WHERE id = @ClanID;",
                new { ClanID = clanId.ToLower() },
                cancel
            );
        }

        public async Task Upsert(BarClan clan, CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            using DbCommand cmd = await _DbHelper.Command(conn, @"
                INSERT INTO bar_clan (
                    id, tag, last_updated, visible, force_visible, certainity,
                    founded, player_count, median_skill, favorite_gamemode, favorite_map
                ) VALUES (
                    @ID, @Tag, @LastUpdated, @Visible, @ForceVisible, @Certainity, 
                    @Founded, @PlayerCount, @MedianSkill, @FavoriteGamemode, @FavoriteMap
                ) ON CONFLICT (id) DO UPDATE
                    SET tag = @Tag,
                        last_updated = @LastUpdated,
                        visible = @Visible,
                        force_visible = @ForceVisible,
                        certainity = @Certainity,
                        founded = @Founded,
                        player_count = @PlayerCount,
                        median_skill = @MedianSkill,
                        favorite_gamemode = @FavoriteGamemode,
                        favorite_map = @FavoriteMap;
            ", cancel);

            cmd.AddParameter("ID", clan.ID);
            cmd.AddParameter("Tag", clan.Tag);
            cmd.AddParameter("LastUpdated", clan.LastUpdated);
            cmd.AddParameter("Visible", clan.Visible);
            cmd.AddParameter("ForceVisible", clan.ForceVisible);
            cmd.AddParameter("Certainity", clan.Certainity);
            cmd.AddParameter("Founded", clan.Founded);
            cmd.AddParameter("PlayerCount", clan.PlayerCount);
            cmd.AddParameter("MedianSkill", clan.MedianSkill);
            cmd.AddParameter("FavoriteGamemode", clan.FavoriteGamemode);
            cmd.AddParameter("FavoriteMap", clan.FavoriteMap);
            await cmd.PrepareAsync(cancel);

            await cmd.ExecuteNonQueryAsync(cancel);
            await conn.CloseAsync();
        }

    }
}
