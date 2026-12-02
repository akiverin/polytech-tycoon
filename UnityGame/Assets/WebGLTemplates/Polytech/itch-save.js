// Unity uses the MD5 of the unversioned page directory for its WebGL PlayerPrefs path.
function unitySaveHash(directory) {
  const input = new TextEncoder().encode(directory);
  const bytes = new Uint8Array(64 * Math.ceil((input.length + 9) / 64));
  bytes.set(input);
  bytes[input.length] = 128;
  const block = new DataView(bytes.buffer);
  block.setUint32(bytes.length - 8, input.length * 8, true);
  const state = [0x67452301, 0xefcdab89, 0x98badcfe, 0x10325476];
  const shifts = [[7,12,17,22], [5,9,14,20], [4,11,16,23], [6,10,15,21]];
  for (let offset = 0; offset < bytes.length; offset += 64) {
    let [a,b,c,d] = state;
    for (let i = 0; i < 64; i++) {
      const round = i >> 4;
      const functions = [(b & c) | (~b & d), (d & b) | (~d & c), b ^ c ^ d, c ^ (b | ~d)];
      const words = [i, 5*i+1, 3*i+5, 7*i];
      const word = block.getUint32(offset + 4*(words[round] % 16), true);
      const sum = (a + functions[round] + word + Math.floor(Math.abs(Math.sin(i+1)) * 0x100000000)) | 0;
      const shift = shifts[round][i % 4];
      [a,b,c,d] = [d, (b + ((sum << shift) | (sum >>> (32-shift)))) | 0, b, c];
    }
    [a,b,c,d].forEach((value,i) => { state[i] = (state[i] + value) | 0; });
  }
  const digest = new DataView(new ArrayBuffer(16));
  state.forEach((value,i) => digest.setUint32(i*4,value,true));
  return Array.from(new Uint8Array(digest.buffer), byte => byte.toString(16).padStart(2,'0')).join('');
}

async function prepareItchSave() {
  if (location.hostname !== 'html-classic.itch.zone' || !/^\/html\/\d+\//.test(location.pathname)) return;
  const stable = '/idbfs/polytech-tycoon-5500960';
  const firstRelease = '/idbfs/' + unitySaveHash('https://html-classic.itch.zone/html/21025372');
  const active = '/idbfs/' + unitySaveHash(location.origin + location.pathname.replace(/\/[^/]*$/, ''));
  try {
    // Populate the destination before Unity mounts IndexedDB and reads its settings.
    await new Promise(resolve => {
      const request = indexedDB.open('/idbfs');
      request.onupgradeneeded = () => request.transaction.abort();
      request.onerror = request.onblocked = () => resolve();
      request.onsuccess = () => {
        const db = request.result;
        if (!db.objectStoreNames.contains('FILE_DATA')) { db.close(); resolve(); return; }
        const transaction = db.transaction('FILE_DATA','readwrite');
        transaction.oncomplete = transaction.onabort = transaction.onerror = () => { db.close(); resolve(); };
        const files = transaction.objectStore('FILE_DATA');
        const prefs = '/PlayerPrefs';
        const current = files.get(active + prefs);
        current.onsuccess = () => {
          if (current.result) return;
          function migrate(directory, fallback) {
            const source = files.get(directory + prefs);
            source.onsuccess = () => {
              if (!source.result) { if (fallback) migrate(fallback); return; }
              const parent = files.get(directory);
              parent.onsuccess = () => {
                if (parent.result) files.put(parent.result,active);
                files.put(source.result,active + prefs);
              };
            };
          }
          migrate(stable,firstRelease);
        };
      };
    });
  } catch {
    // The game can still run when browser storage is disabled.
  }
  return stable;
}
