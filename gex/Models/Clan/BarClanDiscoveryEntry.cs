using Dapper.ColumnMapper;
using gex.Common.Code;

namespace gex.Models.Clan {

    [DapperColumnsMapped]
    public class BarClanDiscoveryEntry {

        [ColumnMapping("tag")]
        public string Tag { get; set; } = "";

        [ColumnMapping("type")]
        public string Type { get; set; } = ""; // "bracket" | "underscore"

        [ColumnMapping("user_name")]
        public string Username { get; set; } = "";

        [ColumnMapping("user_id")]
        public long UserID { get; set; }

    }
}
