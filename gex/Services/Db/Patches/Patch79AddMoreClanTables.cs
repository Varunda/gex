using gex.Common.Services.Db;
using System.Data;
using System.Data.Common;
using System.Threading.Tasks;

namespace gex.Services.Db.Patches {

    [Patch]
    public class Patch79AddMoreClanTables : IDbPatch {
        public int MinVersion => 79;
        public string Name => "add more bar_clan tables";

        public async Task Execute(IDbHelper helper) {
            using DbConnection conn = helper.Connection(Dbs.MAIN);
            using DbCommand cmd = await helper.Command(conn, @"
                CREATE TABLE IF NOT EXISTS bar_clan_activity (
                    clan_id varchar NOT NULL,
                    day_of_week int NOT NULL,
                    timestamp timestamptz NOT NULL,
    
                    hour_0 int NOT NULL,
                    hour_1 int NOT NULL,
                    hour_2 int NOT NULL,
                    hour_3 int NOT NULL,
                    hour_4 int NOT NULL,
                    hour_5 int NOT NULL,
                    hour_6 int NOT NULL,
                    hour_7 int NOT NULL,
                    hour_8 int NOT NULL,
                    hour_9 int NOT NULL,
                    hour_10 int NOT NULL,
                    hour_11 int NOT NULL,
                    hour_12 int NOT NULL,
                    hour_13 int NOT NULL,
                    hour_14 int NOT NULL,
                    hour_15 int NOT NULL,
                    hour_16 int NOT NULL,
                    hour_17 int NOT NULL,
                    hour_18 int NOT NULL,
                    hour_19 int NOT NULL,
                    hour_20 int NOT NULL,
                    hour_21 int NOT NULL,
                    hour_22 int NOT NULL,
                    hour_23 int NOT NULL,

                    PRIMARY KEY (clan_id, day_of_week)
                );

                ALTER TABLE bar_clan
                    ADD COLUMN IF NOT EXISTS games_together int NOT NULL DEFAULT 0;

                ALTER TABLE bar_clan
                    ADD COLUMN IF NOT EXISTS active_players int NOT NULL DEFAULT 0;

                ALTER TABLE bar_clan
                    ADD COLUMN IF NOT EXISTS rank int NOT NULL DEFAULT 0;

                ALTER TABLE bar_clan_member
                    ADD COLUMN IF NOT EXISTS last_clan_match timestamptz NOT NULL DEFAULT '2025-01-01';

                ALTER TABLE bar_clan_member
                    ADD COLUMN IF NOT EXISTS visible bool NOT NULL DEFAULT true;

                ALTER TABLE bar_clan_member
                    ADD COLUMN IF NOT EXISTS rating double precision NOT NULL DEFAULT 0;

                ALTER TABLE bar_clan_member
                    ADD COLUMN IF NOT EXISTS rating_gamemode smallint NOT NULL DEFAULT 0;

                ALTER TABLE bar_clan_favorite_map
                    ADD COLUMN IF NOT EXISTS last_played timestamptz NOT NULL DEFAULT (NOW() at time zone 'utc');

                ALTER TABLE bar_clan_favorite_map
                    ADD COLUMN IF NOT EXISTS win_count INT NOT NULL DEFAULT 0;

                ALTER TABLE bar_clan_favorite_map
                    ADD COLUMN IF NOT EXISTS loss_count INT NOT NULL DEFAULT 0;

                CREATE TABLE IF NOT EXISTS bar_clan_match (
                    clan_id varchar NOT NULL,
                    game_id varchar NOT NULL,

                    map varchar NOT NULL,
                    start_time timestamptz NOT NULL,
                    gamemode smallint NOT NULL,
                    won bool NOT NULL,
                    member_ids bigint[] NOT NULL,
                    opponent_clans varchar[] NOT NULL, 

                    PRIMARY KEY (clan_id, game_id)
                );
            ");

            await cmd.ExecuteNonQueryAsync();
            await conn.CloseAsync();
        }
    }
}
