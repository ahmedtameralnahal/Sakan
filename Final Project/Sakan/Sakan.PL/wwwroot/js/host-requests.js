(function () {
    function update() {
        document.querySelectorAll('[data-sk-countdown]').forEach(function (el) {
            var end = new Date(el.getAttribute('data-sk-countdown')).getTime();
            var left = end - Date.now();

            if (isNaN(end)) return;

            if (left <= 0) {
                el.textContent = 'Expired';
                return;
            }

            var h = Math.floor(left / 3600000);
            var m = Math.floor((left % 3600000) / 60000);
            var s = Math.floor((left % 60000) / 1000);
            el.textContent = h + 'h ' + m + 'm ' + s + 's left';
        });
    }

    update();
    setInterval(update, 1000);
})();