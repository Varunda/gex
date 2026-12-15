
export class BarClanMember {
    public clanID: string = "";
    public userID: number = 0;
    public tag: string = "";
    public joined: Date = new Date();
    public certainity: number = 0;
    public gamesWithClan: number = 0;
    public gamesPlayed: number = 0;
    public favoriteGamemode: number = 0;
    public rating: number = 0;
    public ratingGamemode: number = 0;
    public visible: boolean = false;
    public lastClanMatch: Date = new Date();

    public static parse(elem: any): BarClanMember {
        return {
            ...elem,
            joined: new Date(elem.joined),
            lastClanMatch: new Date(elem.lastClanMatch),
        };
    }
}