using Dapper.ColumnMapper;
using gex.Common.Code;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace gex.Common.Models.Bar {

    [DapperColumnsMapped]
    public class BarWidgetIgnoredHash {

        [ColumnMapping("hash")]
        public string Hash { get; set; } = "";

        [ColumnMapping("note")]
        public string Note { get; set; } = "";

        [ColumnMapping("timestamp")]
        public DateTime Timestamp { get; set; }

    }
}
