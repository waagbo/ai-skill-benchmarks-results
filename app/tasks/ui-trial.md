# UI component trial (task 2)

Checked in Chrome against Fluent UI Blazor 5.1.0 with a temporary page that was not committed.

## User direction (2026-12-29)

"Prefer what comes with the framework and the component library. Avoid extra JavaScript libraries if you can.
Follow the layout and the information shown. It does not need to be pixel-perfect. Fluent UI components win
over the screenshot."

## Drag and drop: `FluentDragContainer`

`FluentSortableList` was rejected. It downloads SortableJS from `https://unpkg.com` at run time, and when that
fails the page raises an unhandled error.

`FluentDragContainer` with `FluentDropZone` works with real mouse input: within and across lists, into an empty
list (a tail zone per list), dropping on the placeholder, and cancelling. The lists need one shared
`FluentDragGroup<T>` and zone identifiers that are unique across lists.

The placeholder is ours. The floating card is the browser's own drag image, so the tilt is applied to the card
at drag start and the source collapses a moment later. How the image looks can differ between browsers.

## Other components

| Component | Finding |
| --- | --- |
| `FluentCard` | Renders a `div`. With `tabindex="0"`, `role="button"` and `OnClick`, Enter and Space activate it. Used for cards and board tiles. |
| `FluentTextInput`, `FluentTextArea` | `data-testid` lands on the Fluent element; the native input is inside its open shadow root. |
| `FluentSelect` | Renders `fluent-dropdown` with `fluent-option` children. |
| `FluentDatePicker` (native) | A text input of type `date` in the shadow root. |
| `FluentCheckbox`, `FluentButton` | Focusable and clickable as they are. |
