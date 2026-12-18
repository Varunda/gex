
<template>
    <div :class="cssClass" :style="cssStyle"></div>
</template>

<script lang="ts">
    import Vue from "vue";

    export const UnitIcon = Vue.extend({
        props: {
            name: { type: String, required: true },
            color: { type: String, required: false },
            size: { type: Number, required: false, default: 24 },
            HideTitle: { type: Boolean, required: false, default: false }
        },

        data: function() {
            return {
                id: Math.floor(Math.random() * 100000) as number,
            }
        },

        mounted: function(): void {
            //this.getOffset();
        },

        methods: {

        },

        computed: {

            cssClass: function(): any {
                return [ "bui", `bui-${this.name}` ];
            },

            cssStyle: function(): any {
                return {
                    '--size': this.size,
                    '--url': this.url,
                }
            },

            url: function(): string {
                let str: string = `url("/image-proxy/UnitIconAtlas`;

                if (this.color) {
                    let c: string = this.color;
                    if (c.startsWith("#")) {
                        c = Number.parseInt(c.substring(1), 16).toString();
                    }

                    str += `?color=${c}`;
                }

                return str + "\")";
            }
        }

    });
    export default UnitIcon;
</script>