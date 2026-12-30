window.taskBoard = {
    focusCard(id) {
        document.querySelector(`[data-card-id="${id}"] [data-testid="card"]`)?.focus();
    },
};

// Alt with an arrow moves a card. Stop the browser from also going back or scrolling.
document.addEventListener("keydown", event => {
    if (event.altKey && event.key.startsWith("Arrow") && event.target.closest?.(".card-wrap")) {
        event.preventDefault();
    }
}, true);

// Firefox starts a drag only when it carries data.
document.addEventListener("dragstart", event => event.dataTransfer?.setData("text/plain", ""), true);

// The dialog element keeps Escape to itself, so Blazor never hears it. Press the dialog's own
// way out instead, which asks about unsaved input. An open drop-down closes first.
window.addEventListener("keydown", event => {
    const dialog = event.key === "Escape" && event.target.closest?.("fluent-dialog");
    if (dialog && !event.target.closest("fluent-dropdown")) {
        event.preventDefault();
        dialog.querySelector("[data-escape]")?.click();
    }
}, true);
