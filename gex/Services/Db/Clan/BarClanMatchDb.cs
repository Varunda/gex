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

    public class BarClanMatchDb {

        private readonly ILogger<BarClanMatchDb> _Logger;
        private readonly IDbHelper _DbHelper;

        public BarClanMatchDb(ILogger<BarClanMatchDb> logger,
            IDbHelper dbHelper) {

            _Logger = logger;
            _DbHelper = dbHelper;
        }

        public async Task<List<BarClanMatch>> GetByClanID(string clanID, CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            return await conn.QueryListAsync<BarClanMatch>(
                @"SELECT * FROM bar_clan_match WHERE clan_id = @ClanID",
                new { ClanID = clanID.ToLower() },
                cancel
            );
        }

        public async Task DeleteByClanID(string clanID, CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            using DbCommand cmd = await _DbHelper.Command(conn, @"
                DELETE FROM bar_clan_match WHERE clan_id = @ClanID;
            ", cancel);

            cmd.AddParameter("ClanID", clanID.ToLower());
            await cmd.PrepareAsync(cancel);

            await cmd.ExecuteNonQueryAsync(cancel);
            await conn.CloseAsync();
        }

        public async Task Insert(BarClanMatch match, CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            using DbCommand cmd = await _DbHelper.Command(conn, @"
                INSERT INTO bar_clan_match (
                    clan_id, game_id, map, start_time, gamemode, won, member_ids, opponent_clans
                ) VALUES (
                    @ClanID, @GameID, @Map, @StartTime, @Gamemode, @Won, @MemberIDs, @OpponentClans
                );
            ", cancel);

            cmd.AddParameter("ClanID", match.ClanID.ToLower());
            cmd.AddParameter("GameID", match.GameID);
            cmd.AddParameter("Map", match.Map);
            cmd.AddParameter("StartTime", match.StartTime);
            cmd.AddParameter("Gamemode", match.Gamemode);
            cmd.AddParameter("Won", match.Won);
            cmd.AddParameter("MemberIDs", match.MemberIDs);
            cmd.AddParameter("OpponentClans", match.OpponentClans);
            await cmd.PrepareAsync(cancel);

            await cmd.ExecuteNonQueryAsync(cancel);
            await conn.CloseAsync();
        }

    }
}
