using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System.Configuration;

namespace TesthousApp.Data
{
    public class WeighCaptureContextFactory : IDesignTimeDbContextFactory<WeighCaptureContext>
    {
        public WeighCaptureContext CreateDbContext(string[] args)
        {
            var connectionString = ConfigurationManager.ConnectionStrings["DefaultConnection"]?.ConnectionString
                ?? "Data Source=.\\SQLEXPRESS;Initial Catalog=WeighCapture;Integrated Security=true;TrustServerCertificate=true;";

            var optionsBuilder = new DbContextOptionsBuilder<WeighCaptureContext>();
            optionsBuilder.UseSqlServer(connectionString);

            return new WeighCaptureContext(optionsBuilder.Options);
        }
    }
}
