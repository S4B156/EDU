(async () => {
  if (!window.EduApi || !EduApi.storage.hasSession()) {
    window.location.replace('login.html');
    return;
  }

  function getInitials(name) {
    const parts = (name || '').trim().split(/\s+/).filter(Boolean);
    if (parts.length >= 2) {
      return (parts[0][0] + parts[1][0]).toUpperCase();
    }
    return (parts[0] || '?').slice(0, 2).toUpperCase();
  }

  const logoutBtn = document.getElementById('logoutBtn');
  if (logoutBtn) {
    logoutBtn.addEventListener('click', async () => {
      logoutBtn.disabled = true;
      await EduApi.logout();
      window.location.replace('login.html');
    });
  }

  try {
    const user = await EduApi.me();
    window.currentUser = user;

    const nameEl = document.querySelector('.profile-name');
    const avatarEl = document.querySelector('.profile .avatar');
    if (nameEl) nameEl.textContent = user.name;
    if (avatarEl) avatarEl.textContent = getInitials(user.name);
  } catch (err) {
    if (err instanceof EduApi.ApiError && err.status === 401) {
      EduApi.storage.clear();
      window.location.replace('login.html');
    }
  }
})();