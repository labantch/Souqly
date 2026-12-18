// Add-to-basket behaviour: stays on the page, shows feedback and refreshes the badge.
// Falls back to a normal form post when JavaScript is unavailable.
(function () {
  function toast(message, isError) {
    var host = document.getElementById('cart-toast-host');
    if (!host) {
      host = document.createElement('div');
      host.id = 'cart-toast-host';
      host.className = 'fixed bottom-5 inset-x-0 z-[60] flex flex-col items-center gap-2 pointer-events-none px-4';
      document.body.appendChild(host);
    }
    var el = document.createElement('div');
    el.className = 'pointer-events-auto max-w-md px-5 py-3 rounded-full shadow-xl text-xs font-semibold ' +
      (isError ? 'bg-[#66160a] text-white' : 'bg-[#2B1D19] text-[#FFFDFA]');
    el.setAttribute('role', 'status');
    el.textContent = message;
    host.appendChild(el);
    setTimeout(function () { el.remove(); }, 3200);
  }

  async function refreshBadge() {
    try {
      var res = await fetch('/cart/summary', {
        credentials: 'same-origin',
        headers: { 'Accept': 'application/json' }
      });
      if (!res.ok) return;
      var data = await res.json();
      var badge = document.getElementById('mini-cart-badge');
      if (badge) badge.textContent = String(data.count || 0);
    } catch (_) { /* badge is cosmetic */ }
  }

  // On the basket page, changing a quantity updates the basket immediately.
  document.addEventListener('change', function (event) {
    var input = event.target;
    if (!(input instanceof HTMLInputElement) || input.name !== 'quantity') return;

    var form = input.closest('form');
    if (!form) return;

    var action = (form.getAttribute('action') || '').toLowerCase();
    if (action.indexOf('cart/update') === -1) return;

    if (typeof form.requestSubmit === 'function') form.requestSubmit();
    else form.submit();
  });

  document.addEventListener('submit', async function (event) {
    var form = event.target;
    if (!(form instanceof HTMLFormElement)) return;

    var action = form.getAttribute('action') || '';
    if (action.toLowerCase().indexOf('cart/add') === -1) return;

    event.preventDefault();

    var button = form.querySelector('button[type="submit"]');
    var wasDisabled = button ? button.disabled : false;
    if (button) button.disabled = true;

    try {
      var res = await fetch(form.action, {
        method: 'POST',
        body: new FormData(form),
        credentials: 'same-origin',
        headers: { 'X-Requested-With': 'XMLHttpRequest', 'Accept': 'application/json' }
      });

      var data = await res.json().catch(function () { return {}; });

      if (!res.ok || data.success === false) {
        toast(data.message || 'Could not add this item.', true);
        return;
      }

      await refreshBadge();

      // From a grid card: open the product page so the shopper sees what they added.
      var afterAddUrl = form.getAttribute('data-after-add-url');
      if (afterAddUrl) {
        window.location.assign(afterAddUrl);
        return;
      }

      // On the product page: show the basket panel with the product in it.
      var isProductPage = !!form.querySelector('#quantity');
      if (isProductPage && typeof window.openMiniCart === 'function') {
        window.openMiniCart();
      } else {
        toast(data.message === 'Item added to cart' ? 'Added to basket' : (data.message || 'Added to basket'));
      }
    } catch (_) {
      toast('Could not add this item. Check your connection and try again.', true);
    } finally {
      if (button) button.disabled = wasDisabled;
    }
  });
})();
