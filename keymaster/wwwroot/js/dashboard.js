/* =====================================================================
   KeyMaster – dashboard.js
   Henter dashboardets tal igen hvert 30. sekund (HomeController.Live)
   med de samme filtre. Siden virker uden JavaScript: så opdateres den
   bare ikke af sig selv. Ingen inline-scripts i views.
   ===================================================================== */
(function () {
    "use strict";

    var REFRESH_MS = 30000;
    var TIMEOUT_MS = 10000;
    var MAX_RETRY_MS = 60000;
    var PARTIAL_HEADER = "X-KeyMaster-Partial";
    var NORMAL_MESSAGE = "Siden opdateres automatisk hvert 30. sekund.";

    function ready(callback) {
        if (document.readyState === "loading") {
            document.addEventListener("DOMContentLoaded", callback);
        } else {
            callback();
        }
    }

    ready(function () {
        var container = document.querySelector("[data-dashboard-live]");
        if (!container || !window.fetch || !window.DOMParser) {
            return;
        }

        var url = container.getAttribute("data-live-url");
        var status = document.querySelector("[data-live-status]");
        var time = document.querySelector("[data-live-time]");
        var message = document.querySelector("[data-live-message]");
        var timer = null;
        var busy = false;
        var stopped = false;
        var failures = 0;
        var lastSuccess = Date.now();

        function setMessage(text, isError) {
            if (message && message.textContent !== text) {
                message.textContent = text;
            }
            if (status) {
                status.classList.toggle("error", !!isError);
            }
        }

        function schedule(delay) {
            window.clearTimeout(timer);
            if (!stopped) {
                timer = window.setTimeout(refresh, delay);
            }
        }

        // De åbne tabeller (<details>) og fokus bevares, når indholdet skiftes ud.
        function openDetails() {
            var open = [];
            container.querySelectorAll("details").forEach(function (details, index) {
                if (details.open) {
                    open.push(index);
                }
            });
            return open;
        }

        function focusedHref() {
            var active = document.activeElement;
            return active && container.contains(active) ? active.getAttribute("href") : null;
        }

        function replace(html) {
            var parsed = new DOMParser().parseFromString(html, "text/html");
            var dashboard = parsed.querySelector(".dashboard");
            if (!dashboard) {
                throw new Error("Svaret indeholdt ikke dashboardet.");
            }

            var open = openDetails();
            var href = focusedHref();
            container.replaceChildren(document.importNode(dashboard, true));

            var details = container.querySelectorAll("details");
            open.forEach(function (index) {
                if (details[index]) {
                    details[index].open = true;
                }
            });
            if (href) {
                var target = Array.prototype.find.call(container.querySelectorAll("a[href]"), function (link) {
                    return link.getAttribute("href") === href;
                });
                if (target) {
                    target.focus({ preventScroll: true });
                }
            }

            var generated = dashboard.getAttribute("data-generated-text");
            if (time && generated) {
                time.textContent = generated;
            }
        }

        function refresh() {
            if (busy || stopped) {
                return;
            }
            if (document.visibilityState === "hidden") {
                // Fanen er skjult: vent, til den vises igen (visibilitychange).
                return;
            }

            busy = true;
            var controller = window.AbortController ? new AbortController() : null;
            var abort = controller ? window.setTimeout(function () { controller.abort(); }, TIMEOUT_MS) : null;

            fetch(url, {
                credentials: "same-origin",
                cache: "no-store",
                headers: { "Accept": "text/html" },
                signal: controller ? controller.signal : undefined
            }).then(function (response) {
                if (response.ok && !response.headers.get(PARTIAL_HEADER)) {
                    // Login-siden eller en anden side: brugeren er logget ud. Stop i stedet for at prøve igen og igen.
                    stopped = true;
                    setMessage("Du er ikke længere logget ind. Genindlæs siden for at logge ind igen.", true);
                    return null;
                }
                if (!response.ok) {
                    throw new Error("HTTP " + response.status);
                }
                return response.text();
            }).then(function (html) {
                if (html === null || stopped) {
                    return;
                }
                replace(html);
                failures = 0;
                lastSuccess = Date.now();
                setMessage(NORMAL_MESSAGE, false);
                schedule(REFRESH_MS);
            }).catch(function () {
                failures += 1;
                var delay = Math.min(MAX_RETRY_MS, 10000 * Math.pow(2, failures - 1));
                setMessage("Kunne ikke opdatere. Prøver igen om " + Math.round(delay / 1000) + " sekunder …", true);
                schedule(delay);
            }).finally(function () {
                busy = false;
                if (abort) {
                    window.clearTimeout(abort);
                }
            });
        }

        document.addEventListener("visibilitychange", function () {
            if (document.visibilityState === "visible" && !stopped) {
                // Har fanen været skjult længe, så hent med det samme. Ellers fortsæt planen.
                schedule(Date.now() - lastSuccess >= REFRESH_MS ? 0 : REFRESH_MS - (Date.now() - lastSuccess));
            }
        });

        schedule(REFRESH_MS);
    });
})();
