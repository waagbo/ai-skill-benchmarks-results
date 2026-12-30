// The live examples of the documentation.
import { columns, fetchAllOrders, fetchOrdersPage, nested } from '/demo/orders.js';

const example = id => document.getElementById(id);

// All orders in the browser.
const live = example('live');
live.columns = columns;
live.nested = nested;
const load = async () => {
  live.error = false;
  live.loading = true;
  try {
    live.rows = await fetchAllOrders();
  } catch {
    live.error = true;
  }
  live.loading = false;
};
live.addEventListener('retry', load);
load();

// One column of every type.
const taskColumns = [
  { field: 'task', header: 'Task' },
  {
    field: 'state',
    header: 'State',
    type: 'status',
    options: [
      { value: 'todo', label: 'To do', color: '#8a94a6' },
      { value: 'doing', label: 'In progress', color: '#2b7de9' },
      { value: 'done', label: 'Done', color: '#1a9e5c' },
    ],
  },
  { field: 'due', header: 'Due', type: 'date' },
  { field: 'hours', header: 'Hours', type: 'number', decimals: 1 },
  { field: 'note', header: 'Note', sortable: false, filterable: false },
];
const tasks = [
  { id: 1, task: 'Draft the plan', state: 'done', due: '2026-03-02', hours: 6, note: 'Sent to everyone' },
  { id: 2, task: 'Order materials', state: 'doing', due: '2026-03-20', hours: 2.5, note: null },
  { id: 3, task: 'Book the room', state: 'todo', due: null, hours: null, note: 'Ask reception' },
  { id: 4, task: 'Écrire le résumé', state: 'todo', due: '2026-04-01', hours: 3, note: 'In French' },
];
for (const id of ['columns-example', 'theme-example']) {
  example(id).columns = taskColumns;
  example(id).rows = tasks;
}

// Two levels below the main table.
const projects = example('nested-example');
projects.columns = [
  { field: 'id', header: 'Project' },
  { field: 'name', header: 'Name' },
];
projects.nested = {
  field: 'tasks',
  label: 'Tasks',
  columns: [
    { field: 'id', header: 'Task' },
    { field: 'title', header: 'Title' },
  ],
  nested: {
    field: 'steps',
    label: 'Steps',
    columns: [
      { field: 'id', header: 'Step' },
      { field: 'title', header: 'Title' },
    ],
  },
};
projects.rows = [
  {
    id: 'P-1',
    name: 'New website',
    tasks: [
      { id: 'T-1', title: 'Design', steps: [{ id: 'S-1', title: 'Sketch' }, { id: 'S-2', title: 'Review' }] },
      { id: 'T-2', title: 'Content', steps: [] },
    ],
  },
  { id: 'P-2', name: 'Office move', tasks: [] },
];

// Pages from the demo server, which can be made slow or unreachable.
const server = example('server-example');
server.columns = columns;
server.nested = nested;
server.dataSource = async request => {
  if (example('slow').checked) await new Promise(resolve => setTimeout(resolve, 2000));
  if (example('broken').checked) throw new TypeError('The server cannot be reached (simulated).');
  return fetchOrdersPage(request);
};
example('reload').addEventListener('click', () => server.reload());

// Marks the section being read.
const links = [...document.querySelectorAll('nav a[href^="#"]')];
const sections = links.map(link => document.querySelector(link.getAttribute('href')));
let scheduled = false;
const mark = () => {
  scheduled = false;
  const atEnd = window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2;
  let current = 0;
  sections.forEach((section, index) => {
    if (section.getBoundingClientRect().top <= window.innerHeight / 3) current = index;
  });
  if (atEnd) current = sections.length - 1;
  links.forEach((link, index) => {
    if (index === current) link.setAttribute('aria-current', 'true');
    else link.removeAttribute('aria-current');
  });
};
window.addEventListener('scroll', () => {
  if (!scheduled) requestAnimationFrame(mark);
  scheduled = true;
});
mark();
