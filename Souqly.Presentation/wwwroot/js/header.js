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
  async function loadMiniCart() {
    var badge = document.getElementById('mini-cart-badge');
    var body = document.getElementById('mini-cart-body');
    try {
      var res = await fetch('/cart/summary', { credentials: 'same-origin' });
      if (!res.ok) return;
      var data = await res.json();
      if (badge) badge.textContent = String(data.count || 0);
      if (!body) return;
      if (!data.items || !data.items.length) {
        body.innerHTML = '<div class="text-center py-12 space-y-3"><p class="font-editorial text-xl">Basket is empty</p><p class="text-[var(--text-muted)]">Add a piece from the shop to see it here.</p><a href="/Catalog" onclick="closeMiniCart()" class="inline-block px-5 py-2 rounded-full bg-[#66160a] text-white font-bold">Browse Crafts</a></div>';
        return;
      }
      body.replaceChildren();
      data.items.forEach(function (item) {
        var row = document.createElement('div');
        row.className = 'p-3 rounded-2xl border border-[var(--border-sand)] flex items-center gap-3';

        if (item.productImage) {
          var img = document.createElement('img');
          img.src = item.productImage;
          img.alt = item.productName || 'Product';
          img.loading = 'lazy';
          img.className = 'w-12 h-14 rounded-xl object-cover border border-[var(--border-sand)] shrink-0';
          row.appendChild(img);
        }

        var info = document.createElement('div');
        info.className = 'min-w-0 flex-1';
        var name = document.createElement('strong');
        name.className = 'block truncate';
        name.textContent = item.productName;
        var meta = document.createElement('span');
        meta.className = 'text-[11px] text-[var(--text-muted)]';
        meta.textContent = item.quantity + ' × ' + Number(item.unitPrice).toFixed(2) + ' EGP';
        info.append(name, meta);

        var right = document.createElement('div');
        right.className = 'shrink-0 flex flex-col items-end gap-1';
        var sub = document.createElement('strong');
        sub.className = 'text-[var(--accent-terracotta)]';
        sub.textContent = Number(item.subtotal).toFixed(2) + ' EGP';
        var remove = document.createElement('button');
        remove.type = 'button';
        remove.className = 'inline-flex items-center gap-1.5 px-3 py-1.5 rounded-full border border-[var(--border-sand)] text-[11px] font-semibold text-[var(--text-secondary)] hover:bg-[#66160a] hover:text-white hover:border-[#66160a] transition-colors';
        remove.setAttribute('aria-label', 'Remove ' + (item.productName || 'item') + ' from basket');
        remove.innerHTML = '<svg width="12" height="12" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" aria-hidden="true"><path stroke-linecap="round" d="M6 6l12 12M18 6L6 18"/></svg><span>Remove</span>';
        remove.addEventListener('click', function () { removeMiniCartItem(item.productId); });
        right.append(sub, remove);

        row.append(info, right);
        body.appendChild(row);
      });
    } catch (_) { }
  }

  async function removeMiniCartItem(productId) {
    try {
      var token = document.querySelector('input[name="__RequestVerificationToken"]');
      var fd = new FormData();
      fd.append('productId', productId);
      if (token) fd.append('__RequestVerificationToken', token.value);

      var res = await fetch('/cart/remove', {
        method: 'POST',
        credentials: 'same-origin',
        body: fd,
        headers: { 'X-Requested-With': 'XMLHttpRequest', 'Accept': 'application/json' }
      });
      if (res.ok) {
        await loadMiniCart();
        // Keep the full basket page in sync when it is the page being viewed.
        if (window.location.pathname.toLowerCase().indexOf('/cart') === 0) {
          window.location.reload();
        }
      }
    } catch (_) { }
  }
  window.removeMiniCartItem = removeMiniCartItem;
  document.addEventListener('DOMContentLoaded', loadMiniCart);
  window.openMiniCart = function () {
    var d = document.getElementById('mini-cart-drawer');
    if (d) {
      d.classList.remove('hidden');
      d.setAttribute('aria-hidden', 'false');
      loadMiniCart();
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
