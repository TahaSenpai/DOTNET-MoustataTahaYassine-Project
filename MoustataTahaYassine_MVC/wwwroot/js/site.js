// Scripts communs à toutes les pages.
(function () {
    "use strict";

    // ---------- Confirmation avant une action irréversible ----------
    // Tout <form data-confirm="Message"> ouvre la fenêtre de confirmation avant d'être envoyé.
    const modalEl = document.getElementById("modalConfirmation");
    if (modalEl && window.bootstrap) {
        const modal = new bootstrap.Modal(modalEl);
        const texte = document.getElementById("modalConfirmationTexte");
        const ok = document.getElementById("modalConfirmationOk");
        let formulaireEnAttente = null;

        document.addEventListener("submit", e => {
            const form = e.target;
            if (!(form instanceof HTMLFormElement) || !form.dataset.confirm || form.dataset.confirme === "1") return;
            e.preventDefault();
            formulaireEnAttente = form;
            texte.textContent = form.dataset.confirm;
            ok.className = "btn px-4 " + (form.dataset.confirmClass || "btn-danger");
            ok.textContent = form.dataset.confirmBouton || "Confirmer";
            modal.show();
        });

        ok.addEventListener("click", () => {
            if (!formulaireEnAttente) return;
            formulaireEnAttente.dataset.confirme = "1";
            modal.hide();
            formulaireEnAttente.requestSubmit();
        });
    }

    // ---------- Filtres qui s'appliquent dès qu'on change une liste déroulante ----------
    document.querySelectorAll("form[data-auto-submit] select").forEach(select =>
        select.addEventListener("change", () => select.form.requestSubmit()));

    // ---------- Les messages de succès disparaissent après 6 secondes ----------
    document.querySelectorAll(".alert-success.alert-dismissible").forEach(alerte =>
        setTimeout(() => window.bootstrap && bootstrap.Alert.getOrCreateInstance(alerte).close(), 6000));
})();
