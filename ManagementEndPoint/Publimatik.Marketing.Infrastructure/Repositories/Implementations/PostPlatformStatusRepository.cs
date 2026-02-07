using Publimatik.Marketing.Domain.Entities;
using Publimatik.Marketing.Domain.Repositories.Interfaces;
using Publimatik.Marketing.Infrastructure.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Publimatik.Marketing.Infrastructure.Repositories.Implementations
{
    public class PostPlatformStatusRepository : GenericRepository<PostPlatformStatus>, IPostPlatformStatusRepository
    {
        public PostPlatformStatusRepository(PublimatikDbContext context) : base(context)
        {
        }
    }
}
