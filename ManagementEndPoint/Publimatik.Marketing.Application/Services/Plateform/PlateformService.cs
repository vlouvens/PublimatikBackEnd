using Publimatik.Marketing.Application.DTOs.Platform;
using Publimatik.Marketing.Application.Interfaces.Plateform;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Publimatik.Marketing.Application.Services.Plateform
{
    public class PlateformService : IPlateformService
    {
        public Task<PlateformDto> AddAsync(PlateformDto plateform)
        {
            throw new NotImplementedException();
        }

        public Task DeleteAsync(Guid id)
        {
            throw new NotImplementedException();
        }

        public Task<PlateformDto?> GetByIdAsync(Guid id)
        {
            throw new NotImplementedException();
        }

        public Task<List<PlateformDto>> GetPlatformAsync()
        {
            throw new NotImplementedException();
        }

        public Task<PlateformDto> UpdateAsync(PlateformDto plateform)
        {
            throw new NotImplementedException();
        }
    }
}
