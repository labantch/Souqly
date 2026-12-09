(function () {
  function toggleTheme() {
    var root = document.documentElement;
    var isDark = root.classList.toggle('dark');
    document.cookie = 'souqly-theme=' + (isDark ? 'dark' : 'light') + ';path=/;max-age=31536000;SameSite=Lax';
  }
  window.toggleTheme = toggleTheme;
})();
