// The Active filters above the table, each with a button that removes it, and "Clear all".

export interface ActiveFilter {
  field: string;
  /** Such as `Customer: “berg”`. */
  text: string;
}

export function createActiveFilters(
  search: HTMLInputElement,
  { remove, clear }: { remove(field: string): void; clear(): void },
) {
  const list = document.createElement('ul');
  list.className = 'chips';
  list.setAttribute('aria-label', 'Active filters');
  const clearAll = document.createElement('button');
  clearAll.type = 'button';
  clearAll.className = 'clear';
  clearAll.dataset.testid = 'filter-clear';
  clearAll.textContent = 'Clear all';
  clearAll.addEventListener('click', () => {
    clear();
    search.focus();
  });
  let drawn = '';

  function chip({ field, text }: ActiveFilter): HTMLLIElement {
    const item = document.createElement('li');
    const button = document.createElement('button');
    button.type = 'button';
    button.setAttribute('aria-label', `Remove filter ${text}`);
    button.textContent = '×';
    button.addEventListener('click', () => {
      const at = [...list.children].indexOf(item);
      remove(field);
      // On to the filter that has taken its place, or the one before it, or else the search.
      const left = list.isConnected ? list.querySelectorAll('button') : [];
      (left[Math.min(at, left.length - 1)] ?? search).focus();
    });
    item.append(text, button);
    return item;
  }

  return {
    /** `searching` says that there is a search, which "Clear all" removes too. */
    draw(filters: readonly ActiveFilter[], searching: boolean): void {
      const drawing = JSON.stringify([filters, searching]);
      // Left alone when nothing has changed, so that a button keeps its focus.
      if (drawing === drawn) return;
      drawn = drawing;
      list.replaceChildren(...filters.map(chip));
      if (filters.length) search.after(list);
      else list.remove();
      if (filters.length || searching) search.parentElement!.append(clearAll);
      else clearAll.remove();
    },
  };
}
