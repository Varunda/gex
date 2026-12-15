<template>
    <div>
        <h2 class="wt-header-no-border mb-0">
            Members
        </h2>

        <a-table :entries="clanPairings"
            :default-page-size="10"
            default-sort-field="plays" default-sort-order="desc"
            :show-filters="true">

            <a-col>
                <a-header>
                    <b>Group</b>
                </a-header>

                <a-body v-slot="entry">
                    <div style="max-width: 600px" class="member-list join-plus">
                        <span v-for="user in entry.members" :key="user.userID">
                            <a :href="'/user/' + user.userID" target="_blank" ref="nofollow">{{ user.username }}</a><wbr>
                        </span>
                    </div>
                </a-body>
            </a-col>

            <a-col sort-field="plays">
                <a-header>
                    <b>Plays</b>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.plays }}
                </a-body>
            </a-col>

            <a-col sort-field="wins">
                <a-header>
                    <b>Win rate</b>
                </a-header>

                <a-body v-slot="entry">
                    {{ entry.wins / entry.plays * 100 | locale(0) }}%

                    (<span class="text-win">{{ entry.wins }}</span>
                    /
                    <span class="text-loss">{{ entry.losses }}</span>)
                </a-body>
            </a-col>
        </a-table>

    </div>
</template>

<script lang="ts">
    import Vue, { PropType } from "vue";
    import { Loadable, Loading } from "Loading";

    import { ApiBarClan } from "model/clan/ApiBarClan";

    import { ClanPairing, Common } from "../common";

    import InfoHover from "components/InfoHover.vue";
    import ToggleButton from "components/ToggleButton";
    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";

    import "filters/MomentFilter";
    import "filters/TimeAgoFilter";
    import "filters/TimeAgoRelativeFilter";
    import "filters/LocaleFilter";
    import "filters/BarGamemodeFilter";

    export const ClanGroups = Vue.extend({
        props: {
            clan: { type: Object as PropType<ApiBarClan>, required: true }
        },

        data: function() {
            return {

            }
        },

        methods: {

        },

        computed: {

            clanPairings: function(): Loading<ClanPairing[]> {
                return Loadable.loaded(Common.getPairings(this.clan));
            },

        },

        components: {
            ToggleButton, InfoHover,
            ATable, AHeader, ABody, AFooter, AFilter, ACol,
        }
    });
    export default ClanGroups;
</script>