<template>
    <div>
        <h2 class="wt-header-no-border mb-0">
            Recent clan matches
        </h2>

        <div>
            <clan-match-list :matches="expandedMatchesLoadable"></clan-match-list>
        </div>
    </div>
</template>

<script lang="ts">
    import Vue, { PropType } from "vue";
    import { Loadable, Loading } from "Loading";
    import Toaster from "Toaster";

    import { ApiBarClan } from "model/clan/ApiBarClan";

    import { BarClanMatchView, Common } from "../common";

    import ClanMatchList from "./ClanMatchList.vue";
    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";

    import "filters/MomentFilter";
    import "filters/TimeAgoFilter";
    import "filters/TimeAgoRelativeFilter";
    import "filters/LocaleFilter";
    import "filters/BarGamemodeFilter";

    export const ClanMatches = Vue.extend({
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
            expandedMatches: function(): BarClanMatchView[] {
                return Common.expandedMatches(this.clan);
            },

            expandedMatchesLoadable: function(): Loading<BarClanMatchView[]> {
                return Loadable.loaded(this.expandedMatches);
            }
        },

        components: {
            ClanMatchList,
            ATable, AHeader, ABody, AFooter, AFilter, ACol
        }
    });
    export default ClanMatches;
</script>