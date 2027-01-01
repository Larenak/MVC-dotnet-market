const filterButton = document.querySelector("[data-filter]");
filterButton?.addEventListener("click", () => {
    const filters = document.getElementById("filters");
    filters.hidden = !filters.hidden;
    filterButton.setAttribute("aria-expanded", String(!filters.hidden));
});

document.querySelector("[data-sort]")?.addEventListener("change", event => event.target.form.requestSubmit());

document.addEventListener("submit", event => {
    const form = event.target;
    if (form.dataset.busy || (form.dataset.confirm && !window.confirm(form.dataset.confirm))) {
        event.preventDefault();
        return;
    }

    form.dataset.busy = "true";
    form.setAttribute("aria-busy", "true");
    if (form.closest(".products") || form.closest(".stepper")) {
        sessionStorage.setItem("scroll", JSON.stringify([location.href, window.scrollY]));
    }
});

window.addEventListener("pageshow", () => {
    document.querySelectorAll("[data-busy]").forEach(form => {
        delete form.dataset.busy;
        form.removeAttribute("aria-busy");
    });
    const [url, y] = JSON.parse(sessionStorage.getItem("scroll") || "[]");
    sessionStorage.removeItem("scroll");
    if (url === location.href) {
        window.scrollTo(0, y);
    }
});

const stages = document.querySelector(".timeline");
if (stages && ["Собирается", "В пути"].includes(stages.dataset.status)) {
    const deadline = stages.dataset.status === "Собирается" ? stages.dataset.dispatch : stages.dataset.arrival;
    const delay = Date.parse(deadline) - Date.now();
    window.setTimeout(() => {
        if (!document.querySelector("details[open]") && !document.activeElement.matches("input,textarea,select")) {
            location.reload();
        }
    }, Math.min(2147483647, Math.max(delay + 1000, 10000)));
}
