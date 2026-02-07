using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Publimatik.Marketing.Domain.Repositories.Interfaces
{
    public interface IPlatformRepository : IGenericRepository<Entities.Platform>
    {
        Task<Guid> GetByNameAsync(string platformName);
    }
}
