mergeInto(LibraryManager.library, {
  ReadCampusPrototypeSave: function () {
    try {
      var raw = localStorage.getItem('polytech.academic.v1');
      if (!raw) return 0;
      var old = JSON.parse(raw);
      if (old.version !== 2 || !old.rooms || !Number.isInteger(old.money)) return 0;
      var rooms = Object.keys(old.rooms).map(function (id) {
        var entry = old.rooms[id];
        return {id:id, capacity:entry.capacity || 0, interior:entry.interior || 0,
          instructor:Number.isInteger(entry.instructor) ? entry.instructor : old.assigned === id ? 0 : -1};
      });
      var data = JSON.stringify({version:1, money:old.money, lessons:old.lessons, attended:old.attended,
        assigned:old.assigned || '', rooms:rooms});
      var size = lengthBytesUTF8(data) + 1;
      var pointer = _malloc(size);
      stringToUTF8(data, pointer, size);
      return pointer;
    } catch (e) { return 0; }
  }
});
