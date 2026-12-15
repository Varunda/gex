import Vue from "vue";

let pluralRules: Intl.PluralRules = new Intl.PluralRules(undefined, { type: "ordinal" });
const suffixes = new Map([
  ["one", "st"],
  ["two", "nd"],
  ["few", "rd"],
  ["other", "th"],
]);

Vue.filter("ordinal", (value: number): string => {
    return `${value}${suffixes.get(pluralRules.select(value))}`;
});