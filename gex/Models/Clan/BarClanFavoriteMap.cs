using Dapper.ColumnMapper;
using gex.Common.Code;

namespace gex.Models.Clan {

    [DapperColumnsMapped]
    public class BarClanFavoriteMap {

        [ColumnMapping("clan_id")]
        public string ClanID { get; set; } = "";

        [ColumnMapping("map_name")]
        public string MapName { get; set; } = "";

        [ColumnMapping("play_count")]
        public int PlayCount { get; set; }

    }
}
