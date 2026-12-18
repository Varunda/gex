<template>
    <div class="container">
        <div class="alert alert-info text-center">
            <span class="ph-fill ph-barricade text-warning"></span>
            This page is a heavy work in progress
            <span class="ph-fill ph-barricade text-warning"></span>
        </div>

        <div v-if="barMap.state == 'idle'"></div>

        <div v-else-if="barMap.state == 'loading'">
            Loading...
        </div>

        <div v-else-if="barMap.state == 'nocontent'">
            No map with name <code>'{{ mapFilename }}'</code> exists
        </div>

        <div v-else-if="barMap.state == 'loaded'">
            <div class="text-center border-bottom mb-5 pb-5">
                <div>
                    <h1 class="d-inline">
                        {{ barMap.data.name }}
                    </h1>

                    <h4 class="mb-0 d-inline">
                        by {{ barMap.data.author }}
                    </h4>
                </div>

                <h4 class="mb-0">
                    {{ barMap.data.description }}
                </h4>

                <div v-if="isDev">
                    <button class="btn btn-info" @click="recalculateMapStartSpots">
                        recalc player start spots
                    </button>
                </div>
            </div>

            <img id="map-dims" :src="mapUrl" style="display: none;">

            <h2 class="wt-header text-center">
                Start spots for {{ selectedGamemode | gamemode }}
            </h2>

            <div class="d-flex justify-content-center mb-3">
                <div class="flex-grow-0"></div>
                <div>
                    <div class="text-center">
                        Gamemode:
                    </div>
                    <div class="btn-group">
                        <button v-for="gamemode in startSpotGamemodes" :key="gamemode" @click="selectedGamemode = gamemode" class="btn" :class="[ selectedGamemode == gamemode ? 'btn-primary' : 'btn-secondary' ]">
                            {{ gamemode | gamemode }}
                        </button>
                    </div>
                </div>
                <div class="flex-grow-0"></div>
            </div>

            <div class="d-grid mb-3" style="grid-template-columns: 1fr auto 1fr;">
                <div class="border border-end">
                    <h3 class="text-center">Map info</h3>
                    <table class="table table-borderless table-fixed">
                        <tr class="table-info-row">
                            <td>Size</td>
                            <td>{{ barMap.data.width }}x{{ barMap.data.height }}</td>
                        </tr>

                        <tr class="table-info-row">
                            <td>Tidal</td>
                            <td>{{ barMap.data.tidalStrength }}</td>
                        </tr>

                        <tr class="table-info-row">
                            <td>Wind</td>
                            <td>{{ barMap.data.minimumWind }}-{{ barMap.data.maximumWind }}</td>
                        </tr>

                        <tr class="table-info-row">
                            <td>Metal from mexes</td>
                            <td>{{ maxMetalFromMex | locale(1) }} M/s</td>
                        </tr>
                    </table>
                </div>

                <div id="d3_canvas" style="position: sticky; width: 500px; height: 500px; justify-content: center;" class="d-flex">
                    <svg id="map-svg" :viewBox="viewboxStr"></svg>
                </div>

                <div class="border">
                    <h3 class="text-center">Metal info</h3>
                    <table class="table table-borderless" style="table-layout: fixed">
                        <tr class="table-info-row">
                            <td>Metal range</td>
                            <td>{{ metalMinValue }}-{{ metalMaxWorth }}</td>
                        </tr>
                    </table>

                    <h5 class="mb-0 text-center">Mex distribution</h5>
                    <div style="max-height: 20vh; overflow: auto">
                        <table class="table table-borderless table-sticky-header" style="table-layout: fixed;">
                            <tr class="table-info-row">
                                <td>Mex value</td>
                                <td>Count</td>
                            </tr>

                            <tr v-for="stat in metalSpotStats" :key="stat.value" class="table-info-row">
                                <td>{{ stat.value }}</td>
                                <td>{{ stat.count }}</td>
                            </tr>

                            <tr class="table-info-row fw-bold">
                                <td>Total</td>
                                <td>
                                    <span v-if="mapData.state == 'loaded' && mapData.data.metalSpots != null">
                                        {{ mapData.data.metalSpots.length }}
                                    </span>
                                    <span v-else>
                                        --
                                    </span>
                                </td>
                            </tr>
                        </table>
                    </div>

                </div>
            </div>

            <div class="d-flex justify-content-center mb-3">
                <div class="flex-grow-0"></div>
                <div>
                    <toggle-button v-model="showStartSpotMetadata">
                        Show start spot suggestions
                    </toggle-button>

                    <toggle-button v-model="showMetalSpots">
                        Show metal spots
                    </toggle-button>

                    <toggle-button v-model="showMetalSpotValue">
                        Show metal spot value
                    </toggle-button>
                </div>
                <div class="flex-grow-0"></div>
            </div>

            <div v-if="isMapEditor" class="text-center">
                <collapsible header-text="Map start spot data editor">
                    <table class="table">
                        <thead>
                            <tr class="table-secondary">
                                <td>Position</td>
                                <td>Role</td>
                                <td>Max radius</td>
                                <td></td>
                            </tr>
                        </thead>

                        <tbody>
                            <tr v-for="(pos, index) in positions" :key="pos.position">
                                <td>
                                    {{ pos.position }}
                                </td>
                                <td>
                                    <input v-model="pos.role" type="text" class="form-control" @keyup.enter="saveOverride(index)">
                                </td>
                                <td>
                                    <input v-model.number="pos.maxRadius" type="number" class="form-control" @keyup.enter="saveOverride(index)">
                                </td>
                                <td>
                                    <button class="btn btn-primary" @click="saveOverride(index)">
                                        Save
                                    </button>
                                </td>
                            </tr>
                        </tbody>
                    </table>

                    <div>
                        <h4>Copy to another map</h4>

                        <div>
                            <input v-model="overrideCopy.map" type="text" class="form-control mb-2">
                            <input v-model.number="overrideCopy.version" type="number" class="form-control mb-2">

                            <button class="btn btn-primary mb-2" @click="copyOverrides">
                                Copy
                            </button>

                            <span>
                                copying start position and roles for {{ overrideCopy.map }} v{{ overrideCopy.version }}
                            </span>
                        </div>

                    </div>
                </collapsible>

            </div>

            <div class="mb-3">
                <div v-if="stats.state == 'loaded'">

                    <h2 class="wt-header bg-light text-dark">Play stats</h2>

                    <span v-if="stats.data.stats.length == 0">
                        Gex does not have any matches played on this map!
                    </span>
                    
                    <template v-else>
                        <div class="d-flex mb-3 text-center" style="justify-content: space-around;">
                            <div class="card">
                                <div class="card-body">
                                    <h5 class="card-title">Total play count</h5>
                                    <p class="card-text">{{ sumMapStats.playCountAllTime | locale(0) }}</p>
                                </div>
                            </div>

                            <div class="card">
                                <div class="card-body">
                                    <h5 class="card-title">Duration (median)</h5>
                                    <p class="card-text">{{ sumMapStats.durationMedianMs / 1000 | mduration }}</p>
                                </div>
                            </div>

                            <div class="card">
                                <div class="card-body">
                                    <h5 class="card-title">Gamemode</h5>
                                    <p class="card-text">{{ sumMapStats.gamemode | gamemode }}</p>
                                </div>
                            </div>
                        </div>

                        <table class="table mb-5">
                            <thead>
                                <tr class="table-secondary">
                                    <th>Gamemode</th>
                                    <th>Average duration</th>
                                    <th>Median duration</th>
                                    <th>Play count</th>
                                    <th>Play count (month)</th>
                                    <th>Play count (week)</th>
                                    <th>Play count (day)</th>
                                </tr>
                            </thead>

                            <tbody>
                                <tr v-for="stat in stats.data.stats" :key="stat.gamemode">
                                    <td>{{ stat.gamemode | gamemode }}</td>
                                    <td>{{ stat.durationAverageMs / 1000 | mduration }}</td>
                                    <td>{{ stat.durationMedianMs / 1000 | mduration }}</td>
                                    <td>{{ stat.playCountAllTime | locale(0) }} ({{ stat.playCountAllTime / sumMapStats.playCountAllTime * 100 | locale(2) }}%)</td>
                                    <td>{{ stat.playCountMonth | locale(0) }}</td>
                                    <td>{{ stat.playCountWeek | locale(0) }}</td>
                                    <td>{{ stat.playCountDay | locale(0) }}</td>
                                </tr>

                                <tr class="table-light">
                                    <td>Total</td>
                                    <td>{{ sumMapStats.durationAverageMs / 1000 | mduration }}</td>
                                    <td>{{ sumMapStats.durationMedianMs / 1000 | mduration }}</td>
                                    <td>{{ sumMapStats.playCountAllTime | locale(0) }}</td>
                                    <td>{{ sumMapStats.playCountMonth | locale(0) }}</td>
                                    <td>{{ sumMapStats.playCountWeek | locale(0) }}</td>
                                    <td>{{ sumMapStats.playCountDay | locale(0) }}</td>
                                </tr>
                            </tbody>
                        </table>

                        <map-daily-plays-view class="mb-5" :map="barMap.data" :stats="stats.data"></map-daily-plays-view>

                        <h2 class="wt-header mb-0">Faction stats for {{ selectedGamemode | gamemode }}</h2>

                        <table class="table mb-5">
                            <thead>
                                <tr class="table-secondary">
                                    <th>Faction</th>
                                    <th>All time</th>
                                    <th>Month</th>
                                    <th>Week</th>
                                    <th>Day</th>
                                </tr>
                            </thead>

                            <tbody>
                                <tr v-for="faction in factionStats" :key="faction.faction">
                                    <td>
                                        <img v-if="faction.faction == 1" src="/img/armada.png" width="24" height="24" title="icon for armada">
                                        <img v-else-if="faction.faction == 2" src="/img/cortex.png" width="24" height="24" title="icon for cortex">
                                        <img v-else-if="faction.faction == 3" src="/img/legion.png" width="24" height="24" title="icon for legion">
                                        <img v-else-if="faction.faction == 4" src="/img/random.png" width="24" height="24" title="icon for random">
                                        <span v-else>unchecked faction {{ faction.faction }}</span>
                                        {{ faction.faction | faction }}
                                    </td>
                                    <td>
                                        {{ faction.winCountAllTime / Math.max(faction.playCountAllTime, 1) * 100 | locale(2) }}%
                                        ({{ faction.winCountAllTime | locale(0) }} / {{ faction.playCountAllTime | locale(0) }})
                                    </td>
                                    <td>
                                        {{ faction.winCountMonth / Math.max(faction.playCountMonth, 1) * 100 | locale(2) }}%
                                        ({{ faction.winCountMonth | locale(0) }} / {{ faction.playCountMonth | locale(0) }})
                                    </td>
                                    <td>
                                        {{ faction.winCountWeek / Math.max(faction.playCountWeek, 1) * 100 | locale(2) }}%
                                        ({{ faction.winCountWeek | locale(0) }} / {{ faction.playCountWeek | locale(0) }})
                                    </td>
                                    <td>
                                        {{ faction.winCountDay / Math.max(faction.playCountDay, 1) * 100 | locale(2) }}%
                                        ({{ faction.winCountDay | locale(0) }} / {{ faction.playCountDay | locale(0) }})
                                    </td>
                                </tr>
                            </tbody>
                        </table>
                        
                        <h2 class="wt-header mb-0">Opening lab stats for {{ selectedGamemode | gamemode }}</h2>

                        <table class="table mb-5">
                            <thead>
                                <tr class="table-secondary">
                                    <th>Lab</th>
                                    <th>Play rate</th>
                                    <th>Win count</th>
                                    <th>Play rate (month)</th>
                                    <th>Win rate (month)</th>
                                    <th>Play rate (week)</th>
                                    <th>Win rate (week)</th>
                                    <th>Play rate (day)</th>
                                    <th>Win rate (day)</th>
                                </tr>
                            </thead>

                            <tbody>
                                <tr v-for="lab in selectedGamemodeOpeningLabStats" :key="lab.defName">
                                    <td>
                                        <unit-icon :name="lab.defName" :color="factionColor(lab.defName)" :size="24"></unit-icon>
                                        <!--
                                        <img :src="'/image-proxy/UnitIcon?defName=' + lab.defName + '&color=' + factionColor(lab.defName)" height="24" width="24">
                                    -->
                                        {{ lab.defName | defName }}
                                    </td>
                                    <td>{{ lab.countTotal | locale(0) }}</td>
                                    <td>
                                        {{ lab.winTotal | locale(0) }}
                                        ({{ lab.winTotal / Math.max(1, lab.countTotal) * 100 | locale(2) }}%)
                                    </td>
                                    <td>{{ lab.countMonth | locale(0) }}</td>
                                    <td>
                                        {{ lab.winMonth | locale(0) }}
                                        ({{ lab.winMonth / Math.max(1, lab.countMonth) * 100 | locale(2) }}%)
                                    </td>
                                    <td>{{ lab.countWeek | locale(0) }}</td>
                                    <td>
                                        {{ lab.winWeek | locale(0) }}
                                        ({{ lab.winWeek / Math.max(1, lab.countWeek) * 100 | locale(2) }}%)
                                    </td>
                                    <td>{{ lab.countDay | locale(0) }}</td>
                                    <td>
                                        {{ lab.winDay | locale(0) }}
                                        ({{ lab.winDay / Math.max(1, lab.countDay) * 100 | locale(2) }}%)
                                    </td>
                                </tr>
                            </tbody>
                        </table>

                        <span v-if="factionStats.length > 0" class="text-muted text-small">
                            last updated {{ factionStats[0].timestamp | moment }}
                        </span>
                    </template>

                    <span class="text-muted text-small d-block">
                        If a gamemode does not exist, it means Gex has not seen a match played of that gamemode
                    </span>
                </div>

                <div v-else-if="stats.state == 'error'">
                    Failed to load stats
                    <api-error :error="stats.problem"></api-error>
                </div>
            </div>

            <h2 class="wt-header">Recent matches</h2>
            <div v-if="recent.state == 'loaded'">
                <match-list :matches="recent.data"></match-list>
            </div>

            <div v-if="stats.state == 'loaded'">
                <map-position-leaderboard :stats="stats.data"></map-position-leaderboard>
            </div>

        </div>

        <div v-else-if="barMap.state == 'error'">
            <api-error :error="barMap.problem"></api-error>
        </div>
    </div>

</template>

<style scoped>

    .table-info-row {

    }

    .table-info-row > td:first-child {
        padding-right: 0.5rem;
        text-align: right;
    }

    .table-info-row > td:last-child {
        text-align: left;
    }

</style>

<script lang="ts">
    import Vue from "vue";
    import { Loadable, Loading } from "Loading";

    import * as d3 from "d3";
    import * as d3s from "d3-scale";
    import * as d3z from "d3-zoom";
    import "d3-contour";
    import "d3-color";

    import * as luxon from "luxon";

    import ApiError from "components/ApiError";
    import MatchList from "components/app/MatchList.vue";
    import ToggleButton from "components/ToggleButton";
    import Collapsible from "components/Collapsible.vue";
    import UnitIcon from "components/app/UnitIcon.vue";

    import MapDailyPlaysView from "./components/MapDailyPlaysView.vue";
    import MapPositionLeaderboard from "./components/MapPositionLeaderboard.vue";

    import "filters/BarGamemodeFilter";
    import "filters/BarFactionFilter";
    import "filters/MomentFilter";
    import "filters/LocaleFilter";
    import "filters/DefNameFilter";

    import { BarMap, StartPosition, StartPositionData } from "model/BarMap";
    import { BarMatch } from "model/BarMatch";
    import { MapStats } from "model/map_stats/MapStats";
    import { BarMapData } from "model/BarMapData";
    import { MapStatsByGamemode } from "model/map_stats/MapStatsByGamemode";
    import { MapStatsStartSpot } from "model/map_stats/MapStatsStartSpot";
    import { MapStatsByFaction } from "model/map_stats/MapStatsByFaction";
    import { MapStatsOpeningLab } from "model/map_stats/MapStatsOpeningLab";
    import { MapStatsDailyOpeningLab } from "model/map_stats/MapStatsDailyOpeningLab";

    import { MapApi } from "api/MapApi";
    import { MapStatsApi } from "api/map_stats/MapStatsApi";
    import { BarMatchApi } from "api/BarMatchApi";

    import LocaleUtil from "util/Locale";
    import ColorUtils, { RGB } from "util/Color";
    import SymmetryAxis from "util/SymmetryAxis";
    import AccountUtil from "util/Account";
    import Toaster from "Toaster";

    type MetalSpotStat = {
        value: number;
        count: number;
    }

    let ROOT: d3.Selection<SVGGElement, unknown, HTMLElement, unknown> | null = null;
    let SVG: d3.Selection<d3.BaseType, unknown, HTMLElement, unknown> | null = null;

    type PositionRole = {
        mapFilename: string;
        version: number;
        position: string;
        role: string;
        maxRadius: number | null;
    }

    export const MapView = Vue.extend({
        props: {

        },

        data: function() {
            return {
                mapFilename: "" as string,

                tooltip: null as any | null,
                transform: { k: 1 as number, x: 0 as number, y: 0 as number },
                zoom: {} as any,

                selectedGamemode: 0 as number,

                mapW: 0 as number,
                mapH: 0 as number,
                imgW: 0 as number,
                imgH: 0 as number,
                isMapImageLoading: false as boolean,

                barMap: Loadable.idle() as Loading<BarMap>,
                mapData: Loadable.idle() as Loading<BarMapData>,
                stats: Loadable.idle() as Loading<MapStats>,
                recent: Loadable.idle() as Loading<BarMatch[]>,

                positions: [] as PositionRole[],

                palette: [
                    ColorUtils.hexToRgb("#b2182b"), // <44%
                    ColorUtils.hexToRgb("#ef8a62"), // 46%
                    ColorUtils.hexToRgb("#fddbc7"), // 49%
                    ColorUtils.hexToRgb("#f7f7f7"), // 50%
                    ColorUtils.hexToRgb("#d1e5f0"), // 51%
                    ColorUtils.hexToRgb("#67a9cf"), // 54%
                    ColorUtils.hexToRgb("#2166ac"), // >56%
                ] as RGB[],

                showStartSpotMetadata: false as boolean,
                showMetalSpots: false as boolean,
                showMetalSpotValue: false as boolean,

                overrideCopy: {
                    map: "" as string,
                    version: 0 as number
                }
            }
        },

        mounted: function(): void {
            this.getMapFilenameFromUrl();
            this.bind();
        },

        methods: {

            toImgX(x: number): number { return x / this.mapW * this.imgW; },
            toImgZ(z: number): number { return z / this.mapH * this.imgH; },

            factionColor: function(defName: string): string {
                if (defName.startsWith("arm")) {
                    return "4751067";
                } else if (defName.startsWith("cor")) {
                    return "12139826";
                } else if (defName.startsWith("leg")) {
                    return "9682996";
                }

                return "";
            },

            bind: async function(): Promise<void> {
                this.barMap = Loadable.loading();
                this.barMap = await MapApi.getByFilename(this.mapFilename);
                if (this.barMap.state == "loaded") {
                    document.title = `Gex / Map / ${this.barMap.data.name}`;
                }

                this.mapData = Loadable.loading();
                this.mapData = await MapApi.getMapData(this.mapFilename);

                this.stats = Loadable.loading();
                this.stats = await MapStatsApi.getByMapFilename(this.mapFilename);

                this.setupMap();
                this.bindRecent();
            },

            setupMap: function(): void {
                if (this.barMap.state != "loaded") {
                    console.warn(`Map> cannot setup map, barMap is not loaded`);
                    return;
                }

                const mapData: BarMap | null = this.barMap.data;
                if (mapData == null) {
                    console.warn(`cannot add player start pos: map data is missing!`);
                } else {
                    this.mapW = mapData.width * 512;
                    this.mapH = mapData.height * 512;

                    if (this.barMap.data.startPositionData != null) {
                        this.positions = [];

                        const map: Map<string, PositionRole> = new Map();

                        for (const config of this.barMap.data.startPositionData.configurations) {
                            for (const side of config.sides) {
                                for (const start of side.starts) {
                                    map.set(start.spawnPoint, {
                                        mapFilename: this.barMap.data.fileName,
                                        version: start.version,
                                        position: start.spawnPoint,
                                        role: start.role,
                                        maxRadius: null
                                    });
                                }
                            }
                        }

                        for (const pos of this.barMap.data.startPositionData.positions) {
                            if (map.has(pos.name) == true) {
                                map.get(pos.name)!.maxRadius = pos.maxRadius;
                            }
                        }

                        this.positions = Array.from(map.values());
                    }
                }

                this.isMapImageLoading = true;

                this.$nextTick(() => {
                    const img: HTMLImageElement | null = document.getElementById("map-dims") as HTMLImageElement | null;

                    if (img == null) {
                        console.error(`missing #map-dims!`);
                        return;
                    }

                    SVG = d3.select("#map-svg");
                    if (SVG == null) {
                        throw `failed to load SVG from #map-svg`;
                    }

                    if (img.complete) {
                        console.log(`Map> img.complete, setupImg`);
                        this.setupImg();
                    } else {
                        img.addEventListener("load", (ev: Event) => {
                            console.log(`Map> img load event, setupImg`);
                            this.setupImg();
                        });
                    }
                });
            },

            setupImg: function(): void {
                const img: HTMLElement | null = document.getElementById("map-dims");

                if (img == null) {
                    console.error(`missing #map-dims!`);
                    return;
                }

                this.isMapImageLoading = false;
                if (this.svg == null) {
                    console.error(`missing #map-svg`);
                    return;
                }

                this.imgH = (img as HTMLImageElement).naturalHeight;
                this.imgW = (img as HTMLImageElement).naturalWidth;
                const ratio: number = this.imgW / this.imgH;
                console.log(`Map> image is ${this.imgW} x ${this.imgH}, ratio=${ratio}`);

                if (this.imgH > 500) {
                    this.imgH = 500;
                    this.imgW = 500 * ratio;
                    console.log(`Map> capping map height to 1000 [imgW=${this.imgW}] [imgH=${this.imgH}]`);
                }

                this.svg.attr("height", this.imgH);
                this.svg.attr("width", this.imgW);

                ROOT = this.svg.append("g")
                    .attr("id", "doc-root");

                this.zoom = d3z.zoom()
                    .scaleExtent([1, 10])
                    .translateExtent([[0, 0], [this.imgW, this.imgH]])
                    .on("zoom", (ev: any) => {
                        this.root!.attr("transform", ev.transform);

                        this.transform = ev.transform;
                    }
                );

                this.svg.call(this.zoom);

                ROOT.append("image")
                    .classed("map-no-remove", true)
                    .attr("id", "map-image")
                    .attr("width", this.imgW).attr("height", this.imgH)
                    .attr("href", this.mapUrl)
                    .style("filter", "saturate(0%)")
                    ;

                if (this.tooltip == null) {
                    this.tooltip = d3.select("#d3_canvas")
                        .append("div")
                        .style("opacity", 0)
                        .attr("class", "tooltip")
                        .style("pointer-events", "none")
                        .style("position", "absolute")
                        .style("background-color", "var(--bs-body-bg)")
                        .style("border", "solid")
                        .style("border-width", "2px")
                        .style("border-radius", "5px")
                        .style("padding", "5px");
                }

                this.drawMap();
            },

            getMapFilenameFromUrl: function(): void {
                this.mapFilename = location.pathname.split("/")[2];
            },


            bindRecent: async function(): Promise<void> {
                if (this.barMap.state != "loaded") {
                    console.warn(`Map> cannot load recent games, map is not loaded ('${this.barMap.state}')`);
                    return;
                }

                this.recent = Loadable.loading();
                this.recent = await BarMatchApi.search(0, 8, "start_time", "desc", {
                    map: this.barMap.data.name
                });
            },

            showTooltip: function(html: string): void {
                if (this.tooltip == null) {
                    console.warn(`tooltip is null`);
                    return;
                }

                this.tooltip.style("opacity", 1);
                this.tooltip.html(html);
            },

            hideTooltip: function(): void {
                this.tooltip?.style("opacity", 0).style("left", 0).style("top", 0);
            },

            moveTooltip: function(ev: any) {
                if (this.tooltip == null) {
                    return;
                }

                this.tooltip.style("left", null).style("right", null).style("top", null).style("bottom", null);

                const pos = d3.pointer(ev, this.root?.node());

                const scale: number = this.transform.k;
                const x: number = this.transform.x;
                const y: number = this.transform.y;

                const left: number = -x / scale;
                const top: number = -y / scale;

                const w: number = this.imgW / scale;
                const h: number = this.imgH / scale;

                // the tooltip isn't part of the svg, so we need to calculate it's position based on the pan/zoom of the svg
                const posx: number = (pos[0] - left) / w * this.imgW;
                const posy: number = (pos[1] - top) / h * this.imgH;

                //console.log(`MatchMap> pos=${pos[0].toFixed(2)},${pos[1].toFixed(2)} => ${posx.toFixed(2)},${posy.toFixed(2)} (${left.toFixed(2)},${top.toFixed(2)}) [${w.toFixed(2)},${h.toFixed(2)}]@${scale.toFixed(2)}`);
                if (pos[0] <= this.imgW / 2) {
                    this.tooltip.style("left", `${posx}px`);
                } else {
                    this.tooltip.style("right", `${this.imgW - posx}px`);
                }

                if (pos[1] <= this.imgH / 2) {
                    this.tooltip.style("top", `${posy}px`);
                } else {
                    this.tooltip.style("bottom", `${this.imgH - posy}px`);
                }
            },

            lerp: function(a: number, b: number, p: number): number {
                return a * (1 - p) + b * p;
            },

            drawStartSpotMetadata: function(): void {
                if (this.svg == null) { return console.warn(`cannot draw map: svg is null`); }
                if (this.root == null) { return console.warn(`cannot draw map: root is null`); }

                if (this.barMap.state != "loaded") {
                    return console.warn(`cannot draw start spot metadata: barMap is not loaded`);
                }

                const startSpotData: StartPositionData | null = this.barMap.data.startPositionData;
                if (startSpotData == null) {
                    console.log(`cannot draw start spot metadata: there is none on the map`);
                    return;
                }

                const g = this.root.append("g")
                    .attr("id", "start-spot-metadata-group")
                    .style("opacity", this.showStartSpotMetadata == true ? "1" : "0");

                const firstConfig = startSpotData.configurations[0];

                for (const side of firstConfig.sides) {
                    for (const pos of side.starts) {
                        const spot = startSpotData.positions.find(iter => iter.name == pos.spawnPoint) || null;
                        if (spot == null) {
                            console.warn(`missing start spot ${pos.spawnPoint}`);
                            continue;
                        }

                        const r: number = Math.max(this.toImgX(spot.maxRadius ?? 300), this.toImgZ(spot.maxRadius ?? 300));

                        g.append("circle")
                            .attr("cx", this.toImgX(spot.x))
                            .attr("cy", this.toImgZ(spot.y))
                            .attr("r", `${r}`)
                            .style("fill", "#FFFFFF55")
                            .style("stroke", "#000000CC")
                            .style("stroke-width", "2px")
                            .style("paint-order", "fill stroke");

                        g.append("text")
                            .attr("x", (this.toImgX(spot.x)))
                            .attr("y", this.toImgZ(spot.y))
                            .style("fill", "white")
                            .style("font-size", "1.3rem")
                            .style("paint-order", "stroke")
                            .style("stroke", "black").style("stroke-width", "2px")
                            .style("pointer-events", "none")
                            .text(`${pos.spawnPoint}: ${pos.role}`);
                    }
                }
            },

            drawMetalSpots: function(): void {
                if (this.svg == null) { return console.warn(`cannot draw metal spots: svg is null`); }
                if (this.root == null) { return console.warn(`cannot draw metal spots: root is null`); }

                if (this.mapData.state != "loaded" || this.barMap.state != "loaded") {
                    return;
                }

                if (this.mapData.data.metalSpots == null) {
                    return;
                }

                const g = this.root.append("g")
                    .attr("id", "metal-spots-group")
                    .style("opacity", this.showMetalSpots == true ? "1" : "0");

                const textG = this.root.append("g")
                    .attr("id", "metal-spots-value-group")
                    .style("opacity", this.showMetalSpotValue == true ? "1" : "0");

                const r: number = Math.max(this.toImgX(this.barMap.data.extractorRadius || 50), this.toImgZ(this.barMap.data.extractorRadius || 50));

                for (const metalSpot of this.mapData.data.metalSpots) {
                    g.append("circle")
                        .attr("cx", this.toImgX(metalSpot.x))
                        .attr("cy", this.toImgZ(metalSpot.z))
                        .attr("r", `${r}`)
                        .style("fill", "#FF0000FF")
                        .style("stroke", "#000000CC")
                        .style("stroke-width", "2px")
                        .style("paint-order", "fill stroke");

                    textG.append("text")
                        .attr("x", this.toImgX(metalSpot.x))
                        .attr("y", this.toImgZ(metalSpot.z))
                        .style("fill", "white")
                        .attr("text-anchor", "middle")
                        .style("font-size", "1.3rem")
                        .style("paint-order", "stroke")
                        .style("stroke", "black").style("stroke-width", "2px")
                        .style("pointer-events", "none")
                        .text(`${metalSpot.worth.toFixed(1)}`);
                }
            },

            drawMap: function(): void {
                if (this.svg == null) { return console.warn(`cannot draw map: svg is null`); }
                if (this.root == null) { return console.warn(`cannot draw map: root is null`); }

                this.root.selectAll("*:not(.map-no-remove)").remove();

                this.drawStartSpotMetadata();
                this.drawStartSpotStats();
                this.drawMetalSpots();
            },

            drawStartSpotStats: function(): void {
                if (this.svg == null) { return console.warn(`cannot draw map: svg is null`); }
                if (this.root == null) { return console.warn(`cannot draw map: root is null`); }

                if (this.stats.state != "loaded") {
                    console.warn(`Map> cannot drawMap, stats is not loaded`);
                    return;
                }

                const cellSize: number = 128;

                if (this.selectedGamemode == 0 && this.startSpotGamemodes.length > 0) {
                    this.selectedGamemode = this.sumMapStats.gamemode;
                }

                const spots: MapStatsStartSpot[] = this.stats.data.startSpots.filter(iter => iter.gamemode == this.selectedGamemode);

                const max: number = Math.max(...spots.map(iter => iter.countTotal));

                for (const spot of spots) {
                    const winRate: number = spot.countWin / Math.max(1, spot.countTotal);

                    const opacity: number = this.lerp(0, 100, spot.countTotal / Math.max(1, max));
                    let color: RGB = this.palette[0];
                    if (winRate <= 0.44) {
                        color =  this.palette[0];
                    } else if (winRate > 0.44 && winRate <= 0.46) {
                        color = this.palette[1];
                    } else if (winRate > 0.46 && winRate <= 0.49) {
                        color = this.palette[2];
                    } else if (winRate > 0.49 && winRate <= 0.51) {
                        color = this.palette[3];
                    } else if (winRate > 0.51 && winRate <= 0.54) {
                        color = this.palette[4];
                    } else if (winRate > 0.54 && winRate <= 0.56) {
                        color = this.palette[5];
                    } else {
                        color = this.palette[6];
                    }

                    const c: string = ColorUtils.rgbaToString(color, Math.max(0.15, Math.pow((opacity / 100), (1 / Math.E))));

                    this.root.append("rect")
                        .attr("id", `start-spot-${spot.startX}-${spot.startZ}`)
                        .attr("x", this.toImgX(spot.startX))
                        .attr("y", this.toImgZ(spot.startZ))
                        .attr("width", `${this.toImgX(cellSize)}px`)
                        .attr("height", `${this.toImgZ(cellSize)}px`)
                        //.style("fill", `rgba(255, 0, 0, ${opacity / 100})`)
                        .style("fill", c)
                        //.style("stroke", "#0000007F")
                        //.style("stroke-width", "1px")
                        .style("paint-order", "fill stroke")
                        .on("mouseenter", (ev: any) => {
                            const id: string = ev.target.id;
                            const parts: string[] = id.split("-");
                            const startX: number = Number.parseInt(parts[2]);
                            const startZ: number = Number.parseInt(parts[3]);

                            if (this.stats.state != "loaded") {
                                return;
                            }

                            const startSpot = this.stats.data.startSpots.find(iter => iter.startX == startX && iter.startZ == startZ && iter.gamemode == this.selectedGamemode);
                            if (startSpot == undefined) {
                                console.log(`Map> missing start spot at (${startX},${startZ})`);
                                return;
                            }

                            this.showTooltip(`${startX},${startZ}<br><table class="table table-sm mb-0">
                                <tr><td>Starts</td><td>${LocaleUtil.locale(startSpot.countTotal, 0)}</td></tr>
                                <tr><td>Wins</td><td>${LocaleUtil.locale(startSpot.countWin, 0)} (${Math.round(startSpot.countWin / startSpot.countTotal * 100)}%)</td></tr></table>`);
                        })
                        .on("mousemove", (ev: any) => {
                            this.moveTooltip(ev);
                        })
                        .on("mouseleave", (ev: any) => {
                            this.hideTooltip();
                        });
                }

            },

            saveOverride: async function(index: number): Promise<void> {
                if (index < 0 || index > this.positions.length) {
                    throw `bad index`;
                }

                const pos = this.positions[index];

                console.log(`${pos.mapFilename} ${pos.version} ${pos.position} ${pos.role} ${pos.maxRadius}`);

                if (pos.maxRadius == 0 || pos.maxRadius == "") {
                    pos.maxRadius = null;
                }

                await MapApi.updateStartSpotPositionRoleOverride(pos.mapFilename, pos.version, pos.position, pos.role, pos.maxRadius);

                this.bind();
            },

            copyOverrides: async function(): Promise<void> {
                for (const pos of this.positions) {
                    await MapApi.updateStartSpotPositionRoleOverride(this.overrideCopy.map, this.overrideCopy.version, pos.position, pos.role, pos.maxRadius);
                }

                Toaster.add("Done", `copied ${this.positions.length} to ${this.overrideCopy.map} v${this.overrideCopy.version}`)

                this.bind();
            },

            recalculateMapStartSpots: async function(): Promise<void> {
                const ret = await MapApi.recalculatePlayerStartSpots(this.mapFilename);
                if (ret.state == "loaded") {
                    Toaster.add("done!", "recalulcated player start spots for map", "success");
                }
            }

        },

        computed: {
            mapUrl: function(): string {
                return `/image-proxy/MapBackground?mapName=${this.mapFilename}&size=texture-lq`;
            },

            mapSaturation: function() {
                return {
                    "filter": "saturation(50%);"
                }
            },

            sumMapStats: function(): MapStatsByGamemode {
                const stats: MapStatsByGamemode = new MapStatsByGamemode();
                if (this.stats.state != "loaded") {
                    return stats;
                }

                let maxIndex: number = 0;
                let maxValue: number = 0;
                for (let i = 0; i < this.stats.data.stats.length; ++i) {
                    const stat: MapStatsByGamemode = this.stats.data.stats[i];

                    if (stat.playCountAllTime > maxValue) {
                        maxIndex = i;
                        maxValue = stat.playCountAllTime;
                    }
                }

                stats.gamemode = this.stats.data.stats[maxIndex].gamemode;
                stats.playCountAllTime = this.stats.data.stats.reduce(((acc, iter) => acc += iter.playCountAllTime), 0);
                stats.playCountMonth = this.stats.data.stats.reduce(((acc, iter) => acc += iter.playCountMonth), 0);
                stats.playCountWeek = this.stats.data.stats.reduce(((acc, iter) => acc += iter.playCountWeek), 0);
                stats.playCountDay = this.stats.data.stats.reduce(((acc, iter) => acc += iter.playCountDay), 0);
                
                stats.durationAverageMs = this.stats.data.stats.reduce((acc, iter) => acc += iter.durationAverageMs, 0) / this.stats.data.stats.length;
                stats.durationMedianMs = this.stats.data.stats.reduce((acc, iter) => acc += iter.durationMedianMs, 0) / this.stats.data.stats.length;

                return stats;
            },

            gamemodeMapStats: function(): MapStatsOpeningLab[] {
                const stats: Map<string, MapStatsOpeningLab> = new Map();
                if (this.stats.state != "loaded") {
                    return [];
                }

                const now: Date = new Date(Date.now());

                const lx: luxon.DateTime = luxon.DateTime.fromJSDate(now);
                const day1: number = lx.minus(luxon.Duration.fromDurationLike({ days: 1 })).toJSDate().getTime();
                const day7: number = lx.minus(luxon.Duration.fromDurationLike({ days: 7 })).toJSDate().getTime();
                const day30: number = lx.minus(luxon.Duration.fromDurationLike({ days: 30 })).toJSDate().getTime();

                for (const elem of this.stats.data.openingLabs) {

                    const key: string = `${elem.gamemode}-${elem.definitionName}`;

                    const gm: MapStatsOpeningLab = stats.get(key) ?? new MapStatsOpeningLab();
                    gm.gamemode = elem.gamemode;
                    gm.defName = elem.definitionName;
                    gm.mapFilename = elem.mapFilename;

                    gm.countTotal += elem.count;
                    gm.winTotal += elem.wins;

                    if (elem.day.getTime() > day1) {
                        gm.countDay += elem.count;
                        gm.winDay += elem.wins;
                    }

                    if (elem.day.getTime() > day7) {
                        gm.countWeek += elem.count;
                        gm.winWeek += elem.wins;
                    }

                    if (elem.day.getTime() > day30) {
                        gm.countMonth += elem.count;
                        gm.winMonth += elem.wins;
                    }

                    stats.set(key, gm);
                }

                return Array.from(stats.values()).sort((a, b) => a.gamemode - b.gamemode || a.defName.localeCompare(b.defName));
            },

            selectedGamemodeOpeningLabStats: function(): MapStatsOpeningLab[] {
                return this.gamemodeMapStats.filter(iter => iter.gamemode == this.selectedGamemode);
            },

            root: function(): d3.Selection<SVGGElement, unknown, HTMLElement, unknown> | null {
                return ROOT;
            },

            svg: function() {
                return SVG;
            },

            viewboxStr: function(): string {
                return `${0},${0},${this.imgW},${this.imgH}`;
            },

            loadingRectangleDimensions: function() {
                if (this.barMap.state != "loaded") {
                    return;
                }

                const mapRatio: number = (this.barMap.data == null) ? 1 : this.barMap.data.width / this.barMap.data.height;

                return {
                    "width": `500px`,
                    "height": `${500 / mapRatio}px`
                };
            },

            startSpotGamemodes: function(): number[] {
                if (this.stats.state != "loaded") {
                    return [];
                }

                return Array.from(new Set(this.stats.data.startSpots.map(iter => iter.gamemode)).values()).sort();
            },

            factionStats: function(): MapStatsByFaction[] {
                if (this.stats.state != "loaded") {
                    return [];
                }

                return this.stats.data.factionStats.filter((iter) => iter.gamemode == this.selectedGamemode);
            },

            openingLabs: function(): MapStatsDailyOpeningLab[] {
                if (this.stats.state != "loaded") {
                    return [];
                }

                return [
                    ...this.stats.data.openingLabs.filter((iter) => iter.gamemode == this.selectedGamemode)
                ].sort((a, b) => a.definitionName.localeCompare(b.definitionName));
            },

            openingLabSum: function(): number {
                return this.openingLabs.reduce((acc, iter) => acc += iter.count, 0);
            },

            mapSymmetryAxis: function(): string {
                if (this.barMap.state != "loaded") {
                    return SymmetryAxis.getName(SymmetryAxis.MISSING);
                }

                return SymmetryAxis.getName(this.barMap.data.symmetryAxis);
            },

            isMapEditor: function(): boolean {
                return AccountUtil.hasPermission("Gex.MapStartSpot.Editor");
            },

            isDev: function(): boolean {
                return AccountUtil.hasPermission("Gex.Dev");
            },

            metalMinValue: function(): number {
                if (this.mapData.state != "loaded" || this.mapData.data.metalSpots == null) {
                    return 0;
                }

                return Number.parseFloat(Math.min(...this.mapData.data.metalSpots.map(iter => iter.worth)).toFixed(1));
            },

            metalMaxWorth: function(): number {
                if (this.mapData.state != "loaded" || this.mapData.data.metalSpots == null) {
                    return 0;
                }

                return Number.parseFloat(Math.max(...this.mapData.data.metalSpots.map(iter => iter.worth)).toFixed(1));
            },

            metalSpotStats: function(): MetalSpotStat[] {
                if (this.mapData.state != "loaded" || this.mapData.data.metalSpots == null) {
                    return [];
                }

                const map: Map<number, MetalSpotStat> = new Map();

                for (const metalSpot of this.mapData.data.metalSpots) {
                    const worth: number = Number.parseFloat(metalSpot.worth.toFixed(1));

                    const stat: MetalSpotStat = map.get(worth) ?? { value: worth, count: 0 };
                    stat.count += 1;

                    map.set(worth, stat);
                }
                
                return Array.from(map.values()).sort((a, b) => {
                    return b.count - a.count;
                });
            },

            maxMetalFromMex: function(): number {
                return this.metalSpotStats.reduce((acc, iter) => acc += iter.value * iter.count, 0);
            }
        },

        watch: {
            selectedGamemode: function(): void {
                this.drawMap();
            },

            showStartSpotMetadata: function(): void {
                if (this.root == null) {
                    return;
                }

                this.root.select("#start-spot-metadata-group")
                    .style("opacity", this.showStartSpotMetadata == true ? "1" : "0")
            },

            showMetalSpots: function(): void {
                if (this.root == null) {
                    return;
                }

                this.root.select("#metal-spots-group")
                    .style("opacity", this.showMetalSpots == true ? "1" : "0")
            },

            showMetalSpotValue: function(): void {
                if (this.root == null) {
                    return;
                }

                this.root.select("#metal-spots-value-group")
                    .style("opacity", this.showMetalSpotValue == true ? "1" : "0");
            }
        },

        components: {
            ApiError, MatchList, ToggleButton, Collapsible,
            MapDailyPlaysView, MapPositionLeaderboard,
            UnitIcon
        }
    });
    export default MapView;

</script>