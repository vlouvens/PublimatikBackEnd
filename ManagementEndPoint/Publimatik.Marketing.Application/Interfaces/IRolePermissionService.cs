using Publimatik.Marketing.Application.DTOs.Multilingual;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Publimatik.Marketing.Application.Interfaces
{
    public interface IRolePermissionService
    {
        // Rôles
        Task<List<RoleDto>> GetRolesAsync(string locale = "fr");
        Task<RoleDto?> GetRoleByIdAsync(Guid id, string locale = "fr");
        Task<RoleDto?> GetRoleByCodeAsync(string code, string locale = "fr");
        Task<RoleDto> CreateRoleAsync(CreateRoleDto dto);
        Task<RoleDto> UpdateRoleAsync(Guid id, UpdateRoleDto dto);
        Task DeleteRoleAsync(Guid id);

        // Permissions
        Task<List<PermissionDto>> GetPermissionsAsync(string locale = "fr");
        Task<List<PermissionDto>> GetPermissionsByModuleAsync(string module, string locale = "fr");
        Task<PermissionDto> CreatePermissionAsync(CreatePermissionDto dto);
        Task<PermissionDto> UpdatePermissionAsync(Guid id, UpdatePermissionDto dto);
        Task DeletePermissionAsync(Guid id);

        // Associations rôles-permissions
        Task AssignPermissionToRoleAsync(Guid roleId, Guid permissionId);
        Task RemovePermissionFromRoleAsync(Guid roleId, Guid permissionId);
        Task<List<PermissionDto>> GetRolePermissionsAsync(Guid roleId, string locale = "fr");

        // Vérification des permissions
        Task<bool> UserHasPermissionAsync(Guid userId, string permissionCode);
        Task<List<string>> GetUserPermissionsAsync(Guid userId);
    }
}
