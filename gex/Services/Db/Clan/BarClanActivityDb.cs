using gex.Common.Code.ExtensionMethods;
using gex.Common.Services.Db;
using gex.Models.Clan;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Db.Clan {

    public class BarClanActivityDb {

        private readonly ILogger<BarClanActivityDb> _Logger;
        private readonly IDbHelper _DbHelper;

        public BarClanActivityDb(ILogger<BarClanActivityDb> logger,
            IDbHelper dbHelper) {

            _Logger = logger;
            _DbHelper = dbHelper;
        }

        public async Task<List<BarClanActivityEntry>> GetByClanID(string clanID, CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            return await conn.QueryListAsync<BarClanActivityEntry>(
                @"SELECT * FROM bar_clan_activity WHERE clan_id = @ClanID;",
                new { ClanID = clanID.ToLower() },
                cancel
            );
        }

        public async Task Upsert(BarClanActivityEntry entry, CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            using DbCommand cmd = await _DbHelper.Command(conn, @"
                INSERT INTO bar_clan_activity (
                    clan_id, day_of_week, timestamp,
                    hour_0, hour_1, hour_2, hour_3, hour_4, hour_5,
                    hour_6, hour_7, hour_8, hour_9, hour_10, hour_11,
                    hour_12, hour_13, hour_14, hour_15, hour_16, hour_17,
                    hour_18, hour_19, hour_20, hour_21, hour_22, hour_23
                ) VALUES (
                    @ClanID, @DayOfWeek, NOW() at time zone 'utc',
                    @Hour0, @Hour1, @Hour2, @Hour3, @Hour4, @Hour5,
                    @Hour6, @Hour7, @Hour8, @Hour9, @Hour10, @Hour11,
                    @Hour12, @Hour13, @Hour14, @Hour15, @Hour16, @Hour17,
                    @Hour18, @Hour19, @Hour20, @Hour21, @Hour22, @Hour23
                ) ON CONFLICT (clan_id, day_of_week) DO UPDATE
                    SET hour_0 = @Hour0,
                        hour_1 = @Hour1,
                        hour_2 = @Hour2,
                        hour_3 = @Hour3,
                        hour_4 = @Hour4,
                        hour_5 = @Hour5,
                        hour_6 = @Hour6,
                        hour_7 = @Hour7,
                        hour_8 = @Hour8,
                        hour_9 = @Hour9,
                        hour_10 = @Hour10,
                        hour_11 = @Hour11,
                        hour_12 = @Hour12,
                        hour_13 = @Hour13,
                        hour_14 = @Hour14,
                        hour_15 = @Hour15,
                        hour_16 = @Hour16,
                        hour_17 = @Hour17,
                        hour_18 = @Hour18,
                        hour_19 = @Hour19,
                        hour_20 = @Hour20,
                        hour_21 = @Hour21,
                        hour_22 = @Hour22,
                        hour_23 = @Hour23;
            ", cancel);

            cmd.AddParameter("ClanID", entry.ClanID.ToLower());
            cmd.AddParameter("DayOfWeek", entry.DayOfWeek);
            cmd.AddParameter("Hour0", entry.Hour0);
            cmd.AddParameter("Hour1", entry.Hour1);
            cmd.AddParameter("Hour2", entry.Hour2);
            cmd.AddParameter("Hour3", entry.Hour3);
            cmd.AddParameter("Hour4", entry.Hour4);
            cmd.AddParameter("Hour5", entry.Hour5);
            cmd.AddParameter("Hour6", entry.Hour6);
            cmd.AddParameter("Hour7", entry.Hour7);
            cmd.AddParameter("Hour8", entry.Hour8);
            cmd.AddParameter("Hour9", entry.Hour9);
            cmd.AddParameter("Hour10", entry.Hour10);
            cmd.AddParameter("Hour11", entry.Hour11);
            cmd.AddParameter("Hour12", entry.Hour12);
            cmd.AddParameter("Hour13", entry.Hour13);
            cmd.AddParameter("Hour14", entry.Hour14);
            cmd.AddParameter("Hour15", entry.Hour15);
            cmd.AddParameter("Hour16", entry.Hour16);
            cmd.AddParameter("Hour17", entry.Hour17);
            cmd.AddParameter("Hour18", entry.Hour18);
            cmd.AddParameter("Hour19", entry.Hour19);
            cmd.AddParameter("Hour20", entry.Hour20);
            cmd.AddParameter("Hour21", entry.Hour21);
            cmd.AddParameter("Hour22", entry.Hour22);
            cmd.AddParameter("Hour23", entry.Hour23);
            await cmd.PrepareAsync(cancel);

            await cmd.ExecuteNonQueryAsync(cancel);
            await conn.CloseAsync();
        }

    }
}
