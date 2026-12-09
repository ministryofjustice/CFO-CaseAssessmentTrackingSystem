using Cfo.Cats.Application.Features.HmppsExternalApi.Caching;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Cfo.Cats.Infrastructure.Persistence.Configurations.Hmpps;

internal class HmppsCachedResponseEntityTypeConfiguration : IEntityTypeConfiguration<HmppsCachedResponse>
{
    public void Configure(EntityTypeBuilder<HmppsCachedResponse> builder)
    {
        builder.ToTable("CachedResponse", "Hmpps");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Crn).IsRequired().HasMaxLength(16);
        builder.Property(x => x.Endpoint).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Payload).IsRequired();
        builder.Property(x => x.ContentHash).IsRequired().HasMaxLength(64).IsFixedLength();

        builder.HasIndex(x => new { x.Crn, x.Endpoint, x.IsValid });
    }
}
