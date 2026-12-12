using System.Text.RegularExpressions;

namespace gex.Common.Code {

    public static class ClanNameExtractor {

        /// <summary>
        ///     extract a possible clan tag from a username. clan tags follow the format [TAG]name or TAG_name,
        ///     and must be at least 2 characters long
        /// </summary>
        /// <param name="username"></param>
        /// <returns></returns>
        public static string? GetClanName(string username) {
            Regex pattern = new(@"\[(..+)\].+|(..+?)_.+$");

            Match match = pattern.Match(username);
            if (match.Success == false) {
                return null;
            }

            if (match.Groups.Count > 2 && match.Groups[2].Success) {
                return match.Groups[2].Value;
            }
            if (match.Groups.Count > 1 && match.Groups[1].Success) {
                return match.Groups[1].Value;
            }

            return null;
        }

    }
}
