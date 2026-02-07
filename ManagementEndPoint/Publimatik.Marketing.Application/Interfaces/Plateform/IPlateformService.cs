using Publimatik.Marketing.Application.DTOs.Platform;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Publimatik.Marketing.Application.Interfaces.Plateform
{
    public interface IPlateformService
    {
        Task<List<PlateformDto>> GetPlatformAsync();
        Task<PlateformDto?> GetByIdAsync(Guid id);
        Task<PlateformDto> AddAsync(PlateformDto plateform);
        Task<PlateformDto> UpdateAsync(PlateformDto plateform);
        Task DeleteAsync(Guid id);
    }
}
