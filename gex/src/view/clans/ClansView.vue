<template>
    <div>
        <div class="alert alert-warning text-center">
            <b>Work in progress</b>
        </div>

        <div class="alert alert-info text-center">
            Clans represent a best guess of who is in a clan, and clan data is not 100% accurate.
            <a href="/faq#clan-accuracy" target="_blank" ref="nofollow">Learn more.</a>
        </div>

        <a-table :entries="clans" 
            :hover="true" :striped="true"
            :show-filters="true"
            default-sort-field="medianSkill" default-sort-order="desc">

            <a-col sort-field="tag">
                <a-header>
                    <b>Clan</b>
                </a-header>

                <a-filter field="tag" type="string" method="input"
                    :conditions="[ 'contains', 'equals' ]">
                </a-filter>

                <a-body v-slot="entry">
                    <a :href="'/clan/' + entry.id">
                        {{ entry.tag }}
                    </a>
                </a-body>
            </a-col>

            <a-col sort-field="playerCount">
                <a-header>
                    <b>Players</b>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.playerCount }}
                </a-body>
            </a-col>

            <a-col sort-field="medianSkill">
                <a-header>
                    <b>Rating</b>
                    <info-hover text="Median of each member's highest OS"></info-hover>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.medianSkill | locale(2) }}
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Favorite gamemode</b>
                </a-header>

                <a-filter field="favoriteGamemode" type="number" method="dropdown" :source="source.gamemode"
                    :conditions="[ 'equals' ]">
                </a-filter>

                <a-body v-slot="entry">
                    {{ entry.favoriteGamemode | gamemode }}
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Favorite map</b>
                </a-header>

                <a-filter field="favoriteMap" type="string" method="input"
                    :conditions="[ 'contains', 'equals' ]">
                </a-filter>

                <a-body v-slot="entry">
                    <a :title="entry.favoriteMap" :href="'/mapname/' + entry.favoriteMap" target="_blank" ref="nofollow">
                        <span v-if="fullMapNames == false">
                            {{ entry.favoriteMap | mapName }}
                        </span>
                        <span v-else>
                            {{ entry.favoriteMap }}
                        </span>
                    </a>
                </a-body>
            </a-col>
            
            <a-col>
                <a-header>
                    <b>View</b>
                </a-header>

                <a-body v-slot="entry">
                    <a :href="'/clan/' + entry.id">
                        View
                    </a>
                </a-body>
            </a-col>
        </a-table>

        <toggle-button v-model="fullMapNames">
            Show full map name
        </toggle-button>
    </div>
    
</template>

<script lang="ts">
    import Vue from "vue";
    import { Loadable, Loading } from "Loading";

    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";
    import InfoHover from "components/InfoHover.vue";
    import ToggleButton from "components/ToggleButton";

    import { BarClan } from "model/clan/BarClan";

    import { BarClanApi } from "api/BarClanApi";

    import "filters/MomentFilter";
    import "filters/LocaleFilter";
    import "filters/BarGamemodeFilter";
    import "filters/MapNameFilter";

    import { GamemodeUtil } from "util/Gamemode";

    export const ClansView = Vue.extend({
        props: {

        },

        data: function() {
            return {
                clans: Loadable.idle() as Loading<BarClan[]>,

                fullMapNames: false as boolean
            }
        },

        mounted: function(): void {
            document.title = "Gex / Clans";
            this.bindAll();
        },
        
        methods: {
            bindAll: async function(): Promise<void> {
                this.clans = Loadable.loading();
                this.clans = await BarClanApi.getAll();
            }

        },

        computed: {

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

        components: {
            InfoHover, ToggleButton,
            ATable, AHeader, ABody, AFooter, AFilter, ACol,
        }
    });
    export default ClansView;

</script>