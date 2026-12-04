<template>
    <div>
        <h2 class="wt-header border-0">
            Maps
        </h2>

        <div class="mb-3">
            <toggle-button v-model="options.combineMapVersion" true-color="btn-primary">
                Combine different versions
                <info-hover text="Combine different version of a map into 1 entry"></info-hover>
            </toggle-button>

            <toggle-button v-model="options.combineGamemodes" true-color="btn-primary">
                Combine different gamemodes
                <info-hover text="Combine different gamemodes of a match into 1 entry"></info-hover>
            </toggle-button>
        </div>

        <a-table v-if="showTable == true" :entries="mapData"
            :show-filters="true" default-sort-field="playCount" default-sort-order="desc"
            :default-page-size="10" :overflow-wrap="true">

            <a-col>
                <a-header>
                    <b>Map</b>
                </a-header>

                <a-filter field="map" type="string" method="input"
                    :conditions="[ 'contains', 'equals' ]">
                </a-filter>

                <a-body v-slot="entry">
                    <a :href="'/MapName/' + encodeURIComponent(entry.map)">
                        {{ entry.map }}
                    </a>
                </a-body>
            </a-col>

            <a-col v-if="options.combineGamemodes == false">
                <a-header>
                    <b>Gamemode</b>
                </a-header>

                <a-filter field="gamemode" type="number" method="dropdown" :source="source.gamemode"
                    :conditions="[ 'equals' ]">
                </a-filter>

                <a-body v-slot="entry">
                    {{ entry.gamemode | gamemode }}
                </a-body>
            </a-col>

            <a-col sort-field="playCount">
                <a-header>
                    <b>Play count</b>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.playCount }}
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Win/Loss</b>
                </a-header>

                <a-body v-slot="entry">
                    <span style="color: var(--bs-success-text-emphasis)">
                        {{ entry.winCount }}
                    </span>
                    /
                    <span style="color: var(--bs-danger-text-emphasis)">
                        {{ entry.lossCount }}
                    </span>
                    <span>
                        ({{ entry.winCount / Math.max(1, entry.winCount + entry.lossCount) * 100 | locale(0) }}%)
                    </span>
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Position</b>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.favoritePosition }}
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>View more</b>
                </a-header>

                <a-body v-slot="entry">
                    <div class="text-center">
                        <button class="btn btn-primary btn-sm px-1 py-0 border-0" @click="selectedMap = entry.map">
                            View
                        </button>
                    </div>
                </a-body>
            </a-col>
        </a-table>

        <user-map-view v-if="selectedMap != null" @close="selectedMap = null"
            :user="user" :map="selectedMap.trim() + '*'" :matches="matches">
        </user-map-view>

        <div v-if="startSpot.loaded == true" class="mb-3">
            <h4 class="wt-header bg-light text-dark">
                Starting position data

                <button class="btn-close border border-light text-light" @click="closeStartSpots" aria-label="close">
                    &times;
                </button>
            </h4>

            <span v-if="startSpot.map.state == 'loading' || startSpot.data.state == 'loading'">
                <busy class="busy busy-sm"></busy>
                Loading...
            </span>

            <div v-if="startSpot.map.state == 'loaded' && startSpot.data.state == 'loaded'">
                <h4 class="text-center">
                    Viewing map stats for 
                    <b>{{ user.username }}</b>
                    on map 
                    <b>{{ startSpot.map.data.name }}</b>
                    for gamemode
                    <b>{{ startSpot.gamemode | gamemode }}</b>
                </h4>

                <start-spot-map :map-data="startSpot.map.data" :start-spots="startSpot.data.data">
                </start-spot-map>
            </div>

            <api-error v-if="startSpot.map.state == 'error'" :error="startSpot.map.problem"></api-error>
            <api-error v-if="startSpot.data.state == 'error'" :error="startSpot.data.problem"></api-error>
        </div>

    </div>
    
</template>

<script lang="ts">
    import Vue, { PropType } from "vue";
    import { Loading, Loadable } from "Loading";

    import { BarMatch } from "model/BarMatch";
    import { BarUser } from "model/BarUser";
    import { BarMap } from "model/BarMap";
    import { MapStatsStartSpot } from "model/map_stats/MapStatsStartSpot";
    import { BarUserMapStats } from "model/BarUserMapStats";
    import { BarMatchPlayer } from "model/BarMatchPlayer";
    import { BarMatchTeam } from "model/BarMatchTeam";

    import { MapApi } from "api/MapApi";
    import { MapStatsApi } from "api/map_stats/MapStatsApi";

    import { MapUtil } from "util/MapUtil";

    import Busy from "components/Busy.vue";
    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";
    import InfoHover from "components/InfoHover.vue";
    import ToggleButton from "components/ToggleButton";
    import StartSpotMap from "components/app/StartSpotMap.vue";

    import UserMapView from "./UserMapView.vue";

    import "filters/BarGamemodeFilter";
    import "filters/LocaleFilter";
    import "filters/BarFactionFilter";
    import "filters/BarGamemodeFilter";

    import { GamemodeUtil } from "util/Gamemode";

    type BarUserMapStatsWithPosition = BarUserMapStats & {
        favoritePosition: string | null;
    };

    export const UserMaps = Vue.extend({
        props: {
            user: { type: Object as PropType<BarUser>, required: true },
            matches: { type: Array as PropType<BarMatch[]>, required: true }
        },

        data: function() {
            return {

                selectedMap: null as string | null,

                options: {
                    combineMapVersion: true as boolean,
                    combineGamemodes: true as boolean,
                },

                showTable: true as boolean,

                startSpot: {
                    loaded: false as boolean,
                    gamemode: 0 as number,
                    map: Loadable.idle() as Loading<BarMap>,
                    data: Loadable.idle() as Loading<MapStatsStartSpot[]>,
                }
            }
        },

        methods: {

            generateStartSpots: async function(mapName: string, gamemode: number): Promise<void> {
                this.startSpot.loaded = false;

                this.startSpot.gamemode = gamemode;

                this.startSpot.data = Loadable.loading();
                this.startSpot.data = await MapStatsApi.getStartSpotsByMapAndUser(mapName, this.user.userID);
                this.startSpot.loaded = true;

                if (this.startSpot.data.state != "loaded") {
                    return;
                }

                if (this.startSpot.data.data.length == 0) {
                    this.startSpot.data = Loadable.error(`no start spot data found for user ${this.user.userID} and map ${mapName}`);
                    return;
                }

                const startSpots: MapStatsStartSpot[] = this.startSpot.data.data.filter(iter => iter.gamemode == gamemode);
                if (startSpots.length == 0) {
                    this.startSpot.data = Loadable.error(`no start spot data found for user ${this.user.userID} and map ${mapName} on gamemode ${gamemode}`);
                    return;
                }

                const mapFilename: string = startSpots[0].mapFilename;
                this.startSpot.data = Loadable.loaded(startSpots);
                this.startSpot.map = Loadable.loading();
                this.startSpot.map = await MapApi.getByFilename(mapFilename);

                this.startSpot.loaded = true;
                console.log(`UserInfo> showing start spot info for map ${mapName} on gamemode ${gamemode} for user ${this.user.username}`);
            },

            closeStartSpots: function(): void {
                this.startSpot.loaded = false;
                this.startSpot.data = Loadable.idle();
                this.startSpot.map = Loadable.idle();
            }

        },

        computed: {
            mapData: function(): Loading<BarUserMapStatsWithPosition[]> {

                const map: Map<string, BarUserMapStatsWithPosition> = new Map();

                const favPositions: Map<string, Map<string, number>> = new Map();

                for (const iter of this.user.mapStats) {
                    const matches: BarMatch[] = this.matches.filter(m => m.map == iter.map);

                    const name: string = this.options.combineMapVersion == true ? MapUtil.getNameNameWithoutVersion(iter.map) : iter.map;
                    const gamemode: number = this.options.combineGamemodes == true ? -1 : iter.gamemode;

                    const key: string = `${name}_${gamemode}`;

                    const positionCount: Map<string, number> = favPositions.get(key) ?? new Map();
                    for (const match of matches) {
                        const player: BarMatchPlayer | undefined = match.players.find(i => i.userID == this.user.userID);
                        if (player == undefined) {
                            console.warn(`UserMaps> missing user in match [match=${match.id}] [userID=${this.user.userID}]`);
                            continue;
                        }

                        const team: BarMatchTeam | undefined = match.teams.find(iter => iter.teamID == player.teamID);
                        if (team == undefined) {
                            //console.warn(`UserMaps> missing team of user in match [match=${match.id}] [teamID=${player.teamID}]`);
                            continue;
                        }

                        if (team.startSpotLabel == null) {
                            continue;
                        }

                        positionCount.set(team.startSpotLabel, (positionCount.get(team.startSpotLabel) ?? 0) + 1);
                    }

                    if (favPositions.has(key) == false) {
                        favPositions.set(key, positionCount);
                    }

                    if (map.has(key) == true) {
                        const entry: BarUserMapStatsWithPosition = map.get(key)!;

                        entry.lossCount += iter.lossCount;
                        entry.winCount += iter.winCount;
                        entry.tieCount += iter.tieCount;
                        entry.playCount += iter.playCount;
                    } else {
                        map.set(key, {
                            ...iter,
                            map: name,
                            gamemode: gamemode,
                            favoritePosition: null
                        })
                    }
                }

                return Loadable.loaded(Array.from(map.entries()).map(iter => {
                    const key: string = iter[0];

                    const favPos: Map<string, number> | undefined = favPositions.get(key);
                    if (favPos == undefined) {
                        console.warn(`UserMaps> missing favPositions entry for map [key=${key}]`);
                    } else {
                        if (favPos.size > 0) {
                            const entry = Array.from(favPos.entries()).sort((a, b) => {
                                return b[1] - a[1];
                            })[0];

                            let sum: number = 0;
                            for (const fp of favPos.entries())  {
                                sum += fp[1];
                            }

                            iter[1].favoritePosition = `${entry[0]} (${Math.floor(entry[1] / sum * 100)}%)`;
                        }
                    }

                    return iter[1];
                }));
            },

            selectedMapMatches: function(): BarMatch[] {
                if (this.selectedMap == null) {
                    return [];
                }

                return this.matches.filter(iter => iter.map == this.selectedMap);
            },

            startSpotGamemodes: function(): number[] {
                if (this.startSpot.data.state != "loaded") {
                    return [];
                }

                return this.startSpot.data.data.map(iter => iter.gamemode).filter((val, index, arr) => arr.indexOf(val) == index);
            },

            source: function() {
                return {
                    gamemode: [
                        { key: "All", value: null },
                        { key: "Duel", value: GamemodeUtil.DUEL },
                        { key: "Small team", value: GamemodeUtil.SMALL_TEAM },
                        { key: "Large team", value: GamemodeUtil.LARGE_TEAM },
                        { key: "FFA", value: GamemodeUtil.FFA },
                        { key: "Team FFA", value: GamemodeUtil.TEAM_FFA }
                    ]
                }
            }
        },

        watch: {
            "options.combineGamemodes": function(): void {
                this.showTable = false;
                this.$nextTick(() => {
                    this.showTable = true;
                });
            }

        },

        components: {
            ATable, AHeader, ABody, AFooter, AFilter, ACol,
            InfoHover, Busy, ToggleButton,
            StartSpotMap, UserMapView
        }
    });
    export default UserMaps;
</script>