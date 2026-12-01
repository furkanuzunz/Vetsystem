(function ($) {
    "use strict";

    // HTML tarih alanı ISO (yıl-ay-gün) üretir; günler karşılaştırılabilir.
    $.validator.addMethod("notfuture", function (value, element, today) {
        return this.optional(element) ||
            (/^\d{4}-\d{2}-\d{2}$/.test(value) && value <= today);
    });
    $.validator.unobtrusive.adapters.addSingleVal("notfuture", "today");

    $.validator.addMethod("phone", function (value, element) {
        if (this.optional(element)) return true;
        // Temel telefon biçimi; son karar her zaman sunucu doğrulamasındadır.
        return /\d/.test(value) &&
            /^[+\d\s().-]+(?:\s*(?:ext\.?|x|#)\s*\d+)?$/i.test(value);
    });
    $.validator.unobtrusive.adapters.addBool("phone");

    $.extend($.validator.messages, {
        required: "Bu alan gereklidir.",
        email: "Geçerli bir e-posta adresi giriniz.",
        number: "Geçerli bir sayı giriniz.",
        date: "Geçerli bir tarih giriniz.",
        min: $.validator.format("En az {0} olmalıdır."),
        max: $.validator.format("En fazla {0} olmalıdır."),
        range: $.validator.format("{0} ile {1} arasında olmalıdır."),
        maxlength: $.validator.format("En fazla {0} karakter giriniz.")
    });
})(jQuery);
