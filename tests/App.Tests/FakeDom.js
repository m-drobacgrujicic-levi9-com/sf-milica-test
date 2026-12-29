// A minimal fake DOM for the page tests. Only the browser APIs the page uses.
var __fake = (function () {
  'use strict';

  function TextNode(text) { this.nodeType = 3; this.text = text; }

  function textOf(node) {
    if (node.nodeType === 3) { return node.text; }
    return node.children.map(textOf).join('');
  }

  function Element(tag, ns) {
    this.nodeType = 1;
    this.tagName = tag;
    this.namespaceURI = ns || 'http://www.w3.org/1999/xhtml';
    this.className = '';
    this.attrs = {};
    this.children = [];
    this.listeners = {};
    var self = this;
    this.classList = {
      add: function (c) { if (!self.classList.contains(c)) { self.className = (self.className + ' ' + c).trim(); } },
      remove: function (c) { self.className = self.className.split(/\s+/).filter(function (x) { return x && x !== c; }).join(' '); },
      contains: function (c) { return self.className.split(/\s+/).indexOf(c) >= 0; }
    };
  }
  Element.prototype.setAttribute = function (k, v) { this.attrs[k] = String(v); };
  Element.prototype.getAttribute = function (k) { return Object.prototype.hasOwnProperty.call(this.attrs, k) ? this.attrs[k] : null; };
  Element.prototype.appendChild = function (child) { this.children.push(child); return child; };
  Element.prototype.addEventListener = function (type, fn) {
    (this.listeners[type] = this.listeners[type] || []).push(fn);
  };
  Object.defineProperty(Element.prototype, 'textContent', {
    get: function () { return textOf(this); },
    set: function (v) { this.children = [new TextNode(String(v))]; }
  });

  var elements = {};
  ['file-input', 'drop-area', 'result'].forEach(function (id) { elements[id] = new Element(id === 'file-input' ? 'input' : 'div'); });
  elements['file-input'].files = [];
  elements['file-input'].value = '';

  globalThis.document = {
    getElementById: function (id) { return elements[id] || null; },
    createElement: function (tag) { return new Element(tag); },
    createElementNS: function (ns, tag) { return new Element(tag, ns); }
  };

  var reads = [];
  globalThis.FileReader = function () {
    this.result = null;
    this.onload = null;
    this.onerror = null;
  };
  globalThis.FileReader.prototype.readAsText = function (file, encoding) {
    reads.push({ reader: this, file: file, encoding: encoding });
  };

  var lastPreventDefault = false;
  function dispatch(el, type, extra) {
    var ev = { type: type, defaultPrevented: false, preventDefault: function () { ev.defaultPrevented = true; } };
    Object.keys(extra || {}).forEach(function (k) { ev[k] = extra[k]; });
    (el.listeners[type] || []).forEach(function (fn) { fn(ev); });
    lastPreventDefault = ev.defaultPrevented;
  }

  function dump(node) {
    if (node.nodeType === 3) { return { tag: '#text', ns: null, className: '', attrs: {}, text: node.text, children: [] }; }
    return {
      tag: node.tagName, ns: node.namespaceURI, className: node.className, attrs: node.attrs,
      text: textOf(node), children: node.children.map(dump)
    };
  }

  return {
    change: function (files) { elements['file-input'].files = files; dispatch(elements['file-input'], 'change'); },
    dragover: function () { dispatch(elements['drop-area'], 'dragover'); },
    dragleave: function () { dispatch(elements['drop-area'], 'dragleave'); },
    drop: function (files) { dispatch(elements['drop-area'], 'drop', { dataTransfer: { files: files } }); },
    finishRead: function (i, text) { var r = reads[i].reader; r.result = text; r.onload(); },
    failRead: function (i) { reads[i].reader.onerror(); },
    pendingReads: function () { return reads.length; },
    lastPreventDefault: function () { return lastPreventDefault; },
    hasDropClass: function (c) { return elements['drop-area'].classList.contains(c); },
    dumpResult: function () { return JSON.stringify(dump(elements['result'])); }
  };
}());
