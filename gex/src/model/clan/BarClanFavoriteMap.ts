export class BarClanFavoriteMap {
    public clanID: string = "";
    public mapName: string = "";
    public playCount: number = 0;
    public lastPlayed: Date = new Date();
    public winCount: number = 0;
    public lossCount: number = 0;

    public static parse(elem: any): BarClanFavoriteMap {
        return {
            ...elem,
            lastPlayed: new Date(elem.lastPlayed)
        };
    }

}