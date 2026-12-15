(function () {
  function toggleMobileMenu() {
    var d = document.getElementById('mobile-nav-drawer');
    if (d) d.classList.toggle('hidden');
  }
  var notificationsLoaded = false;
  async function loadNotifications() {
    var dropdown = document.getElementById('notif-dropdown');
    var list = document.getElementById('notif-items');
    var badge = document.getElementById('notif-badge');
    if (!dropdown || !list) return;
    try {
      var response = await fetch(dropdown.dataset.notifEndpoint || '/notifications', { credentials: 'same-origin' });
      if (!response.ok) throw new Error('Could not load notifications');
      var items = await response.json();
      list.replaceChildren();
      var unread = items.filter(function (item) { return !item.isRead; }).length;
      if (badge) {
        badge.textContent = unread > 9 ? '9+' : String(unread);
        badge.classList.toggle('hidden', unread === 0);
      }
      if (!items.length) {
        var empty = document.createElement('div');
        empty.className = 'p-3 text-center text-[var(--text-muted)]';
        empty.textContent = 'No notifications yet';
        list.appendChild(empty);
      }
      items.forEach(function (item) {
        var row = document.createElement('div');
        row.className = 'p-3 rounded-2xl border border-[var(--border-sand)] space-y-1';
        var title = document.createElement('strong');
        title.textContent = item.title;
        var message = document.createElement('p');
        message.className = 'text-[var(--text-secondary)]';
        message.textContent = item.message;
        var meta = document.createElement('div');
        meta.className = 'flex justify-between items-center text-[10px] text-[var(--text-muted)]';
        var time = document.createElement('span');
        time.textContent = new Date(item.createdAt).toLocaleString();
        meta.appendChild(time);
        if (!item.isRead) {
          var read = document.createElement('button');
          read.type = 'button'; read.className = 'font-semibold text-[var(--accent-terracotta)]';
          read.textContent = 'Mark as read';
          read.addEventListener('click', async function () {
            var token = dropdown.querySelector('input[name="__RequestVerificationToken"]');
            var result = await fetch('/notifications/' + encodeURIComponent(item.id) + '/read', {
              method: 'POST', credentials: 'same-origin',
              headers: { 'RequestVerificationToken': token ? token.value : '' }
            });
            if (result.ok) { notificationsLoaded = false; await loadNotifications(); }
          });
          meta.appendChild(read);
        }
        row.append(title, message, meta);
        list.appendChild(row);
      });
      notificationsLoaded = true;
    } catch (_) {
      list.textContent = 'Notifications are temporarily unavailable.';
    }
  }
  function toggleNotifDropdown() {
    var d = document.getElementById('notif-dropdown');
    if (d) {
      d.classList.toggle('hidden');
      if (!d.classList.contains('hidden') && !notificationsLoaded) loadNotifications();
    }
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
