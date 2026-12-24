/*
 * Invoice CSV validator: a classic script (no modules). It sets one global, InvoiceCsv.
 *
 * InvoiceCsv.RULES            the five rule names in rule order
 * InvoiceCsv.REQUIRED_COLUMNS the six required columns in AC-02 order
 * InvoiceCsv.checkFile(name, size) -> { ok: true } | { ok: false, message }
 * InvoiceCsv.parseCsv(text)        -> { ok: true, records: [{ line, values }] } | { ok: false, message }
 * InvoiceCsv.validateCsv(text)     -> {
 *     status: 'file-error' | 'empty' | 'header-only' | 'checked',
 *     message: string | null,   // checked: 'All <n> rows are valid.' without errors, else null
 *     summary: { totalRows, validRows, rowsWithErrors, perRule: { <all five rule names>: n } } | null,
 *     errors: [{ row, invoiceNumber, rule, message }]   // sorted by row, then rule order
 * }
 * Results that are not 'checked' have summary null and errors [].
 */
(function () {
  'use strict';

  var RULES = ['Required field', 'Duplicate invoice number', 'Date format', 'Numeric value', 'Totals check'];
  var REQUIRED_COLUMNS = ['invoice_number', 'vendor', 'date', 'net', 'vat', 'total'];
  var MAX_FILE_BYTES = 10485760;

  // Per-row checks, in rule order. Each is function (row) -> array of { rule, message }.
  var ROW_CHECKS = [];

  function checkFile(name, size) {
    if (!/\.csv$/i.test(name)) {
      return { ok: false, message: 'Only .csv files can be checked.' };
    }
    if (size > MAX_FILE_BYTES) {
      return { ok: false, message: 'The file is larger than 10 MB and was not checked.' };
    }
    return { ok: true };
  }

  // One linear pass over the text. A record's line is the file line where it starts.
  function parseCsv(text) {
    var start = text.charCodeAt(0) === 0xFEFF ? 1 : 0;
    var records = [];
    var fields = [];
    var buf = '';
    var quoted = false;
    var inQuotes = false;
    var line = 1;
    var recordLine = 1;
    var quoteLine = 0;
    var n = text.length;

    function endField() {
      fields.push(buf);
      buf = '';
    }
    function endRecord() {
      endField();
      var blank = fields.length === 1 && !quoted && fields[0].trim() === '';
      if (!blank) {
        records.push({ line: recordLine, values: fields });
      }
      fields = [];
      quoted = false;
    }

    for (var i = start; i < n; i++) {
      var c = text.charAt(i);
      if (inQuotes) {
        if (c === '"') {
          if (text.charAt(i + 1) === '"') {
            buf += '"';
            i++;
          } else {
            inQuotes = false;
          }
        } else {
          if (c === '\n') line++;
          buf += c;
        }
      } else if (c === '"' && buf === '' && !quoted) {
        inQuotes = true;
        quoted = true;
        quoteLine = line;
      } else if (c === ',') {
        endField();
      } else if (c === '\n') {
        endRecord();
        line++;
        recordLine = line;
      } else if (c !== '\r' || text.charAt(i + 1) !== '\n') {
        buf += c;
      }
    }
    if (inQuotes) {
      return {
        ok: false,
        message: 'The file could not be read: a quoted field that starts in row ' + quoteLine + ' is not closed.'
      };
    }
    if (buf !== '' || fields.length > 0 || quoted) {
      endRecord();
    }
    return { ok: true, records: records };
  }

  function result(status, message) {
    return { status: status, message: message, summary: null, errors: [] };
  }

  // Maps each required column to the index of its first occurrence in the header (A-15).
  function findColumns(headerValues) {
    var names = headerValues.map(function (v) { return v.trim().toLowerCase(); });
    var index = {};
    var missing = [];
    REQUIRED_COLUMNS.forEach(function (col) {
      var at = names.indexOf(col);
      if (at < 0) missing.push(col);
      index[col] = at;
    });
    return { index: index, missing: missing };
  }

  // The six trimmed values of a record; missing values are empty, extra values are ignored (A-04, A-06).
  function rowOf(record, index) {
    var row = { line: record.line };
    REQUIRED_COLUMNS.forEach(function (col) {
      var v = record.values[index[col]];
      row[col] = v === undefined ? '' : v.trim();
    });
    return row;
  }

  function summarize(totalRows, errors) {
    var perRule = {};
    RULES.forEach(function (r) { perRule[r] = 0; });
    var bad = {};
    errors.forEach(function (e) {
      perRule[e.rule]++;
      bad[e.row] = true;
    });
    var rowsWithErrors = Object.keys(bad).length;
    return {
      totalRows: totalRows,
      validRows: totalRows - rowsWithErrors,
      rowsWithErrors: rowsWithErrors,
      perRule: perRule
    };
  }

  // Errors sorted by row, then rule order; ties keep their original order.
  function checkRows(records, index) {
    var errors = [];
    records.forEach(function (record) {
      var row = rowOf(record, index);
      ROW_CHECKS.forEach(function (check) {
        check(row).forEach(function (e) {
          errors.push({ row: row.line, invoiceNumber: row.invoice_number, rule: e.rule, message: e.message });
        });
      });
    });
    return errors.map(function (e, i) { return { e: e, i: i }; })
      .sort(function (a, b) {
        return a.e.row - b.e.row || RULES.indexOf(a.e.rule) - RULES.indexOf(b.e.rule) || a.i - b.i;
      })
      .map(function (x) { return x.e; });
  }

  function validateCsv(text) {
    var parsed = parseCsv(text);
    if (!parsed.ok) return result('file-error', parsed.message);
    if (parsed.records.length === 0) {
      return result('empty', 'The file is empty. Choose a CSV file with a header row and at least one invoice row.');
    }
    var columns = findColumns(parsed.records[0].values);
    if (columns.missing.length > 0) {
      return result('file-error',
        'Missing required column(s): ' + columns.missing.join(', ') + '. No rows were checked.');
    }
    var data = parsed.records.slice(1);
    if (data.length === 0) return result('header-only', 'The file has a header row but no invoice rows.');

    var errors = checkRows(data, columns.index);
    return {
      status: 'checked',
      message: errors.length === 0 ? 'All ' + data.length + ' rows are valid.' : null,
      summary: summarize(data.length, errors),
      errors: errors
    };
  }

  globalThis.InvoiceCsv = {
    RULES: RULES,
    REQUIRED_COLUMNS: REQUIRED_COLUMNS,
    checkFile: checkFile,
    parseCsv: parseCsv,
    validateCsv: validateCsv
  };
})();
