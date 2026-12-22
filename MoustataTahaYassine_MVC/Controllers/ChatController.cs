using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MoustataTahaYassine_MVC.Data;
using MoustataTahaYassine_MVC.Services.Chatbot;
using MoustataTahaYassine_MVC.ViewModels;

namespace MoustataTahaYassine_MVC.Controllers;

// Chatbot : API JSON appelée par le widget (wwwroot/js/chatbot.js)
// et pages d'administration de l'historique des conversations.
public class ChatController : BaseController
{
    private readonly IChatbotService _chatbot;

    public ChatController(IChatbotService chatbot)
    {
        _chatbot = chatbot;
    }

    // POST /Chat/Envoyer  { conversationId, message }  ->  { conversationId, reponse, source }
    // Le jeton anti-falsification est envoyé dans l'en-tête "RequestVerificationToken".
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("chat")]
    public async Task<IActionResult> Envoyer([FromBody] ChatRequete requete, CancellationToken annulation)
    {
        if (!ModelState.IsValid)
        {
            var erreur = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();
            return BadRequest(new { erreur = erreur ?? "Message invalide." });
        }

        return Json(await _chatbot.EnvoyerAsync(requete, UserId, annulation));
    }

    // GET /Chat/Historique?conversationId=...  (réaffiche la conversation à l'ouverture du widget)
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Historique(Guid conversationId)
    {
        return Json(await _chatbot.HistoriqueAsync(conversationId, UserId));
    }

    // ---------- Administration : historique de toutes les conversations ----------

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Index(ConversationsIndexViewModel filtre)
    {
        ViewData["IAConnectee"] = _chatbot.IAConnectee;
        return View(await _chatbot.ListerConversationsAsync(filtre));
    }

    [Authorize(Roles = Roles.Admin)]
    public async Task<IActionResult> Conversation(Guid id)
    {
        var model = await _chatbot.ConversationAsync(id);
        return model == null ? NotFound() : View(model);
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        Notifier(await _chatbot.SupprimerConversationAsync(id));
        return RedirectToAction(nameof(Index));
    }
}
