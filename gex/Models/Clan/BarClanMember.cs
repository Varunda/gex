using Dapper.ColumnMapper;
using gex.Common.Code;
using System;

namespace gex.Models.Clan {

    [DapperColumnsMapped]
    public class BarClanMember {

        [ColumnMapping("user_id")]
        public long UserID { get; set; }

        [ColumnMapping("clan_id")]
        public string ClanID { get; set; } = "";

        [ColumnMapping("tag")]
        public string Tag { get; set; } = "";

        [ColumnMapping("joined")]
        public DateTime Joined { get; set; }

        [ColumnMapping("certainity")]
        public double Certainity { get; set; }

        [ColumnMapping("games_with_clan")]
        public int GamesWithClan { get; set; }

        [ColumnMapping("games_played")]
        public int GamesPlayed { get; set; }

        [ColumnMapping("favorite_gamemode")]
        public byte FavoriteGamemode { get; set; }

        [ColumnMapping("last_clan_match")]
        public DateTime LastClanMatch { get; set; }

        [ColumnMapping("visible")]
        public bool Visible { get; set; }

        [ColumnMapping("rating")]
        public double Rating { get; set; }

        [ColumnMapping("rating_gamemode")]
        public byte RatingGamemode { get; set; }

    }
}
