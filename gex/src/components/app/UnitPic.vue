<template>
    <div :class="cssClass" :style="cssStyle"></div>
</template>

<script lang="ts">
    import Vue from "vue";

    export const UnitPic = Vue.extend({
        props: {
            name: { type: String, required: true },
            size: { type: Number, required: false, default: 128 }
        },

        computed: {
            cssClass: function(): any {
                return [ "bup", `bup-${this.name}` ];
            },

            cssStyle: function(): any {
                return {
                    '--size': this.size,
                    '--url': this.url,
                }
            },

            url: function(): string {
                return `url("/image-proxy/UnitPicAtlas.jpg")`;
            },
        }
    });
    export default UnitPic;
</script>