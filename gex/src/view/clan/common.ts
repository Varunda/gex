import { BarClan } from "model/clan/BarClan";
import { ApiBarClan } from "model/clan/ApiBarClan";
import { BarClanFavoriteMap } from "model/clan/BarClanFavoriteMap";
import { BasicBarUser } from "model/BarUser";
import { BarClanMatch } from "model/clan/BarClanMatch";
import { BarClanMember } from "model/clan/BarClanMember";
import { BarClanActivityEntry } from "model/clan/BarClanActivityEntry";
import { GamemodeUtil } from "util/Gamemode";

export type BarClanMatchView = BarClanMatch & {
    memberUsers: BasicBarUser[],
    opposingClans: BarClan[],
};

export type ClanMatchup = {
    clanID: string,
    tag: string,
    plays: number,
    wins: number,
    losses: number,
    winRate: number,
    gamemode: number,
    map: string,
};

export type ClanPairing = {
    key: string,
    members: BasicBarUser[],
    memberString: string,
    plays: number,
    wins: number,
    losses: number,
};

export class Common {

    public static getPairings(clan: ApiBarClan): ClanPairing[] {
        const map: Map<string, ClanPairing> = new Map();
        for (const match of clan.matches) {
            if (match.gamemode == GamemodeUtil.DUEL || match.gamemode == GamemodeUtil.FFA) {
                continue;
            }

            const key = [...match.memberIDs].sort((a, b) => a - b).join(".");

            const members: BasicBarUser[] = clan.memberUsers.filter(iter => match.memberIDs.indexOf(iter.userID) > -1);
            if (members.length <= 1) {
                continue;
            }

            const entry: ClanPairing = map.get(key) ?? {
                key: key,
                members: members,
                memberString: members.join(" "),
                plays: 0,
                wins: 0,
                losses: 0
            };

            entry.plays += 1;
            if (match.won == true) {
                entry.wins += 1;
            } else {
                entry.losses += 1;
            }

            map.set(key, entry);
        }

        return Array.from(map.values()).sort((a, b) => b.plays - a.plays);
    }

    public static clanMatchups(clan: ApiBarClan): ClanMatchup[] {
        const map: Map<string, ClanMatchup> = new Map();

        const gamemodeMap: Map<string, Map<number, number>> = new Map();
        const mapMap: Map<string, Map<string, number>> = new Map();

        for (const match of clan.matches) {
            if (match.gamemode == GamemodeUtil.DUEL || match.gamemode == GamemodeUtil.FFA) {
                continue;
            }

            for (const oppClan of match.opponentClans) {
                const entry: ClanMatchup = map.get(oppClan) ?? {
                    clanID: oppClan,
                    tag: "",
                    plays: 0,
                    wins: 0,
                    losses: 0,
                    winRate: 0,
                    gamemode: 0,
                    map: "",
                };

                entry.plays += 1;
                if (match.won == true) {
                    entry.wins += 1;
                } else {
                    entry.losses += 1;
                }

                map.set(oppClan, entry);

                const gm: Map<number, number> = gamemodeMap.get(oppClan) ?? new Map();
                gm.set(match.gamemode, (gm.get(match.gamemode) ?? 0) + 1);
                gamemodeMap.set(oppClan, gm);

                const m: Map<string, number> = mapMap.get(oppClan) ?? new Map();
                m.set(match.map, (m.get(match.map) ?? 0) + 1);
                mapMap.set(oppClan, m);
            }
        }

        const opposingClans: BarClan[] = clan.matchOpposingClans;
        return Array.from(map.values())
            .filter(iter => {
                return opposingClans.find(i => i.id == iter.clanID) != undefined && iter.clanID != clan.clan.id;
            }).map(iter => {
                iter.tag = opposingClans.find(i => i.id == iter.clanID)?.tag ?? `<missing ${iter.clanID}>`;
                iter.winRate = iter.wins / Math.max(1, iter.wins + iter.losses) * 100;
                iter.map = (Array.from((mapMap.get(iter.clanID) ?? new Map()).entries()).sort((a, b) => b[1] - a[1]).at(0)!)[0];
                iter.gamemode = (Array.from((gamemodeMap.get(iter.clanID) ?? new Map()).entries()).sort((a, b) => b[1] - a[1]).at(0)!)[0];
                return iter;
            })
            .sort((a, b) => (b.wins + b.losses) - (a.wins + a.losses));
    };

    public static expandedMatches(clan: ApiBarClan): BarClanMatchView[] {
        return clan.matches.map(iter => {
            const memberUsers: BasicBarUser[] = clan.memberUsers.filter(i => iter.memberIDs.indexOf(i.userID) > -1);
            const opposingClans: BarClan[] = clan.matchOpposingClans.filter(i => iter.opponentClans.indexOf(i.id) > -1);
            return {
                ...iter,
                memberUsers: memberUsers,
                opposingClans: opposingClans,
                memberString: memberUsers.map(iter => iter.username).join(" "),
                opponentClanString: opposingClans.map(iter => iter.tag).join(" "),
            }
        });
    }

}