using MoustataTahaYassine_MVC.Entity;

namespace MoustataTahaYassine_MVC.ViewModels;

// Données du tableau de bord de l'administrateur.
public class DashboardViewModel
{
    public int NbFormations { get; set; }
    public int NbFormateurs { get; set; }
    public int NbEtudiants { get; set; }
    public int NbInscriptions { get; set; }
    public int NbEnAttente { get; set; }
    public decimal ChiffreAffaires { get; set; }      // somme des prix des inscriptions validées
    public double TauxValidation { get; set; }        // en %, sur les inscriptions traitées
    public double? NoteMoyenne { get; set; }
    public int NbConversations { get; set; }

    // Graphiques (Chart.js)
    public List<string> MoisLabels { get; set; } = new();
    public List<int> InscriptionsParMois { get; set; } = new();
    public List<string> StatutsLabels { get; set; } = new();
    public List<int> StatutsValeurs { get; set; } = new();
    public List<string> CategoriesLabels { get; set; } = new();
    public List<int> CategoriesValeurs { get; set; } = new();

    public List<FormationCarteViewModel> TopFormations { get; set; } = new();
    public List<Inscription> DernieresInscriptions { get; set; } = new();
}

// Page d'accueil : chiffres clés + formations mises en avant.
public class HomeViewModel
{
    public int NbFormations { get; set; }
    public int NbFormateurs { get; set; }
    public int NbEtudiants { get; set; }
    public int NbInscriptions { get; set; }
    public List<FormationCarteViewModel> FormationsPopulaires { get; set; } = new();
    public List<Categorie> Categories { get; set; } = new();
}
