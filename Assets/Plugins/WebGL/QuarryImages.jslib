mergeInto(LibraryManager.library, {
  QuarrySyncImages: function() {
    FS.syncfs(false, function(err) { if (err) console.warn(err); });
  },
  QuarryPickImage: function(slot) {
    var input = document.createElement("input");
    input.type = "file";
    input.accept = "image/png,image/jpeg";
    input.onchange = function() {
      var file = input.files[0];
      if (!file) return;
      function fail() { SendMessage("QuarryWeb", "OnQuarryImage", "-1"); }
      if (file.size > 8388608) return fail();
      file.arrayBuffer().then(function(bytes) {
        FS.writeFile("/tmp/quarry" + slot, new Uint8Array(bytes));
        SendMessage("QuarryWeb", "OnQuarryImage", String(slot));
      }).catch(fail);
    };
    input.click();
  }
});
