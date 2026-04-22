using Microsoft.EntityFrameworkCore;
using Microsoft.SqlServer.Server;
using resume_model.Models;

namespace resume_model.Data
{
    public class ApplicationdbContext:DbContext
    {
        public ApplicationdbContext(DbContextOptions<ApplicationdbContext> options) : base(options)
        {
        }
        public DbSet<Details> InfoTable { get; set; }
    }
}
