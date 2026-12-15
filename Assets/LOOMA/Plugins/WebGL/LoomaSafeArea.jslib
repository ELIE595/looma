// Zones sûres de l'iPhone (encoche, barre du bas) pour la version web en plein écran.
// Unity ne les connaît pas dans le navigateur : on les lit en CSS (env(safe-area-inset-*)) et on les donne
// en pixels du canvas. Valeurs mises en cache et relues quand la fenêtre change de taille.
mergeInto(LibraryManager.library, {
  LoomaSafeInset: function (side) {
    if (!window.loomaSafe) {
      var probe = document.createElement("div");
      probe.style.cssText = "position:fixed;left:0;top:0;width:0;height:0;visibility:hidden;pointer-events:none;" +
        "padding-top:env(safe-area-inset-top);padding-bottom:env(safe-area-inset-bottom);" +
        "padding-left:env(safe-area-inset-left);padding-right:env(safe-area-inset-right);";
      document.body.appendChild(probe);
      var read = function () {
        var cs = getComputedStyle(probe), c = document.querySelector("#unity-canvas");
        var k = c && c.clientWidth ? c.width / c.clientWidth : (window.devicePixelRatio || 1);
        window.loomaSafe = [parseFloat(cs.paddingTop) * k || 0, parseFloat(cs.paddingBottom) * k || 0,
                            parseFloat(cs.paddingLeft) * k || 0, parseFloat(cs.paddingRight) * k || 0];
      };
      read();
      window.addEventListener("resize", function () { setTimeout(read, 50); });
      window.addEventListener("orientationchange", function () { setTimeout(read, 300); });
    }
    return window.loomaSafe[side] || 0;
  }
});
