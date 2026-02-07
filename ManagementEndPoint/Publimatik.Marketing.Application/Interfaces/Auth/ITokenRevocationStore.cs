// ❌ FICHIER OBSOLÈTE - DÉPLACÉ VERS Domain/Interfaces/Security/ITokenRevocationStore.cs
//
// Cette interface violait la Clean Architecture en étant dans Application
// au lieu d'être dans Domain où doivent se trouver toutes les abstractions.
//
// ✅ NOUVELLE LOCALISATION: 
// ManagementEndPoint/Publimatik.Marketing.Domain/Interfaces/Security/ITokenRevocationStore.cs
//
// La règle Clean Architecture:
// - Domain: Entités + Interfaces (abstractions)
// - Application: Services métier + DTOs  
// - Infrastructure: Implémentations concrètes

namespace Publimatik.Marketing.Application.Interfaces.Auth;

[Obsolete("Moved to Domain layer - Use Publimatik.Marketing.Domain.Interfaces.Security.ITokenRevocationStore instead")]
internal static class ObsoleteTokenRevocationStoreInterfacePlaceholder
{
    // Cette interface sera supprimée dans une future version
    // Utilisez la nouvelle interface dans Domain/Interfaces/Security/
}
