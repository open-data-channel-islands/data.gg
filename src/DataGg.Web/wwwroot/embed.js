// data.gg embeds: show a live Guernsey chart or figure on any website with one line.
//
//   <script src="https://data.gg/embed.js" data-chart="population-age-bands"></script>
//   <script src="https://data.gg/embed.js" data-figure="population"></script>
//
// Optional: data-theme="dark" (or "auto" to follow the visitor's device), data-width="320px".
// The chart or figure appears where the script tag is, in a frame that sizes itself.
(function () {
    'use strict';

    var script = document.currentScript;
    if (!script) return;

    var chart = script.getAttribute('data-chart');
    var figure = script.getAttribute('data-figure');
    if (!chart && !figure) return;

    var origin = new URL(script.src, window.location.href).origin;
    var theme = script.getAttribute('data-theme');

    var frame = document.createElement('iframe');
    frame.src = origin + (chart ? '/Embed/Chart/' + encodeURIComponent(chart) : '/Embed/Figure/' + encodeURIComponent(figure))
        + (theme ? '?theme=' + encodeURIComponent(theme) : '');
    frame.title = chart ? 'Chart from data.gg' : 'Figure from data.gg';
    frame.loading = 'lazy';
    frame.style.cssText = 'display:block;border:0;width:100%;max-width:' + (script.getAttribute('data-width') || (chart ? '100%' : '22rem'))
        + ';height:' + (chart ? '520px' : '190px') + ';color-scheme:normal';

    script.parentNode.insertBefore(frame, script.nextSibling);

    // the page inside the frame reports its own height
    window.addEventListener('message', function (event) {
        if (event.origin !== origin || event.source !== frame.contentWindow) return;
        if (event.data && event.data.datagg === 'height' && event.data.height > 0) {
            frame.style.height = event.data.height + 'px';
        }
    });
})();
