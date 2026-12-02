(function ($) {
    "use strict";
    $.validator.addMethod("kurus", function (value, element) {
        if (this.optional(element)) return true;
        if (!/^[+-]?\d+(?:\.\d+)?$/.test(value)) return false;
        const fraction = (value.split(".")[1] || "").replace(/0+$/, "");
        return fraction.length <= 2;
    });
    $.validator.unobtrusive.adapters.addBool("kurus");

    $.validator.addMethod("kapanissonra", function (value, element) {
        const row = element.closest("[data-saat-satiri]");
        return row.querySelector(".kapali-alani").checked ||
            this.optional(element) ||
            value > row.querySelector(".acilis-alani").value;
    });

    $(function () {
      document.querySelectorAll("[data-saat-satiri]").forEach(function (row) {
        const closed = row.querySelector(".kapali-alani");
        const open = row.querySelector(".acilis-alani");
        const close = row.querySelector(".kapanis-alani");
        $(close.form).validate();
        $(close).rules("add", { kapanissonra: true, messages: {
            kapanissonra: "Kapanış saati açılıştan sonra olmalıdır."
        } });
        function validate() {
            open.disabled = close.disabled = closed.checked;
            open.required = close.required = !closed.checked;
            close.setCustomValidity(!closed.checked && open.value &&
                close.value && close.value <= open.value
                ? "Kapanış saati açılıştan sonra olmalıdır." : "");
        }
        row.addEventListener("input", validate);
        row.addEventListener("change", validate);
        validate();
      });
    });
})(jQuery);
