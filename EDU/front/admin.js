(() => {
  const state = {
    projects: [],
    selectedProjectId: '',
    selectedProjectDetails: null,
  };

  const els = {
    alert: () => document.getElementById('adminAlert'),
    projectsCount: () => document.getElementById('projectsCount'),
    projectsTbody: () => document.getElementById('projectsTableBody'),
    createProjectForm: () => document.getElementById('createProjectForm'),
    projectName: () => document.getElementById('projectName'),
    projectDescription: () => document.getElementById('projectDescription'),
    projectRepoUrl: () => document.getElementById('projectRepoUrl'),
    activeProjectSelect: () => document.getElementById('activeProjectSelect'),

    releasesCount: () => document.getElementById('releasesCount'),
    releasesTbody: () => document.getElementById('releasesTableBody'),
    createReleaseForm: () => document.getElementById('createReleaseForm'),
    releaseVersion: () => document.getElementById('releaseVersion'),
    releaseDescription: () => document.getElementById('releaseDescription'),
    releaseDate: () => document.getElementById('releaseDate'),

    membersCount: () => document.getElementById('membersCount'),
    membersTbody: () => document.getElementById('membersTableBody'),
    addMemberForm: () => document.getElementById('addMemberForm'),
    memberUserId: () => document.getElementById('memberUserId'),
    fillMyIdBtn: () => document.getElementById('fillMyIdBtn'),
  };

  function escapeHtml(value) {
    return String(value ?? '')
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#039;');
  }

  function formatDate(value) {
    if (!value) return '—';
    const parts = String(value).split('T')[0].split('-');
    if (parts.length === 3) {
      return `${parts[2]}.${parts[1]}.${parts[0]}`;
    }
    return escapeHtml(value);
  }

  function showAlert(message, type = 'error') {
    const box = els.alert();
    if (!box) return;
    if (!message) {
      box.style.display = 'none';
      box.textContent = '';
      return;
    }

    const isSuccess = type === 'success';
    box.style.display = 'block';
    box.style.background = isSuccess ? '#ecfdf5' : '#fef2f2';
    box.style.color = isSuccess ? '#065f46' : '#b91c1c';
    box.style.borderColor = isSuccess ? '#a7f3d0' : '#fecaca';
    box.textContent = message;
  }

  function normalizeRoleCode(role) {
    if (typeof role === 'number') return role;
    const str = String(role ?? '').toLowerCase();
    if (str === '0' || str === 'tester') return 0;
    if (str === '1' || str === 'developer') return 1;
    if (str === '2' || str === 'manager') return 2;
    return -1;
  }

  function renderProjects() {
    const tbody = els.projectsTbody();
    const countEl = els.projectsCount();
    const select = els.activeProjectSelect();

    if (countEl) {
      countEl.textContent = `${state.projects.length} записей`;
    }

    if (select) {
      if (state.projects.length === 0) {
        select.innerHTML = '<option value="">Нет доступных ПО — создайте первое выше</option>';
      } else {
        select.innerHTML = state.projects
          .map((p) => {
            const selected = String(p.id) === String(state.selectedProjectId) ? 'selected' : '';
            const suffix = p.archived ? ' (в архиве)' : '';
            return `<option value="${escapeHtml(p.id)}" ${selected}>${escapeHtml(p.name)}${suffix}</option>`;
          })
          .join('');
      }
    }

    if (!tbody) return;
    if (state.projects.length === 0) {
      tbody.innerHTML = `
        <tr>
          <td colspan="5" style="text-align: center; padding: 20px; color: var(--muted, #6b7280);">
            Пока нет ни одного ПО. Заполните форму выше, чтобы создать первое.
          </td>
        </tr>
      `;
      return;
    }

    tbody.innerHTML = state.projects
      .map((p) => {
        const isSelected = String(p.id) === String(state.selectedProjectId);
        const statusBadge = p.archived
          ? '<span class="badge badge-warning">В архиве</span>'
          : '<span class="badge badge-success">Активно</span>';
        const archiveActionLabel = p.archived ? 'Разархивировать' : 'В архив';
        const archiveActionType = p.archived ? 'unarchive' : 'archive';

        return `
          <tr style="${isSelected ? 'background: rgba(79, 70, 229, 0.04);' : ''}">
            <td>
              <button type="button" class="button" data-select-project="${escapeHtml(p.id)}" style="font-weight: 600;">
                ${escapeHtml(p.name)}
              </button>
            </td>
            <td>${escapeHtml(p.description || '—')}</td>
            <td>${escapeHtml(p.membersCount ?? 0)} / ${escapeHtml(p.bugsCount ?? 0)}</td>
            <td>${statusBadge}</td>
            <td style="text-align: right;">
              <button class="link-danger" type="button" data-archive-project="${escapeHtml(p.id)}" data-archive-action="${archiveActionType}">
                ${archiveActionLabel}
              </button>
            </td>
          </tr>
        `;
      })
      .join('');
  }

  function renderReleases() {
    const tbody = els.releasesTbody();
    const countEl = els.releasesCount();
    const releases = state.selectedProjectDetails?.releases ?? [];

    if (countEl) {
      countEl.textContent = `${releases.length} записей`;
    }
    if (!tbody) return;

    if (!state.selectedProjectId) {
      tbody.innerHTML = `
        <tr>
          <td colspan="3" style="text-align: center; padding: 20px; color: var(--muted, #6b7280);">
            Выберите или создайте ПО выше
          </td>
        </tr>
      `;
      return;
    }

    if (releases.length === 0) {
      tbody.innerHTML = `
        <tr>
          <td colspan="3" style="text-align: center; padding: 20px; color: var(--muted, #6b7280);">
            В выбранном ПО пока нет релизов
          </td>
        </tr>
      `;
      return;
    }

    tbody.innerHTML = releases
      .map(
        (r) => `
          <tr>
            <td><strong>${escapeHtml(r.version)}</strong></td>
            <td>${escapeHtml(r.description || '—')}</td>
            <td>${formatDate(r.releaseDate)}</td>
          </tr>
        `
      )
      .join('');
  }

  function renderMembers() {
    const tbody = els.membersTbody();
    const countEl = els.membersCount();
    const members = state.selectedProjectDetails?.members ?? [];

    if (countEl) {
      countEl.textContent = `${members.length} участников`;
    }
    if (!tbody) return;

    if (!state.selectedProjectId || members.length === 0) {
      tbody.innerHTML = `
        <tr>
          <td colspan="4" style="text-align: center; padding: 20px; color: var(--muted, #6b7280);">
            Нет участников для отображения
          </td>
        </tr>
      `;
      return;
    }

    tbody.innerHTML = members
      .map((m) => {
        const codes = new Set((m.roles || []).map(normalizeRoleCode));
        const uid = escapeHtml(m.userId);
        return `
          <tr data-member-row="${uid}">
            <td><strong>${escapeHtml(m.name || 'Пользователь')}</strong></td>
            <td>${escapeHtml(m.email || m.userId)}</td>
            <td>
              <div style="display: flex; gap: 12px; flex-wrap: wrap;">
                <label style="display: inline-flex; align-items: center; gap: 4px;">
                  <input type="checkbox" data-role-val="0" ${codes.has(0) ? 'checked' : ''}> Тестировщик
                </label>
                <label style="display: inline-flex; align-items: center; gap: 4px;">
                  <input type="checkbox" data-role-val="1" ${codes.has(1) ? 'checked' : ''}> Разработчик
                </label>
                <label style="display: inline-flex; align-items: center; gap: 4px;">
                  <input type="checkbox" data-role-val="2" ${codes.has(2) ? 'checked' : ''}> Менеджер
                </label>
              </div>
            </td>
            <td style="text-align: right; white-space: nowrap;">
              <button class="button" type="button" data-save-roles="${uid}">Сохранить роли</button>
              <button class="link-danger" type="button" data-remove-member="${uid}" style="margin-left: 8px;">✕ Удалить</button>
            </td>
          </tr>
        `;
      })
      .join('');
  }

  async function loadProjectDetails(projectId) {
    state.selectedProjectId = projectId || '';
    if (!projectId) {
      state.selectedProjectDetails = null;
      renderReleases();
      renderMembers();
      return;
    }

    try {
      const details = await EduApi.request(`/api/projects/${encodeURIComponent(projectId)}`);
      state.selectedProjectDetails = details;
      renderProjects();
      renderReleases();
      renderMembers();
    } catch (err) {
      showAlert(`Не удалось загрузить данные ПО: ${err.message}`);
    }
  }

  async function loadProjects(preferredId = null) {
    try {
      const list = await EduApi.request('/api/projects?includeArchived=true');
      state.projects = Array.isArray(list) ? list : [];

      const targetId =
        preferredId ||
        (state.projects.some((p) => String(p.id) === String(state.selectedProjectId))
          ? state.selectedProjectId
          : state.projects[0]?.id || '');

      state.selectedProjectId = targetId;
      renderProjects();
      await loadProjectDetails(targetId);
    } catch (err) {
      showAlert(`Не удалось загрузить список ПО: ${err.message}`);
    }
  }

  async function handleCreateProject(e) {
    e.preventDefault();
    showAlert('');

    const name = els.projectName()?.value.trim();
    const description = els.projectDescription()?.value.trim();
    const repositoryUrl = els.projectRepoUrl()?.value.trim() || null;

    if (!name || !description) {
      return showAlert('Укажите название и описание ПО.');
    }

    try {
      const created = await EduApi.request('/api/projects', {
        method: 'POST',
        body: JSON.stringify({ name, description, repositoryUrl }),
      });

      els.createProjectForm()?.reset();
      showAlert(`ПО «${name}» успешно создано.`, 'success');
      await loadProjects(created?.id);
      if (typeof window.refreshUserRoles === 'function') {
        await window.refreshUserRoles();
      }
    } catch (err) {
      showAlert(`Ошибка создания ПО: ${err.message}`);
    }
  }

  async function handleCreateRelease(e) {
    e.preventDefault();
    showAlert('');

    if (!state.selectedProjectId) {
      return showAlert('Сначала создайте или выберите ПО.');
    }

    const version = els.releaseVersion()?.value.trim();
    const description = els.releaseDescription()?.value.trim() || '';
    const releaseDate = els.releaseDate()?.value || null;

    if (!version) {
      return showAlert('Укажите версию релиза.');
    }

    try {
      await EduApi.request(`/api/projects/${encodeURIComponent(state.selectedProjectId)}/releases`, {
        method: 'POST',
        body: JSON.stringify({ version, description, releaseDate }),
      });

      els.createReleaseForm()?.reset();
      showAlert(`Релиз ${version} добавлен.`, 'success');
      await loadProjectDetails(state.selectedProjectId);
    } catch (err) {
      showAlert(`Ошибка добавления релиза: ${err.message}`);
    }
  }

  async function handleAddMember(e) {
    e.preventDefault();
    showAlert('');

    if (!state.selectedProjectId) {
      return showAlert('Сначала выберите ПО.');
    }

    const userId = els.memberUserId()?.value.trim();
    const roles = Array.from(document.querySelectorAll('input[name="newMemberRole"]:checked')).map((cb) =>
      Number(cb.value)
    );

    if (!userId) {
      return showAlert('Введите User ID пользователя.');
    }
    if (roles.length === 0) {
      return showAlert('Выберите хотя бы одну роль для участника.');
    }

    try {
      await EduApi.request(`/api/projects/${encodeURIComponent(state.selectedProjectId)}/members`, {
        method: 'POST',
        body: JSON.stringify({ userId, roles }),
      });

      els.addMemberForm()?.reset();
      showAlert('Участник добавлен в ПО.', 'success');
      await loadProjects(state.selectedProjectId);
    } catch (err) {
      showAlert(`Ошибка добавления участника: ${err.message}`);
    }
  }

  function bindEvents() {
    els.createProjectForm()?.addEventListener('submit', handleCreateProject);
    els.createReleaseForm()?.addEventListener('submit', handleCreateRelease);
    els.addMemberForm()?.addEventListener('submit', handleAddMember);

    els.activeProjectSelect()?.addEventListener('change', (e) => {
      loadProjectDetails(e.target.value);
    });

    els.fillMyIdBtn()?.addEventListener('click', async () => {
      try {
        const me = window.currentUser || (await EduApi.me());
        if (me?.id && els.memberUserId()) {
          els.memberUserId().value = me.id;
        }
      } catch (err) {
        showAlert(`Не удалось получить ваш ID: ${err.message}`);
      }
    });

    els.projectsTbody()?.addEventListener('click', async (e) => {
      const selectBtn = e.target.closest('[data-select-project]');
      if (selectBtn) {
        await loadProjectDetails(selectBtn.dataset.selectProject);
        return;
      }

      const archiveBtn = e.target.closest('[data-archive-project]');
      if (archiveBtn) {
        const id = archiveBtn.dataset.archiveProject;
        const action = archiveBtn.dataset.archiveAction;
        try {
          await EduApi.request(`/api/projects/${encodeURIComponent(id)}/${action}`, {
            method: 'POST',
          });
          showAlert(action === 'archive' ? 'ПО перенесено в архив.' : 'ПО восстановлено из архива.', 'success');
          await loadProjects(id);
        } catch (err) {
          showAlert(`Ошибка изменения статуса ПО: ${err.message}`);
        }
      }
    });

    els.membersTbody()?.addEventListener('click', async (e) => {
      const saveBtn = e.target.closest('[data-save-roles]');
      if (saveBtn) {
        const userId = saveBtn.dataset.saveRoles;
        const row = saveBtn.closest('tr');
        const roles = Array.from(row.querySelectorAll('input[data-role-val]:checked')).map((cb) =>
          Number(cb.dataset.roleVal)
        );

        if (roles.length === 0) {
          return showAlert('У участника должна остаться хотя бы одна роль.');
        }

        try {
          await EduApi.request(
            `/api/projects/${encodeURIComponent(state.selectedProjectId)}/members/${encodeURIComponent(userId)}/roles`,
            {
              method: 'PUT',
              body: JSON.stringify({ roles }),
            }
          );
          showAlert('Роли участника обновлены.', 'success');
          await loadProjectDetails(state.selectedProjectId);
          if (typeof window.refreshUserRoles === 'function') {
            await window.refreshUserRoles();
          }
        } catch (err) {
          showAlert(`Ошибка сохранения ролей: ${err.message}`);
        }
        return;
      }

      const removeBtn = e.target.closest('[data-remove-member]');
      if (removeBtn) {
        const userId = removeBtn.dataset.removeMember;
        try {
          await EduApi.request(
            `/api/projects/${encodeURIComponent(state.selectedProjectId)}/members/${encodeURIComponent(userId)}`,
            {
              method: 'DELETE',
            }
          );
          showAlert('Участник удалён из ПО.', 'success');
          await loadProjects(state.selectedProjectId);
        } catch (err) {
          showAlert(`Ошибка удаления участника: ${err.message}`);
        }
      }
    });
  }

  document.addEventListener('DOMContentLoaded', async () => {
    bindEvents();
    await loadProjects();
  });
})();