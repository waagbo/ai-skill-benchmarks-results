// The little that Blazor cannot do by itself.
window.taskBoard = {
    // Both wait for the next frame. Enter in a field can ask for the focus to go to a button, and the same
    // key press would then press that button.
    focus: (id) => requestAnimationFrame(() => document.getElementById(id)?.focus()),
    // A Fluent UI field hands "disabled" on to its inner input a frame late, and a field in a dialog that is not
    // open yet cannot take the focus. So the focus waits for the next frame.
    focusWhenReady: (element) => requestAnimationFrame(() => element?.focus()),
};

// Esc must not close the dialog while it is saving, nor when it only closes a form or a dropdown inside the dialog.
document.addEventListener("keydown", (event) => {
    if (event.key !== "Escape") {
        return;
    }
    const openDropdown = event.target.closest?.("fluent-dropdown")?.querySelector("fluent-listbox:popover-open");
    if (openDropdown || event.target.closest?.("[data-esc]") || document.querySelector("[data-busy]")) {
        event.preventDefault();
    }
}, true);

// Firefox only starts a drag that carries data.
document.addEventListener("dragstart", (event) => {
    event.dataTransfer?.setData("text/plain", "");
});
