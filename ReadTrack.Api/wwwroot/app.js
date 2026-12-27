import * as api from './api.js';

const $ = (selector, root = document) => root.querySelector(selector);
const $$ = (selector, root = document) => [...root.querySelectorAll(selector)];
const search = $('#search');
const sort = $('#sort');
const items = $('#items');
const menu = $('#menu');
const filters = $('#filter-dialog');
const details = $('#details');
const bookForm = $('#book-form');
const authorForm = $('#author-form');
const confirmDelete = $('#confirm');
const collator = new Intl.Collator('pt-BR', { sensitivity: 'base', numeric: true });
const format = new Intl.NumberFormat('pt-BR');
const quantity = (n, singular, plural) => format.format(n) + ' ' + (n === 1 ? singular : plural);
const normalize = text => text.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().trim();
const routes = { biblioteca: 'Minha biblioteca', autores: 'Autores', favoritos: 'Favoritos' };
const artwork = new Map([
  ['1984', ['1984', 'rose']],
  ['a revolucao dos bichos', ['farm', 'amber']],
  ['o senhor dos aneis', ['ring', 'mint']]
]);

function preference(key, fallback) {
  try { return JSON.parse(localStorage.getItem('readtrack.' + key)) ?? fallback; }
  catch { return fallback; }
}

function store(key, value) {
  try { localStorage.setItem('readtrack.' + key, JSON.stringify(value)); }
  catch { notify('Preferência válida apenas nesta sessão.'); }
}

let toastTimer;
function notify(message) {
  clearTimeout(toastTimer);
  $('#toast').textContent = message;
  toastTimer = setTimeout(() => { $('#toast').textContent = ''; }, 3500);
}

let books = [];
let authors = [];
let byAuthor = new Map();
let page;
let genres = [];
let filter = {};
let limit = 24;
let view = preference('view', 'grid') === 'list' ? 'list' : 'grid';
let dark = preference('dark', false);
const savedIds = preference('favorites', []);
const favorites = new Set(Array.isArray(savedIds) ? savedIds : []);
const isAuthors = () => page === 'autores';
const isFavorites = () => page === 'favoritos';
const authorName = book => byAuthor.get(book.authorId)?.name ?? 'Autor indisponível';

function theme() {
  document.documentElement.classList.toggle('dark', dark);
  const label = dark ? 'Ativar tema claro' : 'Ativar tema escuro';
  $('#theme').setAttribute('aria-label', label);
  $('#theme').title = label;
  $('#theme use').setAttribute('href', '/art/icons.svg#' + (dark ? 'sun' : 'moon'));
}

$('#theme').onclick = () => {
  dark = !dark;
  theme();
  store('dark', dark);
};

function setView(mode) {
  view = mode;
  items.className = mode;
  for (const id of ['grid', 'list']) $('#' + id).setAttribute('aria-pressed', mode === id);
}

for (const mode of ['grid', 'list']) {
  $('#' + mode).onclick = () => { setView(mode); store('view', mode); };
}

function options(select, values, current) {
  select.replaceChildren(...values.map(([key, label]) => new Option(label, key)));
  if (current) select.value = current;
}

function navigate() {
  const hash = location.hash.slice(1);
  if (hash === 'catalogo' && page) return;
  page = Object.hasOwn(routes, hash) ? hash : 'biblioteca';
  for (const dialog of $$('dialog[open]')) dialog.close();
  menu.hidePopover();
  for (const link of $$('nav a')) {
    if (link.hash === '#' + page) link.setAttribute('aria-current', 'page');
    else link.removeAttribute('aria-current');
  }
  document.title = routes[page] + ' · ReadTrack';
  $('#title').textContent = routes[page];
  $('#new span').textContent = isAuthors() ? 'Novo autor' : 'Novo livro';
  search.placeholder = isAuthors() ? 'Buscar por autor ou gênero...' : 'Buscar por título ou autor...';
  search.setAttribute('aria-label', search.placeholder.slice(0, -3));
  options(sort, isAuthors()
    ? [['asc', 'Nome (A–Z)'], ['desc', 'Nome (Z–A)'], ['books', 'Mais livros']]
    : [['asc', 'Título (A–Z)'], ['desc', 'Título (Z–A)'], ['author', 'Autor (A–Z)'],
       ['long', 'Mais páginas'], ['short', 'Menos páginas']]);
  clear();
  window.scrollTo(0, 0);
}

let ready = false;
async function load() {
  ready = false;
  $('#new').disabled = true;
  $('#filters').disabled = true;
  items.replaceChildren();
  $('#load-more').hidden = true;
  state('Carregando biblioteca…');
  try {
    [authors, books] = await Promise.all([api.list('authors'), api.list('books')]);
  } catch (error) {
    state('Não foi possível abrir o catálogo', error.message, 'Tentar novamente', load);
    return;
  }
  byAuthor = new Map(authors.map(author => [author.id, { ...author, works: [] }]));
  for (const book of books) byAuthor.get(book.authorId)?.works.push(book);
  genres = [...new Set([...books.map(b => b.genre), ...authors.map(a => a.mainGenre)])].sort(collator.compare);
  options($('#genres'), genres.map(value => [value, value]));
  ready = true;
  $('#new').disabled = false;
  $('#filters').disabled = false;
  render();
}

function state(title, message = '', action, callback) {
  $('#state').hidden = false;
  $('#state h2').textContent = title;
  $('#state p').textContent = message;
  const button = $('#state button');
  button.hidden = !action;
  button.textContent = action ?? '';
  button.onclick = callback ?? null;
}

function decorate(root, item) {
  const cover = $('.cover', root);
  const stage = $('.stage', root);
  const name = item.title ?? item.name;
  const seed = [...name].reduce((n, letter) => n + letter.codePointAt(0), 0);
  const [image, color] = (item.title && artwork.get(normalize(name))) ??
    [null, ['purple', 'mint', 'amber', 'rose', 'blue'][seed % 5]];
  stage.className = 'stage ' + color + (item.title ? '' : ' portrait');
  cover.replaceChildren();
  if (image) {
    const img = new Image();
    img.alt = '';
    img.src = '/art/' + image + '.svg';
    cover.append(img);
  } else if (item.title) {
    const title = document.createElement('b');
    title.textContent = name;
    const author = document.createElement('span');
    author.textContent = authorName(item);
    cover.append(title, author);
  } else {
    cover.textContent = name.split(/\s+/).slice(0, 2).map(word => word[0]).join('').toUpperCase();
  }
}

function favoriteButton(button, book) {
  const saved = favorites.has(book.id);
  button.setAttribute('aria-pressed', saved);
  button.setAttribute('aria-label', 'Favorito · ' + book.title);
  button.title = saved ? 'Remover dos favoritos' : 'Adicionar aos favoritos';
  button.onclick = () => {
    if (saved) favorites.delete(book.id);
    else favorites.add(book.id);
    store('favorites', [...favorites]);
    if (isFavorites()) {
      render();
      ($('.favorite', items) ?? $('#search')).focus({ preventScroll: true });
    } else favoriteButton(button, book);
  };
}

function card(item) {
  const article = $('#card').content.firstElementChild.cloneNode(true);
  const name = item.title ?? item.name;
  const author = !item.title;
  decorate(article, item);
  $('.open', article).textContent = name;
  $('.open', article).onclick = () => showDetails(item);
  $('.subtitle', article).textContent = author ? item.writingStyle || 'Autor' : authorName(item);
  $('.genre', article).textContent = item.genre ?? item.mainGenre;
  $('.length span', article).textContent = author
    ? quantity(item.works.length, 'livro', 'livros') : quantity(item.pageCount, 'página', 'páginas');
  if (author) $('.favorite', article).remove();
  else favoriteButton($('.favorite', article), item);
  const more = $('.more', article);
  more.setAttribute('aria-label', 'Opções de ' + name);
  more.onclick = () => {
    const box = more.getBoundingClientRect();
    menu.showPopover({ source: more });
    more.setAttribute('aria-expanded', 'true');
    menu.ontoggle = event => {
      if (event.newState === 'closed') more.setAttribute('aria-expanded', 'false');
    };
    menu.style.left = Math.max(8, box.right - menu.offsetWidth) + 'px';
    menu.style.top = (box.bottom + menu.offsetHeight + 8 > innerHeight
      ? box.top - menu.offsetHeight : box.bottom) + 'px';
    $('#edit').onclick = () => { menu.hidePopover(); edit(item); };
    $('#remove').onclick = () => { menu.hidePopover(); askDelete(item); };
    $('#edit').focus({ preventScroll: true });
  };
  return article;
}

function compare(a, b) {
  const alpha = collator.compare(a.name ?? a.title, b.name ?? b.title);
  switch (sort.value) {
    case 'desc': return -alpha;
    case 'author': return collator.compare(authorName(a), authorName(b)) || alpha;
    case 'long': return b.pageCount - a.pageCount || alpha;
    case 'short': return a.pageCount - b.pageCount || alpha;
    case 'books': return b.works.length - a.works.length || alpha;
    default: return alpha;
  }
}

function render() {
  if (!ready) return;
  const collection = isFavorites() ? books.filter(book => favorites.has(book.id)) : books;
  const people = isFavorites() ? new Set(collection.map(b => b.authorId)).size : authors.length;
  $('#books').textContent = quantity(collection.length, 'livro', 'livros');
  $('#authors').textContent = quantity(people, 'autor', 'autores');
  $('#pages').textContent = quantity(collection.reduce((sum, b) => sum + b.pageCount, 0), 'página', 'páginas');

  const query = normalize(search.value);
  const results = (isAuthors() ? [...byAuthor.values()] : collection).filter(item => {
    const text = item.title ? item.title + ' ' + authorName(item) : item.name + ' ' + item.mainGenre;
    return normalize(text).includes(query)
      && (!filter.genre || filter.genre === (item.genre ?? item.mainGenre))
      && (!filter.authorId || filter.authorId === item.authorId);
  }).sort(compare);
  const applied = [filter.genre, byAuthor.get(filter.authorId)?.name].filter(Boolean);
  $('.applied').hidden = !applied.length;
  $('.applied span').textContent = applied.join(' · ');
  $('#filters').classList.toggle('active', !!applied.length);
  $('.sort span').textContent = sort.selectedOptions[0].text;
  $('#count').textContent = quantity(results.length, 'resultado', 'resultados');
  items.replaceChildren(...results.slice(0, limit).map(card));
  $('#load-more').hidden = results.length <= limit;
  $('#state').hidden = true;
  if (results.length) return;
  if (query || applied.length)
    state('Nenhum resultado', 'Tente outro termo ou remova os filtros.', 'Limpar busca e filtros', clear);
  else if (isFavorites())
    state('Nenhum favorito ainda', 'Use o coração na capa de um livro para salvá-lo aqui.', 'Explorar biblioteca', () => { location.hash = 'biblioteca'; });
  else if (isAuthors()) state('Nenhum autor cadastrado', 'Cadastre um autor para começar.', 'Novo autor', () => edit());
  else state('Sua biblioteca está vazia', 'Adicione seu primeiro livro ao acervo.', 'Novo livro', () => edit());
}

function clear() {
  search.value = '';
  filter = {};
  limit = 24;
  render();
}

search.oninput = sort.onchange = () => { limit = 24; render(); };
$('#clear').onclick = clear;
$('#load-more').onclick = () => {
  const previous = limit;
  limit += 24;
  render();
  $('.open', items.children[previous]).focus();
};
$('#filters').onclick = () => {
  const list = [...new Set(isAuthors() ? authors.map(a => a.mainGenre) : books.map(b => b.genre))];
  options($('[name=genre]', filters), [['', 'Todos os gêneros'], ...list.sort(collator.compare).map(g => [g, g])], filter.genre);
  const author = $('[name=authorId]', filters);
  author.parentElement.hidden = isAuthors();
  options(author, [['', 'Todos os autores'], ...authors.map(a => [a.id, a.name])], filter.authorId);
  filters.showModal();
};
$('.reset', filters).onclick = () => { filter = {}; filters.close(); render(); };
$('form', filters).onsubmit = event => {
  event.preventDefault();
  filter = Object.fromEntries(new FormData(event.target));
  filters.close();
  limit = 24;
  render();
};

function showDetails(item) {
  const book = !!item.title;
  decorate(details, item);
  $('#details-title').textContent = item.title ?? item.name;
  $('.subtitle', details).textContent = book ? authorName(item) : item.mainGenre;
  const fields = book ? [['Gênero', item.genre], ['Páginas', format.format(item.pageCount)]]
    : [['Estilo de escrita', item.writingStyle || 'Não informado'], ['Livros', item.works.map(b => b.title).join(', ') || 'Nenhum']];
  const list = $('dl', details);
  list.replaceChildren();
  for (const [key, value] of fields) {
    const label = document.createElement('dt');
    const text = document.createElement('dd');
    label.textContent = key;
    text.textContent = value;
    list.append(label, text);
  }
  $('.edit', details).onclick = () => { details.close(); edit(item); };
  $('.delete', details).onclick = () => { details.close(); askDelete(item); };
  details.showModal();
}

function fillAuthors(id) {
  options($('[name=authorId]', bookForm), [['', 'Selecione um autor'], ...authors.map(a => [a.id, a.name])], id);
}

function submit(dialog, action) {
  const form = $('form', dialog);
  const error = $('.error', form);
  error.textContent = '';
  form.onsubmit = async event => {
    event.preventDefault();
    const data = Object.fromEntries(new FormData(form));
    for (const name of Object.keys(data)) {
      data[name] = data[name].trim();
      if (!data[name] && form.elements[name].required) {
        error.textContent = 'Preencha os campos obrigatórios.';
        form.elements[name].focus();
        return;
      }
    }
    const controls = $$('button, input, select, textarea', form);
    controls.forEach(control => { control.disabled = true; });
    dialog.oncancel = e => e.preventDefault();
    try {
      await action(data);
    } catch (exception) {
      error.textContent = exception.message;
    } finally {
      controls.forEach(control => { control.disabled = false; });
      dialog.oncancel = null;
    }
  };
  dialog.showModal();
}

function edit(item = {}, nested = false) {
  const author = nested || isAuthors();
  const dialog = author ? authorForm : bookForm;
  const form = $('form', dialog);
  form.reset();
  if (!author) fillAuthors(item.authorId);
  $('h2', dialog).textContent = (item.id ? 'Editar ' : 'Novo ') + (author ? 'autor' : 'livro');
  for (const field of $$('[name]', form)) field.value = item[field.name] ?? '';
  submit(dialog, async data => {
    if (!author) data.pageCount = Number(data.pageCount);
    const created = await api.save(author ? 'authors' : 'books', item.id, data);
    if (!item.id && isFavorites() && !author) {
      favorites.add(created.id);
      store('favorites', [...favorites]);
    }
    dialog.close();
    if (!nested) clear();
    await load();
    if (nested) {
      if (!byAuthor.has(created.id)) authors.push(created);
      fillAuthors(created.id);
    } else notify(item.id ? 'Alterações salvas.' : author ? 'Autor cadastrado.' : 'Livro cadastrado.');
  });
}

function askDelete(item) {
  const blocked = item.works?.length > 0;
  $('.warning', confirmDelete).textContent = blocked
    ? 'Antes de excluir ' + item.name + ', transfira ou remova os livros deste autor.'
    : 'Excluir “' + (item.name ?? item.title) + '” do catálogo? Essa ação não pode ser desfeita.';
  $('.destructive', confirmDelete).hidden = blocked;
  $('.close', confirmDelete).textContent = blocked ? 'Entendi' : 'Cancelar';
  submit(confirmDelete, async () => {
    if (blocked) return;
    await api.remove(item.title ? 'books' : 'authors', item.id);
    if (favorites.delete(item.id)) store('favorites', [...favorites]);
    confirmDelete.close();
    clear();
    await load();
    notify(item.title ? 'Livro excluído.' : 'Autor excluído.');
  });
}

$('#new').onclick = () => edit();
$('#add-author').onclick = () => edit({}, true);
for (const button of $$('.close')) button.onclick = () => button.closest('dialog').close();
window.addEventListener('scroll', () => menu.hidePopover(), { passive: true });
window.addEventListener('resize', () => menu.hidePopover());
window.addEventListener('hashchange', navigate);
theme();
setView(view);
navigate();
load();
