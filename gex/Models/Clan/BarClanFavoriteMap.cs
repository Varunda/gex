using Dapper.ColumnMapper;
using gex.Common.Code;
using System;

namespace gex.Models.Clan {

    [DapperColumnsMapped]
    public class BarClanFavoriteMap {

        [ColumnMapping("clan_id")]
        public string ClanID { get; set; } = "";

        [ColumnMapping("map_name")]
        public string MapName { get; set; } = "";

        [ColumnMapping("play_count")]
        public int PlayCount { get; set; }

        [ColumnMapping("win_count")]
        public int WinCount { get; set; }

        [ColumnMapping("loss_count")]
        public int LossCount { get; set; }

        [ColumnMapping("last_played")]
        public DateTime LastPlayed { get; set; }

    }
}
