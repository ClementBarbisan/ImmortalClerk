// Hands a file made by the game to the browser, as a download.
mergeInto(LibraryManager.library, {
  ImmortalClerkDownload: function (name, bytes, length) {
    // Copied: the game's memory may move or change before the browser reads it.
    var file = new Blob([HEAPU8.slice(bytes, bytes + length)], { type: "image/jpeg" });
    var link = document.createElement("a");
    link.href = URL.createObjectURL(file);
    link.download = UTF8ToString(name);
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    setTimeout(function () { URL.revokeObjectURL(link.href); }, 60000);
  }
});
