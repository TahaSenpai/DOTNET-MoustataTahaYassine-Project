using Microsoft.EntityFrameworkCore;

namespace MoustataTahaYassine_MVC.ViewModels;

// Une page de résultats (pagination côté serveur : seule la page demandée est lue en base).
public class ListePaginee<T>
{
    public List<T> Elements { get; init; } = new();
    public int Page { get; init; }
    public int TaillePage { get; init; }
    public int Total { get; init; }

    public int NbPages => Math.Max(1, (int)Math.Ceiling(Total / (double)TaillePage));
    public bool APrecedente => Page > 1;
    public bool ASuivante => Page < NbPages;

    public static async Task<ListePaginee<T>> CreerAsync(IQueryable<T> requete, int page, int taillePage)
    {
        var total = await requete.CountAsync();
        var nbPages = Math.Max(1, (int)Math.Ceiling(total / (double)taillePage));
        page = Math.Clamp(page, 1, nbPages);

        var elements = await requete
            .Skip((page - 1) * taillePage)
            .Take(taillePage)
            .ToListAsync();

        return new ListePaginee<T> { Elements = elements, Page = page, TaillePage = taillePage, Total = total };
    }
}
