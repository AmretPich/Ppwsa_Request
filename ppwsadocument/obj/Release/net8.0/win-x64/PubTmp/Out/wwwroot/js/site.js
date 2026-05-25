// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

(() => {
  const storageKey = "ppwsadocument.sidebarCollapsed";

  const applySidebarState = () => {
    const isCollapsed = localStorage.getItem(storageKey) === "1";
    document.body.classList.toggle("sidebar-collapsed", isCollapsed);
  };

  document.addEventListener("DOMContentLoaded", () => {
    applySidebarState();

    const toggleBtn = document.getElementById("sidebarToggle");
    if (toggleBtn) {
      toggleBtn.addEventListener("click", () => {
        const next = document.body.classList.toggle("sidebar-collapsed");
        localStorage.setItem(storageKey, next ? "1" : "0");
      });
    }

    const toastEl = document.getElementById("appSuccessToast");
    if (toastEl && window.bootstrap?.Toast) {
      const toast = new window.bootstrap.Toast(toastEl);
      toast.show();
    }
  });
})();
