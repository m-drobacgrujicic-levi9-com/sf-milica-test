(function () {
  'use strict';

  var input = document.getElementById('file-input');
  var dropArea = document.getElementById('drop-area');
  var resultRegion = document.getElementById('result');
  var latest = 0;
  var SVG_NS = 'http://www.w3.org/2000/svg';
  var ERROR_ICON = 'M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm1 15h-2v-2h2v2zm0-4h-2V7h2v6z';
  var CHECK_ICON = 'M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm-2 15-5-5 1.4-1.4 3.6 3.6 7.6-7.6L19 8l-9 9z';

  function el(tag, text, className) {
    var node = document.createElement(tag);
    if (text !== undefined) { node.textContent = String(text); }
    if (className) { node.className = className; }
    return node;
  }

  function icon(pathData, className) {
    var svg = document.createElementNS(SVG_NS, 'svg');
    svg.setAttribute('aria-hidden', 'true');
    svg.setAttribute('focusable', 'false');
    svg.setAttribute('viewBox', '0 0 24 24');
    if (className) { svg.setAttribute('class', className); }
    var path = document.createElementNS(SVG_NS, 'path');
    path.setAttribute('d', pathData);
    svg.appendChild(path);
    return svg;
  }

  function banner(className, iconPath, message) {
    var box = el('div', undefined, className);
    box.appendChild(icon(iconPath, 'state-icon'));
    box.appendChild(el('span', message));
    return box;
  }

  function tile(kind, label, value) {
    var box = el('div', undefined, 'tile tile-' + kind);
    box.appendChild(el('span', label, 'tile-label'));
    box.appendChild(el('span', value, 'tile-value'));
    return box;
  }

  function summaryTiles(summary) {
    var tiles = el('div', undefined, 'tiles');
    tiles.appendChild(tile('total', 'Total rows', summary.totalRows));
    tiles.appendChild(tile('valid', 'Valid rows', summary.validRows));
    tiles.appendChild(tile('errors', 'Rows with errors', summary.rowsWithErrors));
    return tiles;
  }

  function ruleChips(summary) {
    var chips = el('div', undefined, 'rule-chips');
    InvoiceCsv.RULES.forEach(function (rule) {
      var chip = el('span', undefined, 'rule-chip');
      chip.appendChild(el('span', rule, 'rule-chip-name'));
      chip.appendChild(el('span', summary.perRule[rule], 'rule-chip-count'));
      chips.appendChild(chip);
    });
    return chips;
  }

  function errorTable(errors) {
    var wrap = el('div', undefined, 'table-wrap');
    var table = el('table');
    var headRow = el('tr');
    ['Row', 'Invoice number', 'Rule', 'Message'].forEach(function (name) {
      var th = el('th', name);
      th.setAttribute('scope', 'col');
      headRow.appendChild(th);
    });
    table.appendChild(el('thead')).appendChild(headRow);
    var body = el('tbody');
    errors.forEach(function (e) {
      var tr = el('tr');
      [e.row, e.invoiceNumber, e.rule, e.message].forEach(function (v, i) {
        var td = i === 2 ? el('td') : el('td', v);
        if (i === 2) { td.appendChild(el('span', v, 'rule-badge')); }
        tr.appendChild(td);
      });
      body.appendChild(tr);
    });
    table.appendChild(body);
    wrap.appendChild(table);
    return wrap;
  }

  function show(nodes) {
    resultRegion.textContent = '';
    nodes.forEach(function (n) { resultRegion.appendChild(n); });
  }

  function render(result) {
    if (result.status !== 'checked') {
      show([banner('message-error', ERROR_ICON, result.message)]);
      return;
    }
    var nodes = [summaryTiles(result.summary), ruleChips(result.summary)];
    if (result.errors.length === 0) {
      nodes.push(banner('banner-success', CHECK_ICON, result.message));
    } else {
      nodes.push(errorTable(result.errors));
    }
    show(nodes);
  }

  function handleFile(file) {
    latest += 1;
    var mine = latest;
    show([]);
    var check = InvoiceCsv.checkFile(file.name, file.size);
    if (!check.ok) {
      show([banner('message-error', ERROR_ICON, check.message)]);
      return;
    }
    var spinner = el('span', undefined, 'spinner');
    spinner.setAttribute('aria-hidden', 'true');
    show([spinner, el('p', 'Checking file…')]);
    var reader = new FileReader();
    reader.onload = function () {
      if (mine === latest) { render(InvoiceCsv.validateCsv(String(reader.result))); }
    };
    reader.onerror = function () {
      if (mine === latest) { show([banner('message-error', ERROR_ICON, 'The file could not be read.')]); }
    };
    reader.readAsText(file, 'utf-8');
  }

  input.addEventListener('change', function () {
    if (input.files.length > 0) { handleFile(input.files[0]); }
    input.value = '';
  });

  dropArea.addEventListener('dragover', function (ev) {
    ev.preventDefault();
    dropArea.classList.add('over');
  });
  dropArea.addEventListener('dragleave', function () { dropArea.classList.remove('over'); });
  dropArea.addEventListener('drop', function (ev) {
    ev.preventDefault();
    dropArea.classList.remove('over');
    if (ev.dataTransfer.files.length > 0) { handleFile(ev.dataTransfer.files[0]); }
  });
}());
