mergeInto(LibraryManager.library, {
  CampusRadioShowName: function (x, y, w, h, screenW, screenH, limit, draft) {
    var field = Module.campusRadioName;
    if (!field) {
      field = document.createElement('input');
      field.type = 'text';
      field.placeholder = 'Название';
      field.setAttribute('aria-label', 'Название плейлиста');
      field.autocomplete = 'off';
      field.spellcheck = false;
      field.maxLength = limit;
      field.value = UTF8ToString(draft);
      field.style.cssText = 'position:fixed;z-index:10000;box-sizing:border-box;margin:0;padding:0 9px;' +
        'border:0;border-radius:7px;background:#e6eee4;color:#263048;outline-color:#1c6e6b;' +
        'font:16px system-ui,sans-serif;pointer-events:auto;';
      field.addEventListener('keydown', function (event) {
        event.stopPropagation();
        if (event.key === 'Enter' || event.key === 'Escape') {
          event.preventDefault();
          field.blur();
        }
      });
      document.body.appendChild(field);
      Module.campusRadioName = field;
    }
    var canvas = Module.canvas.getBoundingClientRect();
    var scaleX = canvas.width / screenW;
    var scaleY = canvas.height / screenH;
    field.style.left = (canvas.left + x * scaleX) + 'px';
    field.style.top = (canvas.top + y * scaleY) + 'px';
    field.style.width = (w * scaleX) + 'px';
    field.style.height = (h * scaleY) + 'px';
  },
  CampusRadioReadName: function () {
    var field = Module.campusRadioName;
    if (!field) return 0;
    var size = lengthBytesUTF8(field.value) + 1;
    var pointer = _malloc(size);
    stringToUTF8(field.value, pointer, size);
    return pointer;
  },
  CampusRadioHideName: function () {
    var field = Module.campusRadioName;
    if (!field) return;
    field.remove();
    Module.campusRadioName = null;
  }
});
