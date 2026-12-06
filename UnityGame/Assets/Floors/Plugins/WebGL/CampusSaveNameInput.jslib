mergeInto(LibraryManager.library, {
  CampusSaveNameShow: function (x, y, w, h, screenW, screenH, limit, draft, pointerOnly) {
    var field = Module.campusSaveName;
    var created = !field;
    if (created) {
      field = document.createElement('input');
      field.type = 'text';
      field.placeholder = 'Без имени';
      field.setAttribute('aria-label', 'Название сохранения');
      field.autocomplete = 'off';
      field.autocapitalize = 'off';
      field.spellcheck = false;
      field.enterKeyHint = 'done';
      field.maxLength = limit;
      field.value = UTF8ToString(draft);
      field.campusAction = 0;
      field.style.cssText = 'position:fixed;z-index:10000;box-sizing:border-box;margin:0;padding:0 10px;' +
        'border:0;border-radius:6px;background:#fff4da;color:#18263d;outline-color:#196b75;' +
        'font:16px system-ui,sans-serif;pointer-events:auto;';
      field.addEventListener('keydown', function (event) {
        event.stopPropagation();
        if (event.isComposing || event.keyCode === 229) return;
        var action = event.key === 'Enter' ? 1 : event.key === 'Escape' ? 2 : 0;
        if (action) {
          event.preventDefault();
          field.campusAction = action;
        }
      });
      field.addEventListener('keyup', function (event) { event.stopPropagation(); });
      document.body.appendChild(field);
      Module.campusSaveName = field;
    }
    var canvas = Module.canvas.getBoundingClientRect();
    var sx = canvas.width / screenW, sy = canvas.height / screenH;
    field.style.left = (canvas.left + x * sx) + 'px';
    field.style.top = (canvas.top + y * sy) + 'px';
    field.style.width = (w * sx) + 'px';
    field.style.height = (h * sy) + 'px';
    if (created && !pointerOnly) {
      field.focus({ preventScroll: true });
      field.select();
    }
  },
  CampusSaveNameRead: function () {
    var field = Module.campusSaveName;
    if (!field) return 0;
    var size = lengthBytesUTF8(field.value) + 1;
    var pointer = _malloc(size);
    stringToUTF8(field.value, pointer, size);
    return pointer;
  },
  CampusSaveNameAction: function () {
    var field = Module.campusSaveName;
    if (!field) return 0;
    var action = field.campusAction;
    field.campusAction = 0;
    return action;
  },
  CampusSaveNameHide: function () {
    var field = Module.campusSaveName;
    if (!field) return;
    var focused = document.activeElement === field;
    field.remove();
    Module.campusSaveName = null;
    if (focused && Module.canvas) Module.canvas.focus({ preventScroll: true });
  }
});
