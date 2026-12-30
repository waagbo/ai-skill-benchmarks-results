# 10: Light, dark and format language

Part of the [Data table spec](../spec.md).

**What to build:** The table follows the operating system's light or dark setting, and an application can choose one itself and set the **Format language** for numbers and dates.

**Blocked by:** 01

**Status:** resolved

- [x] Without `theme`, the table follows the operating system. `theme` set to `light` or `dark` overrides it.
- [x] The dark colours are designed here. Text, status dots and focus outlines are readable in both themes.
- [x] An application can change the colours with CSS custom properties.
- [x] `locale` changes how numbers and dates are written wherever they appear. The table's own texts stay in English, and no sort order changes.
- [x] Without `locale`, numbers and dates look as in the images.
- [x] `theme` and `locale` are also a React prop and a Blazor parameter.
- [x] The demo pages follow light and dark too.

## Comments

- `theme` and `locale` are properties and attributes of the element. The colours are `light-dark()` pairs in `styles.ts`.
- `locale` covers cells, page info and page sizes. Filters, Active filters and announcements must use it when they are built.
- The light orange dot is a shade darker (`#d9730f`), to reach 3:1 contrast on white.
- The React prop and the Blazor parameter were checked in the browser with a temporary change to the demos. No kept test covers them.
