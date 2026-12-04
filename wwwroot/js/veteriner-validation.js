(function ($) {
    "use strict";

    function dakika(value) {
        const match = /^([01]\d|2[0-3]):([0-5]\d)(?::00)?$/.exec(value);
        return match ? Number(match[1]) * 60 + Number(match[2]) : null;
    }

    $.validator.addMethod("vetdakika", function (value, element) {
        return this.optional(element) || dakika(value) !== null;
    });
    $.validator.addMethod("vetbitissonra", function (value, element) {
        const start = dakika(element.form.querySelector("[data-vet-baslangic]").value);
        const finish = dakika(value);
        return this.optional(element) || start === null || finish === null || finish > start;
    });

    $(function () {
        document.querySelectorAll("[data-vet-musaitlik]").forEach(function (form) {
            const start = form.querySelector("[data-vet-baslangic]");
            const finish = form.querySelector("[data-vet-bitis]");
            $(form).validate();
            [start, finish].forEach(function (element) {
                $(element).rules("add", { vetdakika: true, messages: {
                    vetdakika: "Saatleri dakika hassasiyetinde giriniz."
                } });
            });
            $(finish).rules("add", { vetbitissonra: true, messages: {
                vetbitissonra: "Bitiş başlangıçtan sonra olmalıdır; gece vardiyası desteklenmiyor."
            } });

            function kontrolEt() {
                const baslangic = dakika(start.value);
                const bitis = dakika(finish.value);
                start.setCustomValidity(start.value && baslangic === null
                    ? "Saatleri dakika hassasiyetinde giriniz." : "");
                finish.setCustomValidity(finish.value && bitis === null
                    ? "Saatleri dakika hassasiyetinde giriniz."
                    : baslangic !== null && bitis !== null && bitis <= baslangic
                        ? "Bitiş başlangıçtan sonra olmalıdır; gece vardiyası desteklenmiyor." : "");
                if (finish.value) $(finish).valid();
            }
            form.addEventListener("input", kontrolEt);
            form.addEventListener("change", kontrolEt);
            kontrolEt();
        });
    });
})(jQuery);
