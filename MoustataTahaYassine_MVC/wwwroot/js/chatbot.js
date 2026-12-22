// Widget du chatbot FormaPro.
// Envoie les questions à /Chat/Envoyer (JSON) et affiche les réponses.
// L'identifiant de la conversation est gardé dans le navigateur (localStorage)
// pour retrouver la discussion d'une page à l'autre.
(function () {
    "use strict";

    const racine = document.getElementById("chatbot");
    if (!racine) return;

    const bouton = document.getElementById("chatbotOuvrir");
    const fenetre = document.getElementById("chatbotFenetre");
    const zoneMessages = document.getElementById("chatbotMessages");
    const suggestions = document.getElementById("chatbotSuggestions");
    const formulaire = document.getElementById("chatbotForm");
    const saisie = document.getElementById("chatbotTexte");
    const nouveau = document.getElementById("chatbotNouveau");
    const jeton = racine.querySelector("input[name='__RequestVerificationToken']").value;

    // Une clé par utilisateur : on ne mélange pas les conversations de deux comptes sur le même PC.
    const cle = "formapro-conversation-" + (racine.dataset.utilisateur || "visiteur");
    let conversationId = localStorage.getItem(cle);
    let historiqueCharge = false;
    let enCours = false;

    // ---------- Ouverture / fermeture ----------
    bouton.addEventListener("click", () => {
        const ouvert = !fenetre.hidden;
        fenetre.hidden = ouvert;
        racine.classList.toggle("ouvert", !ouvert);
        bouton.setAttribute("aria-expanded", String(!ouvert));
        if (!ouvert) {
            saisie.focus();
            chargerHistorique();
        }
    });

    nouveau.addEventListener("click", () => {
        localStorage.removeItem(cle);
        conversationId = null;
        zoneMessages.querySelectorAll(".chatbot-msg:not(:first-child), .chatbot-ecrit").forEach(e => e.remove());
        suggestions.hidden = false;
        saisie.focus();
    });

    suggestions.querySelectorAll("button").forEach(b =>
        b.addEventListener("click", () => envoyer(b.textContent)));

    // Entrée = envoyer, Maj+Entrée = retour à la ligne
    saisie.addEventListener("keydown", e => {
        if (e.key === "Enter" && !e.shiftKey) {
            e.preventDefault();
            formulaire.requestSubmit();
        }
    });
    saisie.addEventListener("input", () => {
        saisie.style.height = "auto";
        saisie.style.height = Math.min(saisie.scrollHeight, 120) + "px";
    });

    formulaire.addEventListener("submit", e => {
        e.preventDefault();
        envoyer(saisie.value);
    });

    // ---------- Échanges avec le serveur ----------
    async function chargerHistorique() {
        if (historiqueCharge || !conversationId) return;
        historiqueCharge = true;
        try {
            const r = await fetch(`${racine.dataset.urlHistorique}?conversationId=${encodeURIComponent(conversationId)}`);
            const messages = r.ok ? await r.json() : [];
            if (messages.length === 0) {
                localStorage.removeItem(cle);
                conversationId = null;
                return;
            }
            suggestions.hidden = true;
            messages.forEach(m => ajouterMessage(m.role, m.contenu));
        } catch {
            /* pas d'historique : on repart d'une conversation vide */
        }
    }

    async function envoyer(texte) {
        texte = (texte || "").trim();
        if (!texte || enCours) return;

        enCours = true;
        suggestions.hidden = true;
        saisie.value = "";
        saisie.style.height = "auto";
        ajouterMessage("user", texte);
        const indicateur = ajouterIndicateur();

        try {
            const r = await fetch(racine.dataset.urlEnvoyer, {
                method: "POST",
                headers: { "Content-Type": "application/json", "RequestVerificationToken": jeton },
                body: JSON.stringify({ conversationId: conversationId, message: texte })
            });

            if (r.status === 429) {
                ajouterMessage("assistant", "Vous envoyez beaucoup de messages : patientez une minute avant de réessayer.");
                return;
            }
            if (!r.ok) {
                let erreur = "Désolé, une erreur est survenue. Réessayez dans un instant.";
                try { erreur = (await r.json()).erreur || erreur; } catch { /* réponse non JSON */ }
                ajouterMessage("assistant", erreur);
                return;
            }

            const donnees = await r.json();
            conversationId = donnees.conversationId;
            localStorage.setItem(cle, conversationId);
            ajouterMessage("assistant", donnees.reponse, donnees.source);
        } catch {
            ajouterMessage("assistant", "Impossible de joindre le serveur. Vérifiez votre connexion.");
        } finally {
            indicateur.remove();
            enCours = false;
            saisie.focus();
        }
    }

    // ---------- Affichage ----------
    function ajouterMessage(role, texte, source) {
        const bulle = document.createElement("div");
        bulle.className = "chatbot-msg " + (role === "user" ? "user" : "assistant");
        bulle.innerHTML = role === "user" ? echapper(texte).replace(/\r?\n/g, "<br>") : versHtml(texte);
        if (source === "Hors ligne") {
            bulle.insertAdjacentHTML("beforeend", '<div class="chatbot-source">Réponse automatique (mode hors ligne)</div>');
        }
        zoneMessages.appendChild(bulle);
        zoneMessages.scrollTop = zoneMessages.scrollHeight;
        return bulle;
    }

    function ajouterIndicateur() {
        const el = document.createElement("div");
        el.className = "chatbot-ecrit";
        el.innerHTML = "<span></span><span></span><span></span>";
        zoneMessages.appendChild(el);
        zoneMessages.scrollTop = zoneMessages.scrollHeight;
        return el;
    }

    function echapper(texte) {
        const div = document.createElement("div");
        div.textContent = texte;
        return div.innerHTML;
    }

    // Mini Markdown sûr : le texte est d'abord échappé, puis on ajoute seulement
    // le gras, les listes et les liens INTERNES au site (commençant par « / »).
    function versHtml(texte) {
        const lignes = echapper(texte).split(/\r?\n/);
        let html = "", dansListe = false;

        for (const ligne of lignes) {
            const puce = ligne.match(/^\s*[-•*]\s+(.*)$/);
            if (puce) {
                if (!dansListe) { html += "<ul>"; dansListe = true; }
                html += `<li>${enLigne(puce[1])}</li>`;
            } else {
                if (dansListe) { html += "</ul>"; dansListe = false; }
                if (ligne.trim()) html += `<p>${enLigne(ligne)}</p>`;
            }
        }
        if (dansListe) html += "</ul>";
        return html;
    }

    function enLigne(texte) {
        return texte
            .replace(/\*\*(.+?)\*\*/g, "<strong>$1</strong>")
            .replace(/\[([^\]]+)\]\((\/[^)\s]*)\)/g, '<a href="$2">$1</a>');
    }
})();
