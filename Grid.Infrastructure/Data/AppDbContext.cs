using Grid.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Grid.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
            
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<Profile> Profiles => Set<Profile>();
        public DbSet<RpRewardType> RpRewardTypes => Set<RpRewardType>();
        public DbSet<ChallengeType> ChallengeTypes => Set<ChallengeType>();
        public DbSet<Route> Routes => Set<Route>();
        public DbSet<Run> Runs => Set<Run>();
        public DbSet<RunParticipant> RunParticipants => Set<RunParticipant>();
        public DbSet<RpTransaction> RpTransactions => Set<RpTransaction>();
        public DbSet<Challenge> Challenges => Set<Challenge>();
        public DbSet<ChallengeLeaderboard> ChallengeLeaderboards => Set<ChallengeLeaderboard>();
        public DbSet<ChallengeAttempt> ChallengeAttempts => Set<ChallengeAttempt>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.HasPostgresExtension("uuid-ossp");
            modelBuilder.HasPostgresExtension("postgis");

            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("app_user");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
                entity.Property(e => e.PasswordHash).HasColumnName("password_hash").HasMaxLength(255).IsRequired();
                entity.Property(e => e.CreatedAt).HasColumnName("created_at");
                entity.Ignore(e => e.UpdatedAt);
            });

            modelBuilder.Entity<Profile>(entity =>
            {
                entity.ToTable("profile");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.Nickname).HasColumnName("nick_name").HasMaxLength(25).IsRequired();
                entity.Property(e => e.CarPhotoUrl).HasColumnName("car_photo_url").HasMaxLength(500).IsRequired(false);
                entity.Property(e => e.Region).HasColumnName("region").HasMaxLength(100).IsRequired(false);
                entity.Property(e => e.ReputationPoints).HasColumnName("reputation_points");
                entity.Property(e => e.CreatedAt).HasColumnName("created_at");
                entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");

                entity.HasOne(e => e.UserId)
                      .WithOne()
                      .HasForeignKey<Profile>("user_id")
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RpRewardType>(entity =>
            {
                entity.ToTable("rp_reward_type");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
                entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(255).IsRequired();
                entity.Property(e => e.BaseAmount).HasColumnName("base_amount");
                entity.Property(e => e.IsActive).HasColumnName("is_active");
                entity.Property(e => e.CreatedAt).HasColumnName("created_at");
                entity.Ignore(e => e.UpdatedAt);
            });

            modelBuilder.Entity<ChallengeType>(entity =>
            {
                entity.ToTable("challenge_type");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.Code).HasColumnName("code").HasMaxLength(50).IsRequired();
                entity.Property(e => e.Description).HasColumnName("description").HasMaxLength(255).IsRequired();
                entity.Property(e => e.CreatedAt).HasColumnName("created_at");
                entity.Ignore(e => e.UpdatedAt);
            });

            modelBuilder.Entity<Route>(entity =>
            {
                entity.ToTable("route");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(255);
                entity.Property(e => e.DistanceMeters).HasColumnName("distance_meters").HasColumnType("numeric(10,2)");
                entity.Property(e => e.StartLocation).HasColumnName("start_location").HasColumnType("geography (point, 4326)");
                entity.Property(e => e.EndLocation).HasColumnName("end_location").HasColumnType("geography (point, 4326)");
                entity.Property(e => e.StartLocationName).HasColumnName("start_location_name").HasMaxLength(255).IsRequired(false);
                entity.Property(e => e.EndLocationName).HasColumnName("end_location_name").HasMaxLength(255).IsRequired(false);
                entity.Property(e => e.RoutePath).HasColumnName("route_path").HasColumnType("geography (linestring, 4326)").IsRequired(false);
                entity.Property(e => e.IsPublic).HasColumnName("is_public");
                entity.Property(e => e.CreatedAt).HasColumnName("created_at");
                entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");

                entity.HasOne<Profile>()
                      .WithMany()
                      .HasForeignKey("created_by_profile_id")
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Run>(entity =>
            {
                entity.ToTable("run");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.BetAmount).HasColumnName("total_bet_amount").HasColumnType("numeric(10,2)");
                entity.Property(e => e.RunDate).HasColumnName("run_date");
                entity.Property(e => e.StartedAt).HasColumnName("started_at");
                entity.Property(e => e.FinishedAt).HasColumnName("finished_at");
                entity.Property(e => e.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
                entity.Property(e => e.CreatedAt).HasColumnName("created_at");
                entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");

                entity.HasOne(e => e.Route)
                      .WithMany()
                      .HasForeignKey("route_id")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne<Profile>()
                      .WithMany()
                      .HasForeignKey("created_by_profile_id")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.Participants)
                      .WithOne(e => e.Run)
                      .HasForeignKey("run_id")
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RunParticipant>(entity =>
            {
                entity.ToTable("run_participant");
                entity.HasKey("run_id", "profile_id");

                entity.Property(e => e.BetAmount).HasColumnName("bet_amount").HasColumnType("numeric(10,2)");
                entity.Property(e => e.JoinedAt).HasColumnName("joined_at");
                entity.Property(e => e.FinalPosition).HasColumnName("final_position").IsRequired(false);
                entity.Property(e => e.FinishTime)
                      .HasColumnName("finish_time")
                      .HasColumnType("interval")
                      .IsRequired(false);
                entity.Property(e => e.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);

                entity.HasOne(e => e.Run)
                      .WithMany(e => e.Participants)
                      .HasForeignKey("run_id")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Profile)
                      .WithMany()
                      .HasForeignKey("profile_id")
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<RpTransaction>(entity =>
            {
                entity.ToTable("rp_transaction");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.Amount).HasColumnName("amount");
                entity.Property(e => e.ReferenceId).HasColumnName("reference_id").IsRequired(false);
                entity.Property(e => e.ReferenceType).HasColumnName("reference_type").HasMaxLength(50).IsRequired(false);
                entity.Property(e => e.CreatedAt).HasColumnName("created_at");
                entity.Ignore(e => e.UpdatedAt);

                entity.HasOne(e => e.Profile)
                      .WithMany()
                      .HasForeignKey("profile_id")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.RpRewardType)
                      .WithMany()
                      .HasForeignKey("rp_reward_type_id")
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<Challenge>(entity =>
            {
                entity.ToTable("challenge");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
                entity.Property(e => e.IsPublic).HasColumnName("is_public");
                entity.Property(e => e.CreatedAt).HasColumnName("created_at");
                entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");

                entity.HasOne(e => e.Route)
                      .WithMany()
                      .HasForeignKey("route_id")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.ChallengeType)
                      .WithMany()
                      .HasForeignKey("challenge_type_id")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.CreatedByProfileId)
                      .WithMany()
                      .HasForeignKey("created_by_profile_id")
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ChallengeLeaderboard>(entity =>
            {
                entity.ToTable("challenge_leaderboard");
                entity.HasKey("challenge_id", "profile_id");

                entity.Ignore(e => e.Id);
                entity.Ignore(e => e.CreatedAt);
                entity.Property(e => e.UpdatedAt).HasColumnName("updated_at");
                entity.Property(e => e.Position).HasColumnName("position");
                entity.Property(e => e.BestTime)
                      .HasColumnName("best_time")
                      .HasColumnType("interval")
                      .HasConversion(
                          value => value.ToTimeSpan(),
                          value => TimeOnly.FromTimeSpan(value));

                entity.HasOne<Challenge>()
                      .WithMany()
                      .HasForeignKey("challenge_id")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Profile)
                      .WithMany()
                      .HasForeignKey("profile_id")
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<ChallengeAttempt>(entity =>
            {
                entity.ToTable("challenge_attempt");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id).HasColumnName("id");
                entity.Property(e => e.AttemptAt).HasColumnName("attempted_at");
                entity.Property(e => e.AttemptTime)
                      .HasColumnName("attempt_time")
                      .HasColumnType("interval")
                      .HasConversion(
                          value => value.ToTimeSpan(),
                          value => TimeOnly.FromTimeSpan(value));
                entity.Ignore(e => e.CreatedAt);
                entity.Ignore(e => e.UpdatedAt);

                entity.HasOne(e => e.Challenge)
                      .WithMany()
                      .HasForeignKey("challenge_id")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Profile)
                      .WithMany()
                      .HasForeignKey("profile_id")
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }


    }
}