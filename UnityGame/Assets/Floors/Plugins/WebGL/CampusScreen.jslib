mergeInto(LibraryManager.library, {
  CampusPixelRatio: function () {
    var canvas = Module.canvas;
    return canvas && canvas.clientWidth ? canvas.width / canvas.clientWidth : 1;
  },
  CampusBackupItchPreferences__deps: ['$FS'],
  CampusBackupItchPreferences: function (path) {
    var stable = Module['campusSaveDirectory'];
    if (!stable) return;
    var active = UTF8ToString(path) + '/PlayerPrefs';
    if (!FS.analyzePath(active).exists) return;
    FS.mkdirTree(stable);
    FS.writeFile(stable + '/PlayerPrefs', FS.readFile(active));
  }
});
