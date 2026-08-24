window.Html5Qrcode = function () {
  this.isScanning = false;
};
window.Html5Qrcode.prototype.start = function () {
  return Promise.reject(new Error("QR scanner library could not be loaded in this environment. Enter the ticket number manually."));
};
window.Html5Qrcode.prototype.stop = function () { this.isScanning = false; return Promise.resolve(); };
