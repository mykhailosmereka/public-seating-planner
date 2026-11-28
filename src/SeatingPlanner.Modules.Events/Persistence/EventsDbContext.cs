using Microsoft.EntityFrameworkCore;
using SeatingPlanner.Modules.Events.Domain;

namespace SeatingPlanner.Modules.Events.Persistence;

internal sealed class EventsDbContext(DbContextOptions<EventsDbContext> options) : DbContext(options)
{
    public const string Schema = "events";

    public DbSet<Event> Events => Set<Event>();

    public DbSet<Attendee> Attendees => Set<Attendee>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);

        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).ValueGeneratedNever();

            entity.Property(e => e.Name)
                .HasMaxLength(Event.NameMaxLength)
                .IsRequired();
        });

        modelBuilder.Entity<Attendee>(entity =>
        {
            entity.HasKey(a => a.Id);

            entity.Property(a => a.Id).ValueGeneratedNever();

            entity.Property(a => a.FullName)
                .HasMaxLength(Attendee.FullNameMaxLength)
                .IsRequired();

            entity.Property(a => a.CreatedOn).IsRequired();

            // Attendees belong to exactly one event and go away with it.
            entity.HasOne<Event>()
                .WithMany()
                .HasForeignKey(a => a.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            // Cover the two supported sort orders of the per-event attendee list (Id is the tie-breaker).
            entity.HasIndex(a => new { a.EventId, a.CreatedOn, a.Id });
            entity.HasIndex(a => new { a.EventId, a.FullName, a.Id });
        });
    }
}
