// data.gg site script: theme toggle, mobile menu, and chart drawing.
//
// Charts arrive in the page as JSON specs (see Charts/ChartSpec.cs). Everything about how a
// chart looks and behaves is decided here, so all charts stay consistent.
(function () {
    'use strict';

    var root = document.documentElement;

    function isDark() {
        var forced = root.getAttribute('data-theme');
        if (forced) return forced === 'dark';
        return window.matchMedia('(prefers-color-scheme: dark)').matches;
    }

    function cssVar(name) {
        return getComputedStyle(root).getPropertyValue(name).trim();
    }

    // ---------- chart theme, read from the CSS tokens so it follows light/dark ----------

    function tokens() {
        var colours = [];
        for (var i = 1; i <= 8; i++) colours.push(cssVar('--series-' + i));
        return {
            colours: colours,
            ink: cssVar('--ink'),
            ink2: cssVar('--ink-2'),
            line: cssVar('--line'),
            axis: cssVar('--line-strong'),
            surface: cssVar('--surface'),
            soft: cssVar('--accent-soft')
        };
    }

    function applyTheme(t) {
        var label = { color: t.ink2, fontSize: '0.75rem' };

        Highcharts.setOptions({
            lang: { thousandsSep: ',', decimalPoint: '.', numericSymbols: ['k', 'M', 'bn', 'tn'] },
            colors: t.colours,
            chart: {
                backgroundColor: 'transparent',
                style: { fontFamily: 'inherit' },
                // Room above the plot for the export menu button, so it never sits on the data.
                spacing: [38, 4, 8, 4]
            },
            title: { text: null },
            credits: { enabled: false },
            xAxis: {
                lineColor: t.axis,
                tickColor: t.axis,
                gridLineColor: t.line,
                crosshair: { color: t.axis, width: 1 },
                labels: { style: label },
                title: { style: label }
            },
            yAxis: {
                lineColor: t.axis,
                tickColor: t.axis,
                gridLineColor: t.line,
                labels: { style: label },
                title: { style: label },
                stackLabels: { enabled: false }
            },
            legend: {
                itemStyle: { color: t.ink, fontWeight: '400' },
                itemHoverStyle: { color: t.ink },
                itemHiddenStyle: { color: t.ink2 }
            },
            tooltip: {
                backgroundColor: t.surface,
                borderColor: t.axis,
                borderRadius: 4,
                shadow: false,
                style: { color: t.ink }
            },
            plotOptions: {
                series: { lineWidth: 2, marker: { enabled: false, symbol: 'circle' }, animation: false },
                area: { fillOpacity: 0.12 },
                column: { borderColor: t.surface, borderWidth: 1, borderRadius: 2, groupPadding: 0.08, pointPadding: 0.02 }
            },
            navigation: {
                buttonOptions: {
                    y: -32,
                    symbolStroke: t.ink2,
                    theme: { fill: 'transparent', states: { hover: { fill: t.line }, select: { fill: t.line } } }
                },
                menuStyle: { background: t.surface, border: '1px solid ' + t.axis, boxShadow: 'none' },
                menuItemStyle: { color: t.ink, background: 'none' },
                menuItemHoverStyle: { background: t.soft, color: t.ink }
            },
            exporting: {
                buttons: {
                    contextButton: {
                        menuItems: ['downloadPNG', 'downloadSVG', 'separator', 'downloadCSV', 'viewData']
                    }
                }
            }
        });
    }

    // ---------- turning a spec into a chart ----------

    var DATE_FORMATS = { year: '%Y', quarter: 'Q%q %Y', month: '%b %Y' };
    var PERIOD_NAMES = { year: 'Year', quarter: 'Quarter', month: 'Month' };
    var YEAR_MS = 365.25 * 24 * 3600 * 1000;

    function baseOptions(spec, t) {
        var datetime = spec.xType === 'datetime';
        var dateFormat = DATE_FORMATS[spec.xFormat] || DATE_FORMATS.year;
        var prefix = spec.prefix || '';
        var suffix = spec.suffix || '';

        return {
            chart: {
                type: spec.kind,
                zooming: { type: datetime ? 'x' : undefined }
            },
            xAxis: datetime
                ? { type: 'datetime' }
                : { categories: spec.categories },
            yAxis: {
                title: { text: spec.yTitle || null },
                reversedStacks: false,
                // A share of a whole never needs an axis beyond 100%.
                ceiling: suffix === '%' ? 100 : undefined,
                labels: {
                    formatter: function () {
                        return prefix + this.axis.defaultLabelFormatter.call(this) + suffix.trim();
                    }
                }
            },
            tooltip: {
                shared: true,
                xDateFormat: dateFormat,
                valuePrefix: prefix,
                valueSuffix: suffix,
                valueDecimals: spec.decimals || 0,
                footerFormat: spec.stacked
                    ? 'Total: <b>' + prefix + '{point.total:,.' + (spec.decimals || 0) + 'f}' + suffix + '</b>'
                    : ''
            },
            legend: { enabled: spec.series.length > 1 },
            plotOptions: {
                series: { stacking: spec.stacked ? 'normal' : undefined }
            },
            exporting: {
                filename: spec.id,
                tableCaption: spec.title,
                csv: {
                    dateFormat: dateFormat,
                    columnHeaderFormatter: function (item) {
                        if (item && item.coll === 'xAxis') {
                            return spec.xTitle || (datetime && PERIOD_NAMES[spec.xFormat]) || 'Period';
                        }
                        return false;
                    }
                },
                chartOptions: {
                    title: { text: spec.title, style: { color: t.ink } },
                    chart: { backgroundColor: t.surface }
                }
            },
            accessibility: { description: spec.title }
        };
    }

    // One chart with every series on it.
    function drawSingle(spec, plot, t) {
        var options = baseOptions(spec, t);
        var count = spec.series.length;
        var highlight = spec.highlightLast || 0;

        // Horizontal bars: make the chart as tall as its rows need.
        if (spec.kind === 'bar') {
            var rowHeight = Math.max(26, count * 16 + 10);
            options.chart.height = spec.categories.length * rowHeight + (count > 1 ? 130 : 90);
            // Long names stay on one line and are cut short; the tooltip gives them in full.
            options.xAxis.labels = {
                style: {
                    whiteSpace: 'nowrap',
                    textOverflow: 'ellipsis',
                    width: Math.round(Math.min(280, (plot.clientWidth || 600) * 0.42))
                }
            };
        }

        options.series = spec.series.map(function (s, i) {
            var series = { name: s.name, data: s.data };
            if (!highlight) return series;

            // Year-on-year lines: colour the most recent, grey the rest under one legend entry.
            var fromEnd = count - 1 - i;
            series.custom = { label: s.name };
            if (fromEnd < highlight) {
                series.color = t.colours[fromEnd];
                series.lineWidth = 2.5;
                series.zIndex = 10 - fromEnd;
            } else {
                series.color = t.axis;
                series.lineWidth = 1;
                if (i === 0) {
                    series.name = spec.series[0].name + '–' + spec.series[count - highlight - 1].name;
                } else {
                    series.linkedTo = ':previous';
                }
            }
            return series;
        });

        if (highlight) {
            options.tooltip.shared = false;
            options.tooltip.pointFormat =
                '<span style="color:{series.color}">●</span> {series.options.custom.label}: <b>{point.y}</b><br/>';
        }

        return [Highcharts.chart(plot, options)];
    }

    // One small chart per series, all on the same scale so they can be compared.
    function drawMultiples(spec, plot, t) {
        var min = Infinity, max = -Infinity;
        spec.series.forEach(function (s) {
            s.data.forEach(function (p) {
                var y = Array.isArray(p) ? p[1] : p;
                if (y == null) return;
                if (y < min) min = y;
                if (y > max) max = y;
            });
        });

        plot.classList.add('chart-multiples');
        plot.textContent = '';

        return spec.series.map(function (s, i) {
            var cell = document.createElement('div');
            cell.className = 'chart-multiple';
            var heading = document.createElement('h3');
            heading.textContent = s.name;
            var holder = document.createElement('div');
            cell.appendChild(heading);
            cell.appendChild(holder);
            plot.appendChild(cell);

            var options = baseOptions(spec, t);
            options.chart.height = 150;
            options.chart.zooming = {};
            options.chart.spacing = [6, 2, 4, 2];
            options.chart.type = 'area';
            options.legend.enabled = false;
            options.exporting.enabled = false;
            options.yAxis.min = Math.floor(min / 50) * 50;
            options.yAxis.max = Math.ceil(max / 50) * 50;
            options.yAxis.tickAmount = 3;
            options.yAxis.title = { text: null };
            options.xAxis.tickPixelInterval = 90;
            options.series = [{ name: s.name, data: s.data, color: t.colours[0] }];
            options.accessibility = { description: spec.title + ': ' + s.name };

            return Highcharts.chart(holder, options);
        });
    }

    // "5y / 10y / 20y / All" buttons for long time series.
    function addRangeButtons(spec, toolbar, charts) {
        toolbar.textContent = '';
        toolbar.hidden = true;
        if (spec.xType !== 'datetime' || spec.multiples) return;

        var axis = charts[0].xAxis[0];
        var first = axis.dataMin, last = axis.dataMax;
        var spanYears = (last - first) / YEAR_MS;
        var ranges = [5, 10, 20].filter(function (years) { return spanYears > years * 1.5; });
        if (!ranges.length) return;

        var buttons = [];
        function add(label, years) {
            var button = document.createElement('button');
            button.type = 'button';
            button.className = 'chart-range';
            button.textContent = label;
            button.setAttribute('aria-pressed', years === null ? 'true' : 'false');
            button.addEventListener('click', function () {
                if (years === null) axis.setExtremes(null, null);
                else axis.setExtremes(last - years * YEAR_MS, last);
                buttons.forEach(function (b) { b.setAttribute('aria-pressed', b === button ? 'true' : 'false'); });
            });
            buttons.push(button);
            toolbar.appendChild(button);
        }

        ranges.forEach(function (years) { add(years + ' years', years); });
        add('All', null);

        var hint = document.createElement('span');
        hint.className = 'chart-hint';
        hint.textContent = 'or drag across the chart to zoom';
        toolbar.appendChild(hint);
        toolbar.hidden = false;
    }

    // Drop empty periods before the first and after the last real value, so the axis doesn't
    // stretch over years nothing was recorded for.
    function trimEmptyEnds(spec) {
        if (spec.xType !== 'datetime') return;
        var from = Infinity, to = -Infinity;
        spec.series.forEach(function (s) {
            s.data.forEach(function (p) {
                if (p[1] == null) return;
                if (p[0] < from) from = p[0];
                if (p[0] > to) to = p[0];
            });
        });
        spec.series.forEach(function (s) {
            s.data = s.data.filter(function (p) { return p[0] >= from && p[0] <= to; });
        });
    }

    var drawn = [];

    function drawAll() {
        if (!window.Highcharts) return;

        drawn.forEach(function (chart) { if (chart && chart.destroy) chart.destroy(); });
        drawn = [];
        document.querySelectorAll('.highcharts-data-table').forEach(function (el) { el.remove(); });

        // "Q1"–"Q4" for quarterly dates.
        Highcharts.dateFormats = Highcharts.dateFormats || {};
        Highcharts.dateFormats.q = function (timestamp) {
            return String(Math.floor(new Date(timestamp).getUTCMonth() / 3) + 1);
        };

        var t = tokens();
        applyTheme(t);

        document.querySelectorAll('[data-chart]').forEach(function (figure) {
            var spec;
            try {
                spec = JSON.parse(figure.querySelector('script[type="application/json"]').textContent);
            } catch (e) {
                return;
            }

            trimEmptyEnds(spec);

            var plot = figure.querySelector('[data-chart-plot]');
            var toolbar = figure.querySelector('[data-chart-toolbar]');
            plot.className = 'chart-plot';

            var charts = spec.multiples ? drawMultiples(spec, plot, t) : drawSingle(spec, plot, t);
            addRangeButtons(spec, toolbar, charts);
            drawn = drawn.concat(charts);
        });
    }

    drawAll();

    // ---------- theme toggle ----------

    var themeToggle = document.querySelector('[data-theme-toggle]');
    if (themeToggle) {
        themeToggle.addEventListener('click', function () {
            var next = isDark() ? 'light' : 'dark';
            root.setAttribute('data-theme', next);
            try { localStorage.setItem('theme', next); } catch (e) { /* storage unavailable */ }
            drawAll();
        });
    }

    window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', drawAll);

    // ---------- mobile menu ----------

    var navToggle = document.querySelector('[data-nav-toggle]');
    var nav = document.getElementById('site-nav');
    if (navToggle && nav) {
        navToggle.addEventListener('click', function () {
            var open = nav.classList.toggle('is-open');
            navToggle.setAttribute('aria-expanded', open ? 'true' : 'false');
        });
    }

    // The "More" sticker opens the list of pages that have no sticker of their own.
    var more = document.querySelector('[data-nav-more]');
    if (more) {
        var moreButton = more.querySelector('button');
        var setMore = function (open) {
            more.classList.toggle('is-open', open);
            moreButton.setAttribute('aria-expanded', open ? 'true' : 'false');
        };
        moreButton.addEventListener('click', function () { setMore(!more.classList.contains('is-open')); });
        document.addEventListener('click', function (event) { if (!more.contains(event.target)) setMore(false); });
        document.addEventListener('keydown', function (event) { if (event.key === 'Escape') setMore(false); });
    }

    // ---------- "Share this chart" links ----------
    //
    // On a phone or tablet the link opens the system share sheet; elsewhere it copies the chart's address.
    // If neither is possible the link is left to work as an ordinary link to the chart.

    document.addEventListener('click', function (event) {
        var link = event.target.closest && event.target.closest('[data-share]');
        if (!link) return;

        var url = link.href;
        var title = link.getAttribute('data-share-title') || document.title;
        var status = link.parentNode.querySelector('[data-share-status]');
        var touch = window.matchMedia('(pointer: coarse)').matches;

        function say(text) {
            if (!status) return;
            status.textContent = text;
            clearTimeout(status.shareTimer);
            status.shareTimer = setTimeout(function () { status.textContent = ''; }, 2500);
        }

        function count(method) {
            if (window.plausible) window.plausible('Share chart', { props: { chart: title, method: method } });
        }

        if (touch && navigator.share) {
            event.preventDefault();
            navigator.share({ title: title + ' - data.gg', url: url })
                .then(function () { count('share sheet'); })
                .catch(function () { /* closed without sharing */ });
        } else if (navigator.clipboard && navigator.clipboard.writeText) {
            event.preventDefault();
            navigator.clipboard.writeText(url)
                .then(function () { say('Link copied'); count('copy'); })
                .catch(function () { window.location.href = url; });
        }
    });

    // ---------- data grid on the "View" pages (Tabulator) ----------

    (function () {
        var holder = document.querySelector('[data-grid]');
        var source = document.querySelector('[data-grid-data]');
        if (!holder || !source || !window.Tabulator) return;

        var rows;
        try { rows = JSON.parse(source.textContent); } catch (e) { return; }
        if (!Array.isArray(rows) || !rows.length) return;

        var MONTHS = ['january', 'february', 'march', 'april', 'may', 'june', 'july',
            'august', 'september', 'october', 'november', 'december'];

        // Values arrive as stored: numbers, "31/03/2019", "Q3 2026", month names. Sort each as what it is.
        function sortKey(value) {
            if (value === null || value === undefined || value === '') return null;
            if (typeof value === 'number') return value;
            var text = String(value).trim(), m;
            if ((m = /^(\d{1,2})\/(\d{1,2})\/(\d{4})$/.exec(text))) return Date.UTC(+m[3], m[2] - 1, +m[1]);
            if ((m = /^Q([1-4])\s+(\d{4})$/i.exec(text))) return m[2] * 4 + (+m[1]);
            if (/^\d{4}-\d{2}-\d{2}/.test(text) && !isNaN(Date.parse(text))) return Date.parse(text);
            if (MONTHS.indexOf(text.toLowerCase()) >= 0) return MONTHS.indexOf(text.toLowerCase());
            if (/^-?[\d,]+(\.\d+)?%?$/.test(text)) return parseFloat(text.replace(/[,%]/g, ''));
            return text.toLowerCase();
        }

        function smartSort(a, b, aRow, bRow, column, dir) {
            var ka = sortKey(a), kb = sortKey(b);
            if (ka === null || kb === null) {
                if (ka === kb) return 0;
                // blanks stay at the bottom whichever way the column is sorted
                return (ka === null ? 1 : -1) * (dir === 'asc' ? 1 : -1);
            }
            if (typeof ka === 'number' && typeof kb === 'number') return ka - kb;
            if (typeof ka === 'number') return -1;
            if (typeof kb === 'number') return 1;
            return ka.localeCompare(kb);
        }

        function display(cell) {
            var value = cell.getValue();
            if (value === null || value === undefined) return '';
            return typeof value === 'object' ? JSON.stringify(value) : String(value);
        }

        var names = [];
        rows.forEach(function (row) {
            Object.keys(row).forEach(function (key) { if (names.indexOf(key) < 0) names.push(key); });
        });

        var columns = names.map(function (name, index) {
            var numeric = rows.every(function (row) {
                return row[name] === null || row[name] === undefined || typeof row[name] === 'number';
            });
            return {
                title: name, field: name, sorter: smartSort, formatter: display,
                hozAlign: numeric && index > 0 ? 'right' : 'left',
                headerHozAlign: numeric && index > 0 ? 'right' : 'left',
                frozen: index === 0 && names.length > 4
            };
        });

        // Datasets are stored oldest first; show the latest period at the top.
        function column(pattern) {
            return names.filter(function (name) { return pattern.test(name); })[0];
        }
        var dateCol = column(/date/i), yearCol = column(/^year$/i),
            quarterCol = column(/^quarter$/i), monthCol = column(/^month$/i);

        function periodKey(row) {
            var key, m;
            if (dateCol && typeof (key = sortKey(row[dateCol])) === 'number') return key;
            if (quarterCol) {
                m = /^Q([1-4])$/i.exec(String(row[quarterCol] === null ? '' : row[quarterCol]).trim());
                if (m && yearCol) return parseInt(row[yearCol], 10) * 12 + (m[1] - 1) * 3;
                if (typeof (key = sortKey(row[quarterCol])) === 'number') return key;
            }
            if (monthCol && yearCol && typeof (key = sortKey(row[monthCol])) === 'number') {
                return parseInt(row[yearCol], 10) * 12 + key;
            }
            if (yearCol && !isNaN(key = parseInt(row[yearCol], 10))) return key;
            return null;
        }

        if (dateCol || yearCol || quarterCol) {
            rows = rows.map(function (row, index) { return { row: row, key: periodKey(row), index: index }; })
                .sort(function (a, b) {
                    if (a.key === null || b.key === null || isNaN(a.key) || isNaN(b.key)) {
                        return (a.key === null) - (b.key === null) || a.index - b.index;
                    }
                    return b.key - a.key || a.index - b.index;
                })
                .map(function (item) { return item.row; });
        }

        holder.hidden = false;

        var table = new Tabulator(holder, {
            data: rows,
            columns: columns,
            nestedFieldSeparator: false,
            layout: 'fitDataFill',
            maxHeight: '70vh',
            columnDefaults: { headerSortTristate: true, minWidth: 80 }
        });

        var fallback = document.querySelector('[data-grid-fallback]');
        var search = document.querySelector('[data-grid-search]');
        var count = document.querySelector('[data-grid-count]');

        function showCount(shown) {
            if (!count) return;
            count.textContent = shown === rows.length
                ? rows.length.toLocaleString('en-GB') + ' rows'
                : shown.toLocaleString('en-GB') + ' of ' + rows.length.toLocaleString('en-GB') + ' rows';
        }

        table.on('tableBuilt', function () {
            if (fallback) fallback.hidden = true;
            if (search) search.hidden = false;
            showCount(rows.length);
        });
        table.on('dataFiltered', function (filters, shown) { showCount(shown.length); });

        if (search) {
            search.addEventListener('input', function () {
                var words = search.value.toLowerCase().split(/\s+/).filter(Boolean);
                if (!words.length) { table.clearFilter(); return; }
                table.setFilter(function (row) {
                    var text = names.map(function (name) {
                        return row[name] === null || row[name] === undefined ? '' : String(row[name]);
                    }).join(' ').toLowerCase();
                    return words.every(function (word) { return text.indexOf(word) >= 0; });
                });
            });
        }
    })();
})();

// ---------- copy buttons on code blocks ----------
(function () {
    'use strict';

    if (!navigator.clipboard) return;

    document.querySelectorAll('pre.code').forEach(function (block) {
        var button = document.createElement('button');
        button.type = 'button';
        button.className = 'button button-small code-copy';
        button.textContent = 'Copy';

        button.addEventListener('click', function () {
            navigator.clipboard.writeText(block.querySelector('code').textContent).then(function () {
                button.textContent = 'Copied';
                setTimeout(function () { button.textContent = 'Copy'; }, 2000);
            });
        });

        block.appendChild(button);
    });
})();
