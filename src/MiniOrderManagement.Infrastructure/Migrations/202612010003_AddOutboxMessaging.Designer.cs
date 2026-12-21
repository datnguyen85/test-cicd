using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MiniOrderManagement.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202612010003_AddOutboxMessaging")]
public partial class AddOutboxMessaging
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "9.0.17");
        Phase3Model.Build(modelBuilder);
    }
}
