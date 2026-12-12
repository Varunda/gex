using gex.Common.Models.Match;

namespace gex.Common.Services.Db.Match {
    public interface IBarMatchPlayerDb {
        Task<List<BarMatchPlayer>> GetAll(CancellationToken cancel);

        /// <summary>
        ///     get all <see cref="BarMatchPlayer"/>s from a game
        /// </summary>
        /// <param name="gameID"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        Task<List<BarMatchPlayer>> GetByGameID(string gameID, CancellationToken cancel);

        /// <summary>
        ///     get all <see cref="BarMatchPlayer"/>s from multiple games
        /// </summary>
        /// <param name="IDs"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        Task<List<BarMatchPlayer>> GetByGameIDs(IEnumerable<string> IDs, CancellationToken cancel);

        /// <summary>
        ///     get all <see cref="BarMatchPlayer"/>s from a single user. this will return games that are currently
        ///     hidden, be careful with this
        /// </summary>
        /// <param name="userID"></param>
        /// <param name="cancel"></param>
        /// <returns></returns>
        Task<List<BarMatchPlayer>> GetByUserID(long userID, CancellationToken cancel);

        Task<List<BarMatchPlayer>> SearchByName(string name, CancellationToken cancel);

        Task Insert(BarMatchPlayer player);

        Task DeleteByGameID(string gameID);
    }
}