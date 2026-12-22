// A browser keeps the files of a game in memory: they are only stored (in IndexedDB) once synced.
mergeInto(LibraryManager.library, {
  ImmortalClerkSyncFiles: function () {
    var state = Module.immortalClerkSync || (Module.immortalClerkSync = { busy: false, again: false });
    if (state.busy) {
      state.again = true;
      return;
    }
    var sync = function () {
      state.busy = true;
      state.again = false;
      FS.syncfs(false, function (error) {
        state.busy = false;
        if (error)
          console.warn("[Save] The browser did not store the game: " + error);
        if (state.again)
          sync();
      });
    };
    sync();
  }
});
