(function () {
  'use strict';

  var input = document.getElementById('file-input');
  var dropArea = document.getElementById('drop-area');
  var resultRegion = document.getElementById('result');
  var latest = 0;

  function el(tag, text, className) {
    var node = document.createElement(tag);
    if (text !== undefined) { node.textContent = String(text); }
    if (className) { node.className = className; }
    return node;
  }

  function summaryList(summary) {
    var list = el('ul', undefined, 'summary');
    list.appendChild(el('li', 'Total rows: ' + summary.totalRows));
    list.appendChild(el('li', 'Valid rows: ' + summary.validRows));
    list.appendChild(el('li', 'Rows with errors: ' + summary.rowsWithErrors));
    InvoiceCsv.RULES.forEach(function (rule) {
      list.appendChild(el('li', rule + ': ' + summary.perRule[rule]));
    });
    return list;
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
      [e.row, e.invoiceNumber, e.rule, e.message].forEach(function (v) { tr.appendChild(el('td', v)); });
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
      show([el('p', result.message)]);
      return;
    }
    var nodes = [summaryList(result.summary)];
    if (result.errors.length === 0) {
      nodes.push(el('p', result.message, 'success'));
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
      show([el('p', check.message)]);
      return;
    }
    show([el('p', 'Checking file…')]);
    var reader = new FileReader();
    reader.onload = function () {
      if (mine === latest) { render(InvoiceCsv.validateCsv(String(reader.result))); }
    };
    reader.onerror = function () {
      if (mine === latest) { show([el('p', 'The file could not be read.')]); }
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
