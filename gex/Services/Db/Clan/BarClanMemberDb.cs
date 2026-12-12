using gex.Common.Code.ExtensionMethods;
using gex.Common.Services.Db;
using gex.Models.Clan;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Db.Clan {

    public class BarClanMemberDb {

        private readonly ILogger<BarClanMemberDb> _Logger;
        private readonly IDbHelper _DbHelper;

        public BarClanMemberDb(ILogger<BarClanMemberDb> logger,
            IDbHelper dbHelper) {

            _Logger = logger;
            _DbHelper = dbHelper;
        }

        public async Task<List<BarClanMember>> GetMembers(string id, CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            return await conn.QueryListAsync<BarClanMember>(
                @"SELECT * FROM bar_clan_member WHERE clan_id = @ID;",
                new {
                    ID = id
                },
                cancel
            );
        }

        public async Task Upsert(BarClanMember member, CancellationToken cancel) {
            if (string.IsNullOrWhiteSpace(member.ClanID) == true) {
                throw new ArgumentException($"missing {nameof(BarClanMember)}.{nameof(BarClanMember.ClanID)}");
            }

            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            using DbCommand cmd = await _DbHelper.Command(conn, @"
                INSERT INTO bar_clan_member (
                    user_id, clan_id, tag, joined, certainity, games_with_clan, games_played, favorite_gamemode
                ) VALUES (
                    @UserID, @ClanID, @Tag, @Joined, @Certainity, @GamesWithClan, @GamesPlayed, @FavoriteGamemode
                ) ON CONFLICT (user_id) DO UPDATE
                    SET clan_id = @ClanID,
                        tag = @Tag,
                        joined = @Joined,
                        certainity = @Certainity,
                        games_with_clan = @GamesWithClan,
                        games_played = @GamesPlayed,
                        favorite_gamemode = @FavoriteGamemode;
            ", cancel);

            cmd.AddParameter("UserID", member.UserID);
            cmd.AddParameter("ClanID", member.ClanID);
            cmd.AddParameter("Tag", member.Tag);
            cmd.AddParameter("Joined", member.Joined);
            cmd.AddParameter("Certainity", member.Certainity);
            cmd.AddParameter("GamesWithClan", member.GamesWithClan);
            cmd.AddParameter("GamesPlayed", member.GamesPlayed);
            cmd.AddParameter("FavoriteGamemode", member.FavoriteGamemode);
            await cmd.PrepareAsync(cancel);

            await cmd.ExecuteNonQueryAsync(cancel);
            await conn.CloseAsync();
        }

    }
}
