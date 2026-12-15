export class BarClanMatch {
    public clanID: string = "";
    public gameID: string = "";
    public map: string = "";
    public startTime: Date = new Date();
    public gamemode: number = 0;
    public won: boolean = false;
    public memberIDs: number[] = [];
    public opponentClans: string[] = [];

    public static parse(elem: any): BarClanMatch {
        return {
            ...elem,
            startTime: new Date(elem.startTime)
        }
    }

}