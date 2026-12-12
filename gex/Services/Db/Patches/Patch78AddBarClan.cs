using gex.Common.Services.Db;
using System.Data.Common;
using System.Threading.Tasks;

namespace gex.Services.Db.Patches {

    [Patch]
    public class Patch78AddBarClan : IDbPatch {
        public int MinVersion => 78;
        public string Name => "add bar_clan tables";

        public async Task Execute(IDbHelper helper) {
            using DbConnection conn = helper.Connection(Dbs.MAIN);
            using DbCommand cmd = await helper.Command(conn, @"
                CREATE TABLE IF NOT EXISTS bar_clan (
                    id varchar NOT NULL PRIMARY KEY,
                    tag varchar NOT NULL,
                    last_updated timestamptz NOT NULL,
                    visible bool NOT NULL,
                    force_visible bool NOT NULL,
                    certainity double precision NOT NULL,
                    founded timestamptz NOT NULL,
                    player_count int NOT NULL,
                    median_skill double precision NOT NULL,
                    favorite_gamemode smallint NOT NULL,
                    favorite_map varchar NOT NULL
                );

                CREATE TABLE IF NOT EXISTS bar_clan_member (
                    user_id bigint NOT NULL PRIMARY KEY,
                    clan_id varchar NOT NULL,
                    tag varchar NOT NULL,
                    joined timestamptz NOT NULL,
                    certainity double precision NOT NULL,
                    games_with_clan int NOT NULL,
                    games_played int NOT NULL,
                    favorite_gamemode smallint NOT NULL
                );

                CREATE INDEX IF NOT EXISTS idx_bar_clan_member_clan_id ON bar_clan_member(clan_id);

                CREATE TABLE IF NOT EXISTS bar_clan_favorite_map (
                    clan_id varchar NOT NULL,
                    map_name varchar NOT NULL,
                    play_count int NOT NULL
                );
            ");

            await cmd.ExecuteNonQueryAsync();
            await conn.CloseAsync();
        }

    }
}
