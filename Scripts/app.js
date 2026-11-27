(function () {
    "use strict";

    window.forjaCheckAll = function (checked) {
        var boxes = document.querySelectorAll(".check-list input[type='checkbox']");
        for (var i = 0; i < boxes.length; i += 1) { boxes[i].checked = checked; }
    };

    window.forjaToast = function (message, type) {
        var stack = document.getElementById("toastStack");
        if (!stack || !message) { return; }
        var toast = document.createElement("div");
        toast.className = "toast" + (type === "error" ? " is-error" : "");
        toast.textContent = message;
        stack.appendChild(toast);
        window.setTimeout(function () {
            toast.style.opacity = "0";
            toast.style.transform = "translateY(6px)";
            toast.style.transition = "opacity .2s ease, transform .2s ease";
            window.setTimeout(function () { toast.remove(); }, 220);
        }, 4200);
    };

    document.addEventListener("click", function (event) {
        var trigger = event.target.closest("[data-confirm]");
        if (!trigger) { return; }
        var message = trigger.getAttribute("data-confirm");
        if (message && !window.confirm(message)) {
            event.preventDefault();
            event.stopPropagation();
        }
    });

    document.addEventListener("DOMContentLoaded", function () {
        var url = new URL(window.location.href);
        if (url.searchParams.get("created") === "1") {
            window.forjaToast("Plan semanal creado. ¡A por todas!");
            url.searchParams.delete("created");
            window.history.replaceState({}, "", url.pathname + (url.search ? url.search : "") + url.hash);
        }

        var activeNav = document.querySelector(".mobile-tabbar .tab-item.is-active");
        if (activeNav) { activeNav.setAttribute("aria-current", "page"); }

        var participants = document.getElementById("participantsSelect");
        if (participants) {
            participants.setAttribute("data-previous", participants.value);
            participants.addEventListener("change", function () {
                if (typeof PageMethods === "undefined" || !PageMethods.SetParticipants) {
                    window.forjaToast("No se pudo guardar el número de personas.", "error");
                    return;
                }
                var dayId = parseInt(participants.getAttribute("data-day-id"), 10);
                var value = parseInt(participants.value, 10);
                var previous = participants.getAttribute("data-previous");
                if (!dayId || !value) { return; }

                participants.disabled = true;
                PageMethods.SetParticipants(dayId, value, function () {
                    participants.disabled = false;
                    participants.setAttribute("data-previous", value);
                    var optionText = participants.options[participants.selectedIndex].text;
                    window.forjaToast(value > 1
                        ? "Entrenamiento para " + optionText + "."
                        : "Entrenamiento individual.");
                }, function (error) {
                    participants.disabled = false;
                    participants.value = previous;
                    var message = "No se pudo guardar el número de personas.";
                    if (error && error.get_message) { message = error.get_message(); }
                    window.forjaToast(message, "error");
                });
            });
        }
    });
})();
