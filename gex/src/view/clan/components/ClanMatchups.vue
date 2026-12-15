<template>
    <div>
        <h2 class="wt-header-no-border">
            Clan matchups
        </h2>

        <a-table :entries="clanMatchups"
            :default-page-size="10" :hover="true" :show-filters="true"
            default-sort-field="plays" default-sort-order="desc">

            <a-col>
                <a-header>
                    <b>Clan</b>
                </a-header>

                <a-filter field="tag" type="string" method="input"
                    :conditions="[ 'contains', 'equals' ]">
                </a-filter>

                <a-body v-slot="entry">
                    {{ entry.tag }}
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Plays</b>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.plays | locale(0) }}
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Win rate</b>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.winRate | locale(0) }}%
                    (<span class="text-win">{{ entry.wins }}</span>
                    /
                    <span class="text-loss">{{ entry.losses }}</span>)
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Gamemode</b>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.gamemode | gamemode }}
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>Map</b>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.map }}
                </a-body>
            </a-col>

            <a-col>
                <a-header>
                    <b>View matches</b>
                </a-header>

                <a-body v-slot="entry">
                    <a href="javascript:void(0);" @click="viewMatches(entry.clanID)">
                        View
                    </a>
                </a-body>
            </a-col>
        </a-table>

        <div v-if="selectedClan != null">

            <h4 class="wt-header d-flex">
                <div class="flex-grow-1">
                    View matches against {{ selectedClan }}
                </div>

                <span class="ms-auto" @click="selectedClan = null">
                    &times;
                </span>
            </h4>

            <clan-match-list :matches="clanMatches"></clan-match-list>

        </div>

    </div>
    
</template>

<script lang="ts">
    import Vue, { PropType } from "vue";
    import { Loadable, Loading } from "Loading";

    import { ApiBarClan } from "model/clan/ApiBarClan";

    import { BarClanMatchView, ClanMatchup, Common } from "../common";

    import InfoHover from "components/InfoHover.vue";
    import ToggleButton from "components/ToggleButton";
    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";
    import ClanMatchList from "./ClanMatchList.vue";

    import "filters/MomentFilter";
    import "filters/TimeAgoFilter";
    import "filters/TimeAgoRelativeFilter";
    import "filters/LocaleFilter";
    import "filters/BarGamemodeFilter";

    export const ClanMatchups = Vue.extend({
        props: {
            clan: { type: Object as PropType<ApiBarClan>, required: true }
        },

        data: function() {
            return {
                selectedClan: null as string | null
            }
        },

        methods: {
            viewMatches: function(clan: string): void {
                this.selectedClan = clan;
            }
        },

        computed: {
            clanMatchups: function(): Loading<ClanMatchup[]> {
                return Loadable.loaded(Common.clanMatchups(this.clan));
            },

            expandedMatches: function(): BarClanMatchView[] {
                return Common.expandedMatches(this.clan);
            },

            clanMatches: function(): Loading<BarClanMatchView[]> {
                if (this.selectedClan == null) {
                    return Loadable.idle();
                }

                return Loadable.loaded(this.expandedMatches.filter(iter => {
                    return iter.opponentClans.indexOf(this.selectedClan!) > -1;
                }));
            }
        },

        components: {
            ToggleButton, InfoHover,
            ClanMatchList,
            ATable, AHeader, ABody, AFooter, AFilter, ACol,
        }
    });
    export default ClanMatchups;
</script>