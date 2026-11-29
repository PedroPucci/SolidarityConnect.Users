using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SolidarityConnect.Users.Domain.Entities;

namespace SolidarityConnect.Users.Infrastructure.Configurations
{
    public class ProfileConfiguration : IEntityTypeConfiguration<ProfileEntity>
    {
        public void Configure(EntityTypeBuilder<ProfileEntity> builder)
        {
            builder.HasData(
                new ProfileEntity
                {
                    Id = "0",
                    Name = "GestorONG",
                    NormalizedName = "GESTORONG",
                    ConcurrencyStamp = "0"
                },
                new ProfileEntity
                {
                    Id = "1",
                    Name = "Doador",
                    NormalizedName = "DOADOR",
                    ConcurrencyStamp = "1"
                }
            );
        }
    }
}