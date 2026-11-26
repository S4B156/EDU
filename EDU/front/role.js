const CURRENT_ROLE = "developer";

const ROLE_LABELS = {
  tester: "Тестировщик",
  developer: "Разработчик",
  manager: "Менеджер",
};

document.body.dataset.role = CURRENT_ROLE;

const roleLabelEl = document.getElementById("roleLabel");
if (roleLabelEl && ROLE_LABELS[CURRENT_ROLE]) {
  roleLabelEl.textContent = ROLE_LABELS[CURRENT_ROLE];
}

document.querySelectorAll("[data-edit]").forEach((el) => {
  const allowed = el.dataset.edit.split(/\s+/);
  el.disabled = !allowed.includes(CURRENT_ROLE);
});

const btnRework = document.getElementById("btnRework");
const btnClose = document.getElementById("btnClose");
if (btnRework && btnClose) {
  const isTester = CURRENT_ROLE === "tester";
  btnRework.disabled = !isTester;
  btnClose.disabled = !isTester;
  btnRework.classList.toggle("button-primary", isTester);
}

const statusButtons = document.querySelectorAll("#statusGrid .status-option");
statusButtons.forEach((btn, index) => {
  btn.classList.remove("is-active");
  btn.disabled = true;
  if (CURRENT_ROLE === "tester") {
    btn.disabled = false;
    if (index === 2) btn.classList.add("is-active");
  } else if (CURRENT_ROLE === "developer") {
    if (index === 1 || index === 2) btn.disabled = false;
    if (index === 1) btn.classList.add("is-active");
  }
});
