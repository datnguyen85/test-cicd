using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace MiniOrderManagement.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("202611280002_AddPayments")]
public partial class AddPayments
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "9.0.17");
        Phase2Model.Build(modelBuilder);
    }
}
