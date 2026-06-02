using Microsoft.EntityFrameworkCore;
using HRIS.Model;

namespace HRIS.Data
{
    public class VideoGameDbContext(DbContextOptions<VideoGameDbContext> options) : DbContext(options)
    {
        public DbSet<VideoGame> VideoGames => Set<VideoGame>();
        public DbSet<VideoGameDetails> VideoGameDetails => Set<VideoGameDetails>();

        public DbSet<Developer> Developer => Set<Developer>();
        public DbSet<Genre> Genre => Set<Genre>();
        public DbSet<Publisher> Publisher => Set<Publisher>();
        
    }
    

}
