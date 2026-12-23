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
  },

  // The browser's local storage is written at once, and shared by the whole site whatever the page's address.
  ImmortalClerkStore: function (name, text) {
    var key = "ImmortalClerk/" + UTF8ToString(name);
    try {
      localStorage.setItem(key, UTF8ToString(text));
    } catch (error) {
      console.warn("[Save] No room in the local storage: " + error);
      // An older copy must not hide the file, which is up to date.
      try { localStorage.removeItem(key); } catch (blocked) { }
    }
  },

  ImmortalClerkLoad: function (name) {
    var text = "";
    try {
      text = localStorage.getItem("ImmortalClerk/" + UTF8ToString(name)) || "";
    } catch (error) { }
    var size = lengthBytesUTF8(text) + 1;
    var buffer = _malloc(size);
    stringToUTF8(text, buffer, size);
    return buffer;
  },

  ImmortalClerkErase: function (name) {
    try { localStorage.removeItem("ImmortalClerk/" + UTF8ToString(name)); } catch (error) { }
  },

  ImmortalClerkCanStore: function () {
    try {
      localStorage.setItem("ImmortalClerk/test", "1");
      localStorage.removeItem("ImmortalClerk/test");
      return 1;
    } catch (error) {
      return 0;
    }
  },

  // The page is about to be refreshed, closed or hidden: the last moment to save.
  ImmortalClerkOnLeave: function (objectName, method) {
    var target = UTF8ToString(objectName), call = UTF8ToString(method);
    var first = !Module.immortalClerkLeave;
    Module.immortalClerkLeave = function () {
      if (target)
        SendMessage(target, call);
    };
    if (!first)
      return;
    window.addEventListener("pagehide", function () { Module.immortalClerkLeave(); });
    document.addEventListener("visibilitychange", function () {
      if (document.visibilityState === "hidden")
        Module.immortalClerkLeave();
    });
  }
});
