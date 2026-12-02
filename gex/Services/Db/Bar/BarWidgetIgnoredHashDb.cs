using gex.Common.Code.ExtensionMethods;
using gex.Common.Models.Bar;
using gex.Common.Services.Db;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace gex.Services.Db.Bar {

    public class BarWidgetIgnoredHashDb {

        private readonly ILogger<BarWidgetIgnoredHashDb> _Logger;
        private readonly IDbHelper _DbHelper;

        public BarWidgetIgnoredHashDb(ILogger<BarWidgetIgnoredHashDb> logger,
            IDbHelper dbHelper) {

            _Logger = logger;
            _DbHelper = dbHelper;
        }

        /// <summary>
        ///     get all <see cref="BarWidgetIgnoredHash"/>s in the DB
        /// </summary>
        /// <param name="cancel"></param>
        /// <returns></returns>
        public async Task<List<BarWidgetIgnoredHash>> GetAll(CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            return await conn.QueryListAsync<BarWidgetIgnoredHash>(
                @"SELECT * FROM bar_widget_ignored_hash",
                cancel
            );
        }

        /// <summary>
        ///     insert a new <see cref="BarWidgetIgnoredHash"/>
        /// </summary>
        /// <param name="hash">hash that contains the data to be inserted</param>
        /// <param name="cancel">cancellation token</param>
        public async Task Insert(BarWidgetIgnoredHash hash, CancellationToken cancel) {
            if (string.IsNullOrEmpty(hash.Hash)) {
                throw new ArgumentException($"missing {nameof(BarWidgetIgnoredHash.Hash)}");
            }

            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            using DbCommand cmd = await _DbHelper.Command(conn, @"
                INSERT INTO bar_widget_ignored_hash (
                    hash, note, timestamp
                ) VALUES (
                    @Hash, @Note, NOW() at time zone 'utc'
                );
            ", cancel);

            cmd.AddParameter("Hash", hash.Hash);
            cmd.AddParameter("Note", hash.Note);
            await cmd.PrepareAsync(cancel);

            await cmd.ExecuteNonQueryAsync(cancel);
            await conn.CloseAsync();
        }

        /// <summary>
        ///     delete a <see cref="BarWidgetIgnoredHash"/> by <see cref="BarWidgetIgnoredHash.Hash"/>
        /// </summary>
        /// <param name="hash">hash to delete</param>
        /// <param name="cancel">cancellation token</param>
        public async Task Delete(string hash, CancellationToken cancel) {
            using DbConnection conn = _DbHelper.Connection(Dbs.MAIN);
            using DbCommand cmd = await _DbHelper.Command(conn, @"
                DELETE FROM bar_widget_ignored_hash
                    WHERE hash = @Hash;
            ", cancel);

            cmd.AddParameter("Hash", hash);
            await cmd.PrepareAsync(cancel);

            await cmd.ExecuteNonQueryAsync(cancel);
            await conn.CloseAsync();
        }

    }
}
