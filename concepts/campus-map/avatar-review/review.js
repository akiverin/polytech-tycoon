(() => {
  'use strict';
  const { groups, people } = window.polytechAvatarCatalog;
  const key = 'polytech.avatar-review.v1';
  const get = id => document.getElementById(id);
  const modes = { walk: 'Ходьба', idle: 'Ожидание', sit: 'Сидя', eat: 'Обед', signature: 'С предметом' };
  const directions = { front: 'Спереди', left: 'Слева', back: 'Сзади', right: 'Справа' };
  const rows = { walk: {front: 0, left: 1, back: 2, right: 3}, idle: {front: 4},
    sit: {front: 5, left: 6, back: 7, right: 6}, eat: {front: 8, left: 9, back: 10, right: 9}, signature: {front: 11} };
  const cadence = {walk: 115, idle: 260, sit: 300, eat: 210, signature: 240};
  let mode = 'walk';
  let view = 'front';
  let paused = matchMedia('(prefers-reduced-motion: reduce)').matches;
  let frame = 0;
  let lastFrameTime = 0;
  let draft = {};
  try { draft = JSON.parse(localStorage.getItem(key)) || {}; } catch (_) { /* storage can be disabled */ }
  const votes = draft.reactions || {};
  const comment = get('comment');
  comment.value = draft.comment || '';
  const cards = new Map();
  const previews = [];
  let pending = false;

  function option(label, value) { return new Option(label, value); }
  function button(label) {
    const el = document.createElement('button'); el.type = 'button'; el.textContent = label; return el;
  }
  const groupSelect = get('groups');
  groupSelect.add(option('Все группы', 'all'));
  groups.forEach((name, i) => groupSelect.add(option(name, i)));
  function canvasFor(person, hero = false) {
    const canvas = document.createElement('canvas');
    canvas.width = 36; canvas.height = 52;
    if (!hero) { canvas.role = 'img'; canvas.setAttribute('aria-label', 'Анимация персонажа '+person.name); }
    const ctx = canvas.getContext('2d');
    ctx.imageSmoothingEnabled = false;
    const sheet = new Image();
    const preview = { canvas, ctx, sheet, hero };
    sheet.onload = () => draw(preview);
    sheet.src = `sprites/${person.id}.png`;
    previews.push(preview);
    return canvas;
  }
  for (const index of [0, 7, 12, 17]) document.querySelector('.lineup').append(canvasFor(people[index], true));
  const gallery = get('gallery');
  groups.forEach((name, group) => {
    const section = document.createElement('section'); section.className = 'collection';
    const heading = document.createElement('h2'); heading.textContent = name;
    const grid = document.createElement('div'); grid.className = 'grid';
    for (const person of people.filter(person => person.group === group)) {
      const card = document.createElement('article'); card.className = 'card';
      card.style.setProperty('--accent', person.accent);
      const preview = document.createElement('div'); preview.className = 'preview';
      const code = document.createElement('span'); code.textContent = person.id.toUpperCase();
      preview.append(canvasFor(person), code);
      const title = document.createElement('h3'); title.textContent = person.name;
      const note = document.createElement('p'); note.textContent = person.description;
      const vote = document.createElement('div'); vote.className = 'vote';
      for (const [reaction, label] of [['like','Одобрить'], ['dislike','Отклонить']]) {
        const control = button(label);
        control.dataset.reaction = reaction;
        control.setAttribute('aria-label', `${label}: ${person.name}`);
        control.addEventListener('click', () => {
          if (votes[person.id] === reaction) delete votes[person.id];
          else votes[person.id] = reaction;
          remember(); refresh();
        });
        vote.append(control);
      }
      card.append(preview, title, note, vote);
      grid.append(card); cards.set(person.id, { card, person, vote });
    }
    section.append(heading, grid); gallery.append(section);
  });
  const empty = document.createElement('p');
  empty.className = 'empty'; empty.textContent = 'По этому фильтру пока никого нет.';
  gallery.append(empty);
  function snapshot() { return { board: 'Polytech Tycoon · Лица кампуса', reactions: {...votes}, comment: comment.value.trim() }; }
  function remember() {
    try { localStorage.setItem(key, JSON.stringify(snapshot())); } catch (_) { /* download is still available */ }
    get('status').textContent = 'Изменения в черновике. Сохраните отбор, когда закончите.';
  }
  function refresh() {
    const filter = get('filter').value;
    let good = 0, bad = 0, shown = 0;
    for (const [id, {card, person, vote}] of cards) {
      const choice = votes[id];
      if (choice === 'like') good++;
      if (choice === 'dislike') bad++;
      card.dataset.vote = choice || '';
      card.hidden = (groupSelect.value !== 'all' && +groupSelect.value !== person.group) ||
        (filter !== 'all' && (choice || 'unmarked') !== filter);
      if (!card.hidden) shown++;
      for (const control of vote.children) control.setAttribute('aria-pressed', String(control.dataset.reaction === choice));
    }
    for (const section of gallery.querySelectorAll('.collection')) section.hidden = !section.querySelector('.card:not([hidden])');
    empty.hidden = shown > 0;
    get('counter').textContent = `Одобрено ${good} · отклонено ${bad} · без оценки ${people.length-good-bad}`;
    drawAll();
  }
  function draw({canvas, ctx, sheet, hero}) {
    if (!sheet.complete || !sheet.naturalWidth || canvas.closest('[hidden]')) return;
    const active = hero ? 'idle' : mode;
    const direction = hero ? 'front' : view;
    const flip = direction === 'right' && (mode === 'sit' || mode === 'eat');
    const row = rows[active][direction];
    ctx.setTransform(1,0,0,1,0,0); ctx.clearRect(0,0,36,52);
    if (flip) ctx.setTransform(-1,0,0,1,36,0);
    ctx.drawImage(sheet, (hero ? Math.floor(frame/2) : frame%4)*36,row*52,36,52,0,0,36,52);
  }
  function drawAll() { for (const preview of previews) draw(preview); }
  function tick(now) {
    if (!paused && now-lastFrameTime >= cadence[mode]) {
      frame=(frame+1)%8; lastFrameTime=now; drawAll();
    }
    requestAnimationFrame(tick);
  }
  function showControls() {
    for (const b of get('poses').children) b.setAttribute('aria-pressed', String(b.dataset.value === mode));
    for (const b of get('views').children) {
      b.hidden = rows[mode][b.dataset.value] === undefined;
      b.setAttribute('aria-pressed',String(b.dataset.value === view));
    }
  }
  for (const [id, label] of Object.entries(modes)) {
    const b = button(label); b.dataset.value=id;
    b.addEventListener('click', () => { mode=id; if (rows[mode][view] === undefined) view='front'; frame=0; showControls(); drawAll(); });
    get('poses').append(b);
  }
  for (const [id, label] of Object.entries(directions)) {
    const b=button(label); b.dataset.value=id;
    b.addEventListener('click', () => { view=id; showControls(); drawAll(); });
    get('views').append(b);
  }
  const pause = get('pause');
  function showPause() { pause.setAttribute('aria-pressed',String(paused)); pause.textContent=paused?'Продолжить':'Пауза'; }
  pause.addEventListener('click', () => { paused=!paused; showPause(); });
  groupSelect.addEventListener('change', refresh);
  get('filter').addEventListener('change', refresh);
  comment.addEventListener('input', remember);

  function download() {
    const url=URL.createObjectURL(new Blob([JSON.stringify(snapshot(),null,2)+'\n'],{type:'application/json'}));
    const link=document.createElement('a'); link.href=url; link.download='polytech-avatar-review.json'; link.click();
    setTimeout(() => URL.revokeObjectURL(url), 30000);
  }
  get('download').addEventListener('click', download);
  const save = get('save');
  save.addEventListener('click', async () => {
    if(pending)return;
    const data=snapshot();
    if(!Object.keys(data.reactions).length && !data.comment){get('status').textContent='Отметьте хотя бы одного персонажа или оставьте комментарий.';return;}
    pending=true; save.disabled=true;
    try {
      const response=await fetch('./feedback', {method:'POST', headers:{'Content-Type':'application/json'}, body:JSON.stringify(data)});
      if(!response.ok) throw new Error('feedback unavailable');
      get('status').textContent=JSON.stringify(data)===JSON.stringify(snapshot())?'Отбор сохранён.':'Предыдущий отбор сохранён. В черновике есть новые изменения.';
    } catch (_) {
      get('status').textContent='Сервер не получил отбор. Скачайте JSON, чтобы передать его в чат.';
    } finally {pending=false; save.disabled=false;}
  });
  showControls(); showPause(); refresh(); requestAnimationFrame(tick);
})();
