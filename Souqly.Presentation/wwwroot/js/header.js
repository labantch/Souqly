(function () {
  function toggleMobileMenu() {
    var d = document.getElementById('mobile-nav-drawer');
    if (d) d.classList.toggle('hidden');
  }
  function toggleNotifDropdown() {
    var d = document.getElementById('notif-dropdown');
    if (d) d.classList.toggle('hidden');
  }
  document.addEventListener('click', function (e) {
    var dd = document.getElementById('notif-dropdown');
    var btn = e.target.closest('[data-notif-toggle]');
    if (dd && !dd.contains(e.target) && !btn) dd.classList.add('hidden');
  });
  window.toggleMobileMenu = toggleMobileMenu;
  window.toggleNotifDropdown = toggleNotifDropdown;
})();

(function () {
  window.openMiniCart = function () {
    var d = document.getElementById('mini-cart-drawer');
    if (d) {
      d.classList.remove('hidden');
      d.setAttribute('aria-hidden', 'false');
    }
  };
  window.closeMiniCart = function () {
    var d = document.getElementById('mini-cart-drawer');
    if (d) {
      d.classList.add('hidden');
      d.setAttribute('aria-hidden', 'true');
    }
  };
})();
