mergeInto(LibraryManager.library, {

  RequestBrowserLocation: function (gameObjectNamePtr) {
    var objName = UTF8ToString(gameObjectNamePtr);

    if (!navigator.geolocation) {
      SendMessage(objName, "OnBrowserLocationError", "Geolocation not supported");
      return;
    }

    navigator.geolocation.getCurrentPosition(
      function (pos) {
        SendMessage(
          objName,
          "OnBrowserLocationSuccess",
          pos.coords.latitude + "," + pos.coords.longitude + "," + pos.coords.accuracy
        );
      },
      function (err) {
        SendMessage(objName, "OnBrowserLocationError", err.code + ": " + err.message);
      },
      { enableHighAccuracy: true, timeout: 15000, maximumAge: 60000 }
    );
  }

});
