# TP2 - Entity Framework Core et CRUD

ASP.NET Core MVC (.NET 8), EF Core 8, SQL Server, MongoDB.

## Lancement

Prérequis : SQL Server LocalDB (ou un autre SQL Server, en adaptant `appsettings.json`) et MongoDB sur `localhost:27017`.

```bash
dotnet tool install --global dotnet-ef --version 8.0.11
cd CinemaApp
dotnet ef database update --context ApplicationDbContext
dotnet ef database update --context RentalDbContext
dotnet run
```

Sous macOS ou Linux, LocalDB n'existe pas. On peut lancer SQL Server dans Docker et remplacer les deux chaînes de connexion.

## Contenu

| Partie | Où |
|---|---|
| Contexte du catalogue et seed des genres | `Data/ApplicationDbContext.cs` |
| Migrations `InitialCreate`, `SeedGenres`, `AddGenreToMovie`, `AddIsAvailable` | `Migrations/` |
| CRUD, tri et pagination des films | `Controllers/MovieController.cs` |
| Genres (Index, Create) | `Controllers/GenreController.cs` |
| Second contexte et sa migration | `Data/RentalDbContext.cs`, `Migrations/Rental/` |
| Avis MongoDB | `Services/ReviewService.cs`, `Controllers/ReviewController.cs` |

## Ce que j'ai observé

### Migrations

- `AddGenreToMovie` : EF génère `defaultValue: 0` pour `GenreId`. Si la table contient déjà un film, la mise à jour échoue (conflit avec `FK_Movies_Genres_GenreId`), car le genre 0 n'existe pas. J'ai mis 1, le genre « Action » créé par `SeedGenres`.
- `AddIsAvailable` : EF génère `defaultValue: false`, car la valeur `= true` écrite en C# ne concerne que les nouveaux objets. J'ai mis `true` pour que les films existants restent disponibles.

### SQL envoyé par EF Core

- `Include(m => m.Genre)` produit un `INNER JOIN` avec `Genres`.
- `Skip` et `Take` deviennent `OFFSET ... ROWS FETCH NEXT ... ROWS ONLY` : seule la page demandée est lue.
- `Edit` charge l'entité puis la modifie : l'`UPDATE` ne contient que les colonnes changées.

```sql
UPDATE [Movies] SET [GenreId] = @p0, [Name] = @p1
OUTPUT 1
WHERE [Id] = @p2;
```

### Deux DbContext

- Les commandes `dotnet ef` exigent `--context`, sinon : « More than one DbContext was found ».
- Chaque base a sa propre table `__EFMigrationsHistory`.
- Aucune jointure SQL ni clé étrangère entre `Rental` et `Movie` : `RentalController.Index` fait deux requêtes et assemble le résultat en mémoire.
- Une location appelle deux `SaveChangesAsync()`, donc deux transactions. Si la seconde échoue, la première reste enregistrée. Ce point est traité au TP3.

### MongoDB : changements constatés

| | SQL Server + EF Core | MongoDB |
|---|---|---|
| Schéma | Tables et colonnes fixes | Documents de structure variable. `Comment` et `Tags` sont absents du document s'ils sont vides |
| Création | `dotnet ef database update` | Base et collection créées à la première insertion |
| Migrations | Fichiers versionnés | Aucun outil intégré. Le code doit accepter les anciens documents (`[BsonExtraElements]`) |
| Relations | Clés étrangères garanties par la base | `MovieId` est une simple valeur, l'application vérifie que le film existe |
| Transactions | Une par `SaveChanges` | Atomicité par document. Les transactions multi-documents demandent un replica set |
| Suivi | Change Tracker et `SaveChanges` | Aucun : `InsertOneAsync` écrit immédiatement |
| Clé | `int` généré par la base | `ObjectId` généré par le driver |
