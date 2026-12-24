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

  var NUMBER_COLUMNS = ['net', 'vat', 'total'];
  var NUMBER_PATTERN = /^-?\d+(\.\d+)?$/;

  function requiredFieldErrors(row) {
    return REQUIRED_COLUMNS.filter(function (col) { return row[col] === ''; }).map(function (col) {
      return { rule: RULES[0], message: "Required field '" + col + "' is empty." };
    });
  }

  function isLeapYear(y) {
    return (y % 4 === 0 && y % 100 !== 0) || y % 400 === 0;
  }

  function isCalendarDate(value) {
    if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return false;
    var year = Number(value.slice(0, 4));
    var month = Number(value.slice(5, 7));
    var day = Number(value.slice(8, 10));
    if (month < 1 || month > 12) return false;
    var days = [31, isLeapYear(year) ? 29 : 28, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31][month - 1];
    return day >= 1 && day <= days;
  }

  function dateErrors(row) {
    if (row.date === '' || isCalendarDate(row.date)) return [];
    return [{ rule: RULES[2], message: "Date '" + row.date + "' is not a valid date in YYYY-MM-DD format." }];
  }

  function numericErrors(row) {
    return NUMBER_COLUMNS.filter(function (col) {
      return row[col] !== '' && !NUMBER_PATTERN.test(row[col]);
    }).map(function (col) {
      return { rule: RULES[3], message: "Value '" + row[col] + "' in column '" + col + "' is not a valid number." };
    });
  }

  function decimalsOf(value) {
    var dot = value.indexOf('.');
    return dot < 0 ? 0 : value.length - dot - 1;
  }

  // A valid decimal string as a BigInt of (value * 10^decimals).
  function scaled(value, decimals) {
    var negative = value.charAt(0) === '-';
    var parts = value.replace('-', '').split('.');
    var frac = parts.length > 1 ? parts[1] : '';
    while (frac.length < decimals) frac += '0';
    var n = BigInt(parts[0] + frac);
    return negative ? -n : n;
  }

  function formatScaled(n, decimals) {
    var digits = (n < 0n ? -n : n).toString();
    while (digits.length < decimals + 1) digits = '0' + digits;
    var cut = digits.length - decimals;
    return (n < 0n ? '-' : '') + digits.slice(0, cut) + '.' + digits.slice(cut);
  }

  function totalsErrors(row) {
    var allValid = NUMBER_COLUMNS.every(function (col) { return NUMBER_PATTERN.test(row[col]); });
    if (!allValid) return [];
    var d = Math.max(2, decimalsOf(row.net), decimalsOf(row.vat), decimalsOf(row.total));
    var sum = scaled(row.net, d) + scaled(row.vat, d);
    var total = scaled(row.total, d);
    var diff = sum > total ? sum - total : total - sum;
    var allowed = 10n ** BigInt(d - 2);
    if (diff <= allowed) return [];
    return [{
      rule: RULES[4],
      message: 'net + vat = ' + formatScaled(sum, d) + ' but total is ' + formatScaled(total, d) +
        ' (difference ' + formatScaled(diff, d) + ', allowed 0.01).'
    }];
  }

  // Maps each non-empty trimmed invoice number (case-sensitive) to the row numbers that have it (A-08).
  function rowsByInvoiceNumber(rows) {
    var byNumber = Object.create(null);
    rows.forEach(function (row) {
      if (row.invoice_number === '') return;
      (byNumber[row.invoice_number] = byNumber[row.invoice_number] || []).push(row.line);
    });
    return byNumber;
  }

  function duplicateErrors(row, byNumber) {
    var others = (byNumber[row.invoice_number] || []).filter(function (line) { return line !== row.line; });
    if (row.invoice_number === '' || others.length === 0) return [];
    var where = others.length === 1 ? 'row ' + others[0] : 'rows ' + others.join(', ');
    return [{ rule: RULES[1], message: "Invoice number '" + row.invoice_number + "' also appears in " + where + '.' }];
  }

  // Per-row checks, in rule order. Each is function (row, byNumber) -> array of { rule, message }.
  var ROW_CHECKS = [requiredFieldErrors, duplicateErrors, dateErrors, numericErrors, totalsErrors];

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
    var rows = records.map(function (record) { return rowOf(record, index); });
    var byNumber = rowsByInvoiceNumber(rows);
    rows.forEach(function (row) {
      ROW_CHECKS.forEach(function (check) {
        check(row, byNumber).forEach(function (e) {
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
