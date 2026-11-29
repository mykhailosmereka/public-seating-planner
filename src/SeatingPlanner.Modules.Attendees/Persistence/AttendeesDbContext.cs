using Microsoft.EntityFrameworkCore;
using SeatingPlanner.Modules.Attendees.Domain;

namespace SeatingPlanner.Modules.Attendees.Persistence;

internal sealed class AttendeesDbContext(DbContextOptions<AttendeesDbContext> options) : DbContext(options)
{
    public const string Schema = "attendees";

    public DbSet<Attendee> Attendees => Set<Attendee>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Attendee>(entity =>
        {
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id).ValueGeneratedNever();

            // The event lives in the Events context's schema: EventId is a plain id, never a foreign key.
            // An event's attendees are removed by handling Events' EventDeleted, not by a cascade.
            entity.Property(a => a.EventId).IsRequired();

            entity.Property(a => a.FullName)
                .HasMaxLength(Attendee.FullNameMaxLength)
                .IsRequired();

            entity.Property(a => a.CreatedOn).IsRequired();

            // Cover the two supported sort orders of the per-event attendee list (Id is the tie-breaker).
            entity.HasIndex(a => new { a.EventId, a.CreatedOn, a.Id });
            entity.HasIndex(a => new { a.EventId, a.FullName, a.Id });
        });
    }
}
