// Fills the documentation's live examples, and marks in the navigation which section is on screen.
import { columns, nested } from './columns.js';
import { fetchOrders } from './source.js';

const orders = /** @type {HTMLElementTagNameMap['data-table']} */ (document.querySelector('#live-orders'));
orders.columns = columns;
orders.nested = nested;
const load = async () => {
  orders.error = false;
  try {
    orders.rows = await fetchOrders();
  } catch {
    orders.error = true;
  }
};
orders.addEventListener('retry', load);
void load();

// Each other example is what its code block shows, put into the page as it stands. Copied, each is a page of its own.
for (const code of /** @type {NodeListOf<HTMLElement>} */ (document.querySelectorAll('code[data-example]'))) {
  const place = /** @type {Element} */ (document.querySelector(`[data-result=${code.dataset.example}]`));
  const sample = document.createElement('template');
  sample.innerHTML = /** @type {string} */ (code.textContent);
  for (const node of sample.content.children) {
    // This page has the component already.
    if (node.matches('script[src]')) continue;
    // A script that comes out of a template does not run, so it is made anew.
    const script = node instanceof HTMLScriptElement && { type: node.type, textContent: node.textContent };
    place.append(script ? Object.assign(document.createElement('script'), script) : document.importNode(node, true));
  }
}

const links = /** @type {NodeListOf<HTMLAnchorElement>} */ (document.querySelectorAll('nav a[href^="#"]'));

/** The current section is the last one that has reached the upper part of the window. */
function mark() {
  let current = links[0];
  for (const link of links) {
    const section = /** @type {Element} */ (document.querySelector(link.hash));
    if (section.getBoundingClientRect().top < innerHeight / 3) current = link;
  }
  for (const link of links) {
    if (link === current) link.setAttribute('aria-current', 'location');
    else link.removeAttribute('aria-current');
  }
}
addEventListener('scroll', mark, { passive: true });
mark();
