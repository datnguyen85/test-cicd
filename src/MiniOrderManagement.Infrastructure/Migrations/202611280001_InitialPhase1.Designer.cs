using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MiniOrderManagement.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202611280001_InitialPhase1")]
public partial class InitialPhase1
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "9.0.17");
        Phase1Model.Build(modelBuilder);
    }
}
