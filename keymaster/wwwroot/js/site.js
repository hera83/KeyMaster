/* =====================================================================
   KeyMaster – site.js
   Små forbedringer oven på sider, der også virker uden JavaScript:
   mobilmenu, kopiér-knapper, dialoger (fallback til invoker commands)
   og lukning af dropdown-menuer. Ingen inline-scripts i views.
   ===================================================================== */
(function () {
    "use strict";

    // Fortæller CSS'en, at JavaScript kører (fx den sammenklappelige menu på mobil).
    document.documentElement.classList.add("js");

    function ready(callback) {
        if (document.readyState === "loading") {
            document.addEventListener("DOMContentLoaded", callback);
        } else {
            callback();
        }
    }

    // ---------------------------------------------------------------
    // Mobilmenu: knappen med data-nav-toggle åbner og lukker sidebaren.
    // ---------------------------------------------------------------
    function initNavigation() {
        var toggle = document.querySelector("[data-nav-toggle]");
        if (!toggle) {
            return;
        }

        function setOpen(open) {
            document.body.classList.toggle("nav-open", open);
            toggle.setAttribute("aria-expanded", open ? "true" : "false");
        }

        toggle.addEventListener("click", function (event) {
            event.stopPropagation();
            setOpen(!document.body.classList.contains("nav-open"));
        });

        // Klik på den mørke baggrund (body::after) eller på et menupunkt lukker menuen.
        document.addEventListener("click", function (event) {
            if (!document.body.classList.contains("nav-open")) {
                return;
            }
            var sidebar = document.getElementById(toggle.getAttribute("aria-controls"));
            if (event.target === document.body || (sidebar && event.target.closest("a") && sidebar.contains(event.target))) {
                setOpen(false);
            }
        });

        document.addEventListener("keydown", function (event) {
            if (event.key === "Escape" && document.body.classList.contains("nav-open")) {
                setOpen(false);
                toggle.focus();
            }
        });
    }

    // ---------------------------------------------------------------
    // Kopiér-knapper (km-secret-once): data-copy-target peger på et input.
    // ---------------------------------------------------------------
    function initCopyButtons() {
        document.addEventListener("click", function (event) {
            var button = event.target.closest("[data-copy-target]");
            if (!button) {
                return;
            }

            var input = document.getElementById(button.getAttribute("data-copy-target"));
            if (!input) {
                return;
            }

            var label = button.querySelector("span") || button;
            var original = label.textContent;

            function done(text) {
                label.textContent = text;
                window.setTimeout(function () { label.textContent = original; }, 2000);
            }

            function fallback() {
                input.focus();
                input.select();
                try {
                    done(document.execCommand("copy") ? "Kopieret" : "Markér og kopiér");
                } catch (e) {
                    done("Markér og kopiér");
                }
            }

            if (navigator.clipboard && window.isSecureContext) {
                navigator.clipboard.writeText(input.value).then(function () { done("Kopieret"); }, fallback);
            } else {
                fallback();
            }
        });

        document.addEventListener("focusin", function (event) {
            if (event.target.matches && event.target.matches("[data-select-on-focus]")) {
                event.target.select();
            }
        });
    }

    // ---------------------------------------------------------------
    // Dialoger (km-confirm): knapper med commandfor og command="show-modal" / "close".
    // Nyere browsere gør det selv. Ellers klares det her.
    // ---------------------------------------------------------------
    function initDialogs() {
        var native = typeof HTMLButtonElement !== "undefined" && "commandForElement" in HTMLButtonElement.prototype;
        if (!native) {
            document.addEventListener("click", function (event) {
                var button = event.target.closest("button[commandfor][command]");
                if (!button) {
                    return;
                }

                var dialog = document.getElementById(button.getAttribute("commandfor"));
                if (!dialog || typeof dialog.showModal !== "function") {
                    return;
                }

                var command = button.getAttribute("command");
                if (command === "show-modal" && !dialog.open) {
                    dialog.showModal();
                } else if (command === "close" && dialog.open) {
                    dialog.close();
                }
            });
        }

        // En lukket dialog nulstilles, så begrundelse og bekræftelse ikke står der næste gang.
        document.querySelectorAll("dialog.dialog").forEach(function (dialog) {
            dialog.addEventListener("close", function () {
                var form = dialog.querySelector("form");
                if (form) {
                    form.reset();
                }
            });
        });
    }

    // ---------------------------------------------------------------
    // Dropdown-menuer (<details class="menu">): kun én åben ad gangen,
    // og de lukker ved klik udenfor og med Escape.
    // ---------------------------------------------------------------
    function initMenus() {
        var menus = Array.prototype.slice.call(document.querySelectorAll("details.menu"));
        if (menus.length === 0) {
            return;
        }

        menus.forEach(function (menu) {
            menu.addEventListener("toggle", function () {
                if (menu.open) {
                    menus.forEach(function (other) {
                        if (other !== menu) {
                            other.open = false;
                        }
                    });
                }
            });
        });

        document.addEventListener("click", function (event) {
            menus.forEach(function (menu) {
                if (menu.open && !menu.contains(event.target)) {
                    menu.open = false;
                }
            });
        });

        document.addEventListener("keydown", function (event) {
            if (event.key !== "Escape") {
                return;
            }
            menus.forEach(function (menu) {
                if (menu.open) {
                    menu.open = false;
                    var summary = menu.querySelector("summary");
                    if (summary) {
                        summary.focus();
                    }
                }
            });
        });
    }

    // Knappen "Udfyld URL'er ud fra projekttypen" på Registrér og Redigér service. Uden JavaScript sender knappen
    // formularen, og serveren udfylder felterne. Med JavaScript udfyldes de her, så de nøgler, der er skrevet, bliver stående.
    function initUrlTemplates() {
        document.querySelectorAll("[data-fill-urls]").forEach(function (button) {
            var form = button.form;
            var status = form ? form.querySelector("[data-fill-status]") : null;
            var templates;
            try {
                templates = JSON.parse(button.getAttribute("data-url-templates") || "{}");
            } catch (e) {
                return;
            }

            button.addEventListener("click", function (event) {
                var type = form.elements.namedItem("ProjectType");
                var baseUrl = form.elements.namedItem("BaseUrl");
                var paths = type ? templates[type.value] : null;
                var root = baseUrl ? baseUrl.value.trim().replace(/\/+$/, "") : "";
                if (!paths || !/^https?:\/\/[^\s\/]+/i.test(root)) {
                    // Serveren forklarer, hvad der mangler.
                    return;
                }

                event.preventDefault();
                var fields = {
                    KeyControllerUrl: paths.keyController,
                    RestUrl: paths.rest,
                    McpUrl: paths.mcp,
                    OpenApiUrl: paths.openApi
                };
                Object.keys(fields).forEach(function (name) {
                    var input = form.elements.namedItem(name);
                    if (input) {
                        input.value = fields[name] ? root + fields[name] : "";
                    }
                });
                if (status) {
                    status.textContent = "URL'erne er udfyldt. Kontrollér dem, og ret dem, hvis servicen bruger andre ruter.";
                }
            });
        });
    }

    ready(function () {
        initNavigation();
        initCopyButtons();
        initDialogs();
        initMenus();
        initUrlTemplates();
    });
})();
