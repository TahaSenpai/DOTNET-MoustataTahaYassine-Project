// Validation côté client au format français : accepte la virgule dans les nombres décimaux
// (« 1500,50 »). Chargé après jquery.validate (voir _ValidationScriptsPartial).
(function ($) {
    "use strict";
    if (!$ || !$.validator) return;

    const versNombre = v => parseFloat(String(v).replace(/\s/g, "").replace(",", "."));

    $.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?\d+(?:[.,]\d+)?$/.test(String(value).replace(/\s/g, ""));
    };

    $.validator.methods.range = function (value, element, param) {
        const n = versNombre(value);
        return this.optional(element) || (n >= param[0] && n <= param[1]);
    };
})(window.jQuery);
