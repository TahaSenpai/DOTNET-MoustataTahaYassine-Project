# FormaPro : plateforme de gestion d'un centre de formation

Projet .NET de **Moustata Taha Yassine** (4e année, cycle ingénieur). C'est une application **ASP.NET Core MVC (.NET 10)** pour gérer un centre de formation :

- un catalogue public ;
- les inscriptions en ligne ;
- trois espaces selon le rôle (Admin, Formateur, Étudiant) ;
- un **assistant IA intégré (Azure OpenAI)**.

## Fonctionnalités

| Espace | Ce qu'on peut faire |
|---|---|
| **Visiteur** | Consulter l'accueil et le catalogue (recherche, filtres par catégorie et niveau, tri, pagination), les détails d'une formation (sessions, avis, places restantes), créer un compte, discuter avec l'assistant IA. |
| **Étudiant** | S'inscrire à une formation (capacité vérifiée), suivre ses inscriptions et les annuler, noter une formation suivie (1 à 5 étoiles et un commentaire). |
| **Formateur** | Voir ses formations, ses prochaines sessions et la liste imprimable de ses inscrits (seulement les siens). |
| **Admin** | Tableau de bord avec indicateurs et graphiques (Chart.js), CRUD des formations, catégories, sessions, formateurs (avec création du compte) et étudiants, validation ou refus des inscriptions, modération des avis, historique des conversations du chatbot. |

### Assistant IA « Forma » (bonus)
- Il est disponible sur toutes les pages, via la bulle en bas à droite.
- Il est propulsé par **Azure OpenAI** (SDK `Azure.AI.OpenAI`). Le prompt système contient le catalogue réel (prix, places, dates, formateurs) et le contexte de l'utilisateur connecté (ses inscriptions). Ses réponses s'appuient donc sur les données de la base.
- **L'historique des conversations est enregistré en base** (tables `Conversations` et `MessagesChat`). Les derniers messages sont renvoyés au modèle pour garder le fil, et l'Admin peut consulter toutes les conversations.
- **Il a un mode hors ligne** : si Azure n'est pas configuré ou ne répond pas, un moteur de règles répond à partir des mêmes données (prix, dates, catégories, inscription…). La démo fonctionne donc toujours.
- **Sécurité** :
  - authentification par **cookie** (`AddCookie`, claims), mots de passe hachés (PBKDF2 avec sel) ;
  - jeton anti-CSRF ;
  - limite de 15 messages par minute et par IP ;
  - messages de 1000 caractères au maximum ;
  - rendu HTML échappé côté client ;
  - chaque utilisateur ne voit que ses propres conversations.

## Architecture

```
MoustataTahaYassine_Solution/
└── MoustataTahaYassine_MVC/
    ├── Controllers/   un contrôleur par ressource, minces : ils délèguent aux services
    ├── Services/      logique métier (interfaces et implémentations) et Services/Chatbot
    ├── Entity/        entités EF Core (tables)
    ├── Data/          AppDbContext (relations, index, règles de suppression), DbSeeder
    ├── Migrations/    migrations EF Core
    ├── Models/        attributs de validation, helpers d'affichage
    ├── ViewModels/    les données des pages et des formulaires (quelques vues affichent aussi des entités)
    ├── Views/         Razor et vues partielles (_CarteFormation, _Pagination, _ChatWidget…)
    └── wwwroot/       CSS, JS (site.js, chatbot.js, validation-fr.js)
```

### Base de données `DB_MoustataTahaYassine`
Le modèle compte 9 tables métier, en plus de la table `Utilisateurs` (comptes de connexion).

| Table | Relations |
|---|---|
| `Categories` | 1-N avec `Formations` |
| `Formateurs` | 1-N avec `Formations` ; 1-1 avec un compte (`Utilisateurs`) |
| `Formations` | N-1 avec `Formateurs` et `Categories` ; 1-N avec `Sessions`, `Inscriptions`, `Evaluations` |
| `Sessions` | N-1 avec `Formations` (planning, salle) |
| `Etudiants` | 1-1 avec un compte (`Utilisateurs`) ; 1-N avec `Inscriptions` et `Evaluations` |
| `Inscriptions` | **table d'association N-N** entre `Etudiants` et `Formations`, avec un statut et une date |
| `Evaluations` | **N-N** entre `Etudiants` et `Formations` (une note par étudiant et par formation) |
| `Conversations` | N-1 avec un compte (`Utilisateurs`) ; 1-N avec `MessagesChat` |
| `MessagesChat` | N-1 avec `Conversations` |

Règles métier protégées en base :
- index uniques (e-mails, nom de catégorie, couple étudiant/formation) ;
- `DeleteBehavior.Restrict` : on ne peut pas supprimer un formateur qui a des formations, ni une formation qui a des inscriptions ;
- énumérations stockées en texte.

### Bonnes pratiques appliquées
- **Contrôleurs minces et services injectés** (DI), avec un résultat d'opération uniforme (`ResultatOperation`).
- **Sécurité** :
  - authentification par **cookie** (`AddCookie`, claims), mots de passe hachés (PBKDF2 avec sel) ;
  - `[Authorize(Roles = …)]` sur chaque action ;
  - `[ValidateAntiForgeryToken]` sur chaque POST ;
  - ViewModels (ou `[Bind]` pour les catégories) contre l'overposting ;
  - verrouillage du compte après 5 échecs de connexion ;
  - vérification que la ressource appartient bien à l'utilisateur (un étudiant ne peut annuler que ses inscriptions, un formateur ne voit que ses inscrits).
- **Validation** côté serveur et côté client, avec des messages en français. On y trouve un attribut personnalisé `[AgeMinimum(16)]`, la règle « date de fin après la date de début », la saisie des décimales avec une virgule, la détection d'un conflit de salle entre sessions et le contrôle de la capacité maximale.
- **Transactions** pour créer un compte et son profil ensemble (tout ou rien).
- **Pages d'erreur** personnalisées (404, 403, 500), culture `fr-FR`, interface responsive.

## Lancer le projet

Prérequis : **SDK .NET 10** et **SQL Server LocalDB** (installé avec Visual Studio).

1. Ouvrir `MoustataTahaYassine_Solution.slnx` dans Visual Studio, puis lancer avec **F5**.
   En ligne de commande :
   ```bash
   dotnet run --project MoustataTahaYassine_MVC
   ```
2. Au premier démarrage, les migrations sont appliquées automatiquement. Le compte Admin est créé.
3. En environnement **Development**, un **jeu de données de démonstration** est ajouté si la base ne contient aucune formation :
   - 6 catégories ;
   - 5 formateurs ;
   - 11 formations et leurs sessions ;
   - 15 étudiants ;
   - des inscriptions sur 6 mois ;
   - des avis.

   On peut le désactiver avec `DemoData:Active = false`.

### Comptes de démonstration
Les identifiants se trouvent dans `MoustataTahaYassine_MVC/appsettings.Development.json`. Ils ne servent qu'à la base LocalDB de développement.

| Rôle | E-mail | Mot de passe |
|---|---|---|
| Admin | `admin@formation.local` | `SeedAdmin:Password` |
| Étudiant | `etudiant.test@formation.local` | `DemoData:EtudiantPassword` |
| Formateur | `karim.alaoui@formation.local` (et 4 autres) | `DemoData:FormateurPassword` |

### Activer Azure OpenAI
Sans configuration, l'assistant fonctionne en mode hors ligne. Pour brancher Azure OpenAI :

1. Dans le portail Azure, créer une ressource **Azure OpenAI**. Dans Azure AI Foundry, déployer un modèle de chat (par exemple `gpt-4.1-mini` : sur un abonnement Azure for Students, choisir une région autorisée comme Germany West Central et un modèle avec du quota disponible).
2. **Ne jamais mettre la clé dans `appsettings.json`**, car le dépôt est public. Utiliser les *User Secrets* :
   ```bash
   cd MoustataTahaYassine_MVC
   dotnet user-secrets set "AzureOpenAI:Endpoint" "https://<votre-ressource>.openai.azure.com/"
   dotnet user-secrets set "AzureOpenAI:Deployment" "<nom-du-deploiement>"
   dotnet user-secrets set "AzureOpenAI:ApiKey" "<votre-cle>"
   ```
3. Relancer l'application. L'en-tête du chatbot affiche alors « propulsé par Azure OpenAI ».

### Migrations (si besoin)
```bash
dotnet tool restore
dotnet ef migrations add NomDeLaMigration --project MoustataTahaYassine_MVC
dotnet ef database update --project MoustataTahaYassine_MVC
```
