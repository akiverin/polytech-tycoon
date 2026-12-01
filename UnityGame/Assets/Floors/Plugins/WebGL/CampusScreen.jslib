mergeInto(LibraryManager.library, {
  CampusPixelRatio: function () {
    var canvas = Module.canvas;
    return canvas && canvas.clientWidth ? canvas.width / canvas.clientWidth : 1;
  }
});
