using Microsoft.EntityFrameworkCore;
using StudyBuddy.Models;

namespace StudyBuddy.Data
{
    // Represents the Entity Framework Core database context for the StudyBuddy application
    public class ApplicationDbContext : DbContext
    {
        // Initializes the database context with the specified configuration options
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Stores application user accounts (admins, instructors, and students)
        public DbSet<AppUser> Users { get; set; }

        // Stores extended profile details for university instructors
        public DbSet<InstructorProfile> InstructorProfiles { get; set; }

        // Stores academic subject categories
        public DbSet<Subject> Subjects { get; set; }

        // Stores approved safe meeting place types
        public DbSet<MeetingPlaceType> MeetingPlaceTypes { get; set; }

        // Stores tutoring course listings created by instructors
        public DbSet<Course> Courses { get; set; }

        // Stores instructor availability time slots
        public DbSet<Schedule> Schedules { get; set; }

        // Stores tutoring appointment bookings between students and instructors
        public DbSet<Appointment> Appointments { get; set; }

        // Stores student ratings and review comments for completed lessons
        public DbSet<Review> Reviews { get; set; }

        // Stores student favorite instructor selections
        public DbSet<Favorite> Favorites { get; set; }

        // Configures entity relationships, unique indexes, and delete behaviors
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Enforces a unique index on user email addresses to prevent duplicate registrations
            modelBuilder.Entity<AppUser>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // Configures a one-to-one relationship between AppUser and InstructorProfile with cascade delete
            modelBuilder.Entity<AppUser>()
                .HasOne(u => u.InstructorProfile)
                .WithOne(p => p.User)
                .HasForeignKey<InstructorProfile>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configures the relationship between Appointment and Student and restricts cascade deletion
            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Student)
                .WithMany()
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configures the relationship between Appointment and Schedule and restricts cascade deletion
            modelBuilder.Entity<Appointment>()
                .HasOne(a => a.Schedule)
                .WithMany()
                .HasForeignKey(a => a.ScheduleId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configures the relationship between Review and Student and restricts cascade deletion
            modelBuilder.Entity<Review>()
                .HasOne(r => r.Student)
                .WithMany()
                .HasForeignKey(r => r.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configures a one-to-many relationship between InstructorProfile and Review and restricts cascade deletion
            modelBuilder.Entity<Review>()
                .HasOne(r => r.InstructorProfile)
                .WithMany(p => p.Reviews)
                .HasForeignKey(r => r.InstructorProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            // Configures the relationship between Favorite and Student and restricts cascade deletion
            modelBuilder.Entity<Favorite>()
                .HasOne(f => f.Student)
                .WithMany()
                .HasForeignKey(f => f.StudentId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}