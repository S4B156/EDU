(() => {
  const ROLE_NAMES = {
    0: 'tester',
    1: 'developer',
    2: 'manager',
    tester: 'tester',
    developer: 'developer',
    manager: 'manager',
  };

  const ROLE_LABELS = {
    tester: 'Тестировщик',
    developer: 'Разработчик',
    manager: 'Менеджер',
  };

  function applyRolesToLayout(rolesSet, hasNoProjects = false) {
    const effectiveRoles = new Set(rolesSet);
    if (hasNoProjects) {
      effectiveRoles.add('manager');
    }

    const primaryRole = effectiveRoles.has('manager')
      ? 'manager'
      : effectiveRoles.has('tester')
      ? 'tester'
      : 'developer';

    document.body.dataset.role = primaryRole;

    const roleLabelEl = document.getElementById('roleLabel');
    if (roleLabelEl) {
      const labels = Array.from(effectiveRoles)
        .map((r) => ROLE_LABELS[r])
        .filter(Boolean);
      roleLabelEl.textContent = labels.length > 0 ? labels.join(' / ') : ROLE_LABELS[primaryRole];
    }

    document.querySelectorAll('[data-role-only]').forEach((el) => {
      if (document.getElementById('editTicketForm')) return;

      const allowed = el.dataset.roleOnly.split(/\s+/).filter(Boolean);
      const visible = allowed.some((r) => effectiveRoles.has(r));

      if (!visible) {
        el.style.setProperty('display', 'none', 'important');
        return;
      }

      el.style.removeProperty('display');
      if (window.getComputedStyle(el).display === 'none') {
        const displayType = el.tagName === 'A' || el.tagName === 'BUTTON' ? 'inline-flex' : 'block';
        el.style.setProperty('display', displayType, 'important');
      }
    });
  }

  window.refreshUserRoles = async function refreshUserRoles() {
    if (!window.EduApi || !EduApi.storage.hasSession()) return;
    try {
      const projects = await EduApi.request('/api/projects');
      const list = Array.isArray(projects) ? projects : [];
      const rolesSet = new Set();

      list.forEach((p) => {
        (p.myRoles || []).forEach((r) => {
          const key = typeof r === 'string' ? r.toLowerCase() : r;
          const mapped = ROLE_NAMES[key];
          if (mapped) rolesSet.add(mapped);
        });
      });

      window.userProjectRoles = rolesSet;
      applyRolesToLayout(rolesSet, list.length === 0);
    } catch {
      applyRolesToLayout(new Set(['manager']), true);
    }
  };

  document.addEventListener('DOMContentLoaded', () => {
    window.refreshUserRoles();
  });
})();