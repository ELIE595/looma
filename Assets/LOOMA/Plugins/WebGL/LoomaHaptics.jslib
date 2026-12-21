// Vibration dans le navigateur (Android Chrome). Safari ne la propose pas : rien ne se passe, sans erreur.
mergeInto(LibraryManager.library, {
  LoomaWebVibrate: function (ms) {
    try { if (navigator.vibrate) navigator.vibrate(ms); } catch (e) { }
  }
});
