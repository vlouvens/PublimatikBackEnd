using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;
using System.Linq.Expressions;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations;

/// <summary>
/// Implémentation générique du repository qui fournit les opérations CRUD de base pour toutes les entités.
/// </summary>
/// <typeparam name="T">Le type d'entité géré par le repository. Doit être une classe.</typeparam>
public class GenericRepository<T> : IGenericRepository<T> where T : class
{
    /// <summary>
    /// Le contexte de base de données Entity Framework.
    /// </summary>
    protected readonly PublimatikDbContext _context;

    /// <summary>
    /// Le DbSet pour l'entité de type T.
    /// </summary>
    protected readonly DbSet<T> _dbSet;

    /// <summary>
    /// Initialise une nouvelle instance de la classe <see cref="GenericRepository{T}"/>.
    /// </summary>
    /// <param name="context">Le contexte de base de données à utiliser.</param>
    public GenericRepository(PublimatikDbContext context)
    {
        _context = context;
        _dbSet = context.Set<T>();
    }

    /// <summary>
    /// Récupère une entité par son identifiant unique.
    /// </summary>
    /// <param name="id">L'identifiant unique de l'entité.</param>
    /// <returns>L'entité trouvée ou null si aucune entité n'est trouvée.</returns>
    public virtual async Task<T?> GetByIdAsync(Guid id)
    {
        return await _dbSet.FindAsync(id);
    }

    /// <summary>
    /// Récupère toutes les entités du type spécifié.
    /// </summary>
    /// <returns>Une collection énumérable de toutes les entités.</returns>
    public virtual async Task<IEnumerable<T>> GetAllAsync()
    {
        return await _dbSet.ToListAsync();
    }

    /// <summary>
    /// Recherche des entités selon un prédicat spécifique.
    /// </summary>
    /// <param name="predicate">Expression lambda définissant les critères de recherche.</param>
    /// <returns>Une collection énumérable des entités correspondant aux critères.</returns>
    public virtual async Task<IEnumerable<T>> FindAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.Where(predicate).ToListAsync();
    }

    /// <summary>
    /// Récupère la première entité correspondant au prédicat ou null si aucune n'est trouvée.
    /// </summary>
    /// <param name="predicate">Expression lambda définissant les critères de recherche.</param>
    /// <returns>La première entité trouvée ou null.</returns>
    public virtual async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.FirstOrDefaultAsync(predicate);
    }

    /// <summary>
    /// Ajoute une nouvelle entité dans la base de données.
    /// </summary>
    /// <param name="entity">L'entité à ajouter.</param>
    /// <returns>L'entité ajoutée avec ses propriétés mises à jour (comme l'ID généré).</returns>
    public virtual async Task<T> AddAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    /// <summary>
    /// Met à jour une entité existante dans la base de données.
    /// </summary>
    /// <param name="entity">L'entité avec les nouvelles valeurs à sauvegarder.</param>
    /// <returns>L'entité mise à jour.</returns>
    public virtual async Task<T> UpdateAsync(T entity)
    {
        _dbSet.Update(entity);
        await _context.SaveChangesAsync();
        return entity;
    }

    /// <summary>
    /// Supprime une entité de la base de données par son identifiant.
    /// </summary>
    /// <param name="id">L'identifiant unique de l'entité à supprimer.</param>
    /// <returns>True si l'entité a été supprimée avec succès, false si l'entité n'existe pas.</returns>
    public virtual async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await GetByIdAsync(id);
        if (entity == null) return false;

        _dbSet.Remove(entity);
        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Vérifie si une entité existe selon un prédicat spécifique.
    /// </summary>
    /// <param name="predicate">Expression lambda définissant les critères de vérification.</param>
    /// <returns>True si au moins une entité correspond aux critères, false sinon.</returns>
    public virtual async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate)
    {
        return await _dbSet.AnyAsync(predicate);
    }

    /// <summary>
    /// Compte le nombre d'entités correspondant optionnellement à un prédicat.
    /// </summary>
    /// <param name="predicate">Expression lambda optionnelle définissant les critères de comptage. Si null, compte toutes les entités.</param>
    /// <returns>Le nombre d'entités correspondant aux critères.</returns>
    public virtual async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null)
    {
        return predicate == null
            ? await _dbSet.CountAsync()
            : await _dbSet.CountAsync(predicate);
    }

    /// <summary>
    /// Ajoute une collection d'entités dans la base de données.
    /// </summary>
    /// <param name="entities">Les entités à ajouter.</param>
    /// <returns>Les entités ajoutées avec leurs propriétés mises à jour.</returns>
    public virtual async Task<IEnumerable<T>> AddRangeAsync(IEnumerable<T> entities)
    {
        var entitiesList = entities.ToList();
        if (!entitiesList.Any())
            return entitiesList;

        await _dbSet.AddRangeAsync(entitiesList);
        await _context.SaveChangesAsync();
        return entitiesList;
    }

    /// <summary>
    /// Met à jour une collection d'entités dans la base de données.
    /// </summary>
    /// <param name="entities">Les entités à mettre à jour.</param>
    /// <returns>Les entités mises à jour.</returns>
    public virtual async Task<IEnumerable<T>> UpdateRangeAsync(IEnumerable<T> entities)
    {
        var entitiesList = entities.ToList();
        if (!entitiesList.Any())
            return entitiesList;

        _dbSet.UpdateRange(entitiesList);
        await _context.SaveChangesAsync();
        return entitiesList;
    }

    /// <summary>
    /// Supprime toutes les entités correspondant au prédicat spécifié.
    /// </summary>
    /// <param name="predicate">Expression lambda définissant les critères de suppression.</param>
    /// <returns>Le nombre d'entités supprimées.</returns>
    public virtual async Task<int> DeleteRangeAsync(Expression<Func<T, bool>> predicate)
    {
        var entitiesToDelete = await _dbSet.Where(predicate).ToListAsync();
        if (!entitiesToDelete.Any())
            return 0;

        _dbSet.RemoveRange(entitiesToDelete);
        await _context.SaveChangesAsync();
        return entitiesToDelete.Count;
    }

    /// <summary>
    /// Récupère une page d'entités avec pagination, filtrage et tri.
    /// </summary>
    /// <param name="pageIndex">L'index de la page (commence à 0).</param>
    /// <param name="pageSize">Le nombre d'éléments par page.</param>
    /// <param name="predicate">Prédicat de filtrage optionnel.</param>
    /// <param name="orderBy">Expression de tri optionnelle.</param>
    /// <param name="ascending">True pour un tri ascendant, false pour descendant.</param>
    /// <returns>Un tuple contenant les éléments de la page et le nombre total d'éléments.</returns>
    public virtual async Task<(IEnumerable<T> Items, int TotalCount)> GetPagedAsync(
        int pageIndex, 
        int pageSize, 
        Expression<Func<T, bool>>? predicate = null, 
        Expression<Func<T, object>>? orderBy = null, 
        bool ascending = true)
    {
        if (pageIndex < 0)
            throw new ArgumentException("L'index de la page doit être positif ou zéro.", nameof(pageIndex));
        if (pageSize <= 0)
            throw new ArgumentException("La taille de la page doit être positive.", nameof(pageSize));

        IQueryable<T> query = _dbSet;

        // Appliquer le filtre si fourni
        if (predicate != null)
            query = query.Where(predicate);

        // Compter le nombre total d'éléments
        var totalCount = await query.CountAsync();

        // Appliquer le tri si fourni
        if (orderBy != null)
        {
            query = ascending 
                ? query.OrderBy(orderBy) 
                : query.OrderByDescending(orderBy);
        }

        // Appliquer la pagination
        var items = await query
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    /// <summary>
    /// Insère en masse une collection d'entités de manière optimisée.
    /// </summary>
    /// <param name="entities">Les entités à insérer.</param>
    public virtual async Task BulkInsertAsync(IEnumerable<T> entities)
    {
        var entitiesList = entities.ToList();
        if (!entitiesList.Any())
            return;

        // Pour de grandes quantités, utiliser AddRange est plus efficace
        await _dbSet.AddRangeAsync(entitiesList);
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Met à jour en masse une collection d'entités de manière optimisée.
    /// </summary>
    /// <param name="entities">Les entités à mettre à jour.</param>
    public virtual async Task BulkUpdateAsync(IEnumerable<T> entities)
    {
        var entitiesList = entities.ToList();
        if (!entitiesList.Any())
            return;

        _dbSet.UpdateRange(entitiesList);
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Supprime en masse toutes les entités correspondant au prédicat.
    /// </summary>
    /// <param name="predicate">Expression définissant les critères de suppression.</param>
    public virtual async Task BulkDeleteAsync(Expression<Func<T, bool>> predicate)
    {
        var entitiesToDelete = await _dbSet.Where(predicate).ToListAsync();
        if (!entitiesToDelete.Any())
            return;

        _dbSet.RemoveRange(entitiesToDelete);
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Exécute une action dans le contexte d'une transaction.
    /// </summary>
    /// <param name="action">L'action à exécuter dans la transaction.</param>
    public virtual async Task ExecuteInTransactionAsync(Func<Task> action)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            await action();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    /// <summary>
    /// Sauvegarde explicitement les changements en attente dans le contexte.
    /// </summary>
    public virtual async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Retourne un IQueryable pour construire des requêtes complexes.
    /// </summary>
    /// <returns>Un IQueryable sur le DbSet.</returns>
    public virtual IQueryable<T> Query()
    {
        return _dbSet.AsQueryable();
    }

    /// <summary>
    /// Ajoute une entité et retourne son identifiant.
    /// </summary>
    /// <param name="entity">L'entité à ajouter.</param>
    /// <returns>L'identifiant de l'entité ajoutée.</returns>
    public virtual async Task<Guid> AddAndReturnIdAsync(T entity)
    {
        await _dbSet.AddAsync(entity);
        await _context.SaveChangesAsync();
        
        // Rechercher la propriété Id
        var idProperty = typeof(T).GetProperty("Id");
        if (idProperty != null && idProperty.PropertyType == typeof(Guid))
        {
            return (Guid)idProperty.GetValue(entity)!;
        }
        
        throw new InvalidOperationException($"Le type {typeof(T).Name} ne possède pas de propriété Id de type Guid.");
    }

    /// <summary>
    /// Ajoute plusieurs entités et retourne l'identifiant de la première.
    /// </summary>
    /// <param name="entities">Les entités à ajouter.</param>
    /// <returns>L'identifiant de la première entité ajoutée.</returns>
    public virtual async Task<Guid> AddAndReturnIdAsync(IEnumerable<T> entities)
    {
        var entitiesList = entities.ToList();
        if (!entitiesList.Any())
            throw new ArgumentException("La collection d'entités ne peut pas être vide.", nameof(entities));

        await _dbSet.AddRangeAsync(entitiesList);
        await _context.SaveChangesAsync();
        
        return await AddAndReturnIdAsync(entitiesList.First());
    }

    /// <summary>
    /// Ajoute une entité et retourne son identifiant en utilisant un sélecteur personnalisé.
    /// </summary>
    /// <param name="entity">L'entité à ajouter.</param>
    /// <param name="idSelector">Fonction pour extraire l'identifiant.</param>
    /// <returns>L'identifiant de l'entité ajoutée.</returns>
    public virtual async Task<Guid> AddAndReturnIdAsync(T entity, Func<T, Guid> idSelector)
    {
        await _dbSet.AddAsync(entity);
        await _context.SaveChangesAsync();
        return idSelector(entity);
    }

    /// <summary>
    /// Ajoute plusieurs entités et retourne l'identifiant de la première en utilisant un sélecteur.
    /// </summary>
    /// <param name="entities">Les entités à ajouter.</param>
    /// <param name="idSelector">Fonction pour extraire l'identifiant.</param>
    /// <returns>L'identifiant de la première entité ajoutée.</returns>
    public virtual async Task<Guid> AddAndReturnIdAsync(IEnumerable<T> entities, Func<T, Guid> idSelector)
    {
        var entitiesList = entities.ToList();
        if (!entitiesList.Any())
            throw new ArgumentException("La collection d'entités ne peut pas être vide.", nameof(entities));

        await _dbSet.AddRangeAsync(entitiesList);
        await _context.SaveChangesAsync();
        return idSelector(entitiesList.First());
    }

    /// <summary>
    /// Ajoute une entité et retourne son identifiant de manière asynchrone.
    /// </summary>
    /// <param name="entity">L'entité à ajouter.</param>
    /// <param name="idSelector">Fonction asynchrone pour extraire l'identifiant.</param>
    /// <returns>L'identifiant de l'entité ajoutée.</returns>
    public virtual async Task<Guid> AddAndReturnIdAsync(T entity, Func<T, Task<Guid>> idSelector)
    {
        await _dbSet.AddAsync(entity);
        await _context.SaveChangesAsync();
        return await idSelector(entity);
    }

    /// <summary>
    /// Ajoute plusieurs entités et retourne l'identifiant de la première de manière asynchrone.
    /// </summary>
    /// <param name="entities">Les entités à ajouter.</param>
    /// <param name="idSelector">Fonction asynchrone pour extraire l'identifiant.</param>
    /// <returns>L'identifiant de la première entité ajoutée.</returns>
    public virtual async Task<Guid> AddAndReturnIdAsync(IEnumerable<T> entities, Func<T, Task<Guid>> idSelector)
    {
        var entitiesList = entities.ToList();
        if (!entitiesList.Any())
            throw new ArgumentException("La collection d'entités ne peut pas être vide.", nameof(entities));

        await _dbSet.AddRangeAsync(entitiesList);
        await _context.SaveChangesAsync();
        return await idSelector(entitiesList.First());
    }

    /// <summary>
    /// Ajoute une entité et retourne son identifiant avec support de l'annulation.
    /// </summary>
    /// <param name="entity">L'entité à ajouter.</param>
    /// <param name="idSelector">Fonction pour extraire l'identifiant avec token d'annulation.</param>
    /// <param name="cancellationToken">Token d'annulation.</param>
    /// <returns>L'identifiant de l'entité ajoutée.</returns>
    public virtual async Task<Guid> AddAndReturnIdAsync(T entity, Func<T, CancellationToken, Task<Guid>> idSelector, CancellationToken cancellationToken = default)
    {
        await _dbSet.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return await idSelector(entity, cancellationToken);
    }

    /// <summary>
    /// Ajoute plusieurs entités et retourne l'identifiant de la première avec support de l'annulation.
    /// </summary>
    /// <param name="entities">Les entités à ajouter.</param>
    /// <param name="idSelector">Fonction pour extraire l'identifiant avec token d'annulation.</param>
    /// <param name="cancellationToken">Token d'annulation.</param>
    /// <returns>L'identifiant de la première entité ajoutée.</returns>
    public virtual async Task<Guid> AddAndReturnIdAsync(IEnumerable<T> entities, Func<T, CancellationToken, Task<Guid>> idSelector, CancellationToken cancellationToken = default)
    {
        var entitiesList = entities.ToList();
        if (!entitiesList.Any())
            throw new ArgumentException("La collection d'entités ne peut pas être vide.", nameof(entities));

        await _dbSet.AddRangeAsync(entitiesList, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return await idSelector(entitiesList.First(), cancellationToken);
    }

    /// <summary>
    /// Ajoute une entité et retourne son identifiant avec support de l'annulation.
    /// </summary>
    /// <param name="entity">L'entité à ajouter.</param>
    /// <param name="idSelector">Fonction pour extraire l'identifiant.</param>
    /// <param name="cancellationToken">Token d'annulation.</param>
    /// <returns>L'identifiant de l'entité ajoutée.</returns>
    public virtual async Task<Guid> AddAndReturnIdAsync(T entity, Func<T, Guid> idSelector, CancellationToken cancellationToken)
    {
        await _dbSet.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return idSelector(entity);
    }

    /// <summary>
    /// Démarre une nouvelle transaction de base de données.
    /// </summary>
    /// <returns>La transaction de base de données.</returns>
    public virtual async Task<IDbContextTransaction> BeginTransactionAsync()
    {
        return await _context.Database.BeginTransactionAsync();
    }
}