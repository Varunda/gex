<template>
    <div>
        Groups
    </div>
    
</template>

<script lang="ts">
    import Vue, { PropType } from "vue";
    import { Loadable, Loading } from "Loading";

    import { ApiBarClan } from "model/clan/ApiBarClan";
    import { BarClanFavoriteMap } from "model/clan/BarClanFavoriteMap";

    import InfoHover from "components/InfoHover.vue";
    import ToggleButton from "components/ToggleButton";
    import ATable, { ABody, AFilter, AFooter, AHeader, ACol } from "components/ATable";

    import "filters/MomentFilter";
    import "filters/TimeAgoFilter";
    import "filters/TimeAgoRelativeFilter";
    import "filters/LocaleFilter";
    import "filters/BarGamemodeFilter";

    export const ClanAAAA = Vue.extend({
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

        },

        components: {
            ToggleButton, InfoHover,
            ATable, AHeader, ABody, AFooter, AFilter, ACol,
        }
    });
    export default ClanAAAA;
</script>