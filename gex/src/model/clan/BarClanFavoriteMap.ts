export class BarClanFavoriteMap {
    public clanID: string = "";
    public mapName: string = "";
    public playCount: number = 0;

    public static parse(elem: any): BarClanFavoriteMap {
        return {
            ...elem
        };
    }

}