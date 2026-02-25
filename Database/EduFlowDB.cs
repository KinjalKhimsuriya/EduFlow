using Microsoft.EntityFrameworkCore;

namespace EduFlow.Database
{
    public class EduFlowDB:DbContext
    {
        public EduFlowDB(DbContextOptions<EduFlowDB> options) : base(options)
        {
        }
    }
}
