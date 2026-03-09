// Auto-dismiss alerts after 5 seconds
document.addEventListener('DOMContentLoaded', function () {
  document.querySelectorAll('.alert-dismissible').forEach(function (el) {
    setTimeout(function () {
      var bsAlert = bootstrap.Alert.getOrCreateInstance(el);
      if (bsAlert) bsAlert.close();
    }, 5000);
  });

  // Add CSRF token to all fetch POST calls automatically
  var token = document.querySelector('input[name="__RequestVerificationToken"]')?.value;
  var _fetch = window.fetch;
  window.fetch = function (url, opts) {
    if (opts && opts.method && opts.method.toUpperCase() === 'POST' && token) {
      opts.headers = opts.headers || {};
      opts.headers['RequestVerificationToken'] = token;
    }
    return _fetch(url, opts);
  };
});
