using EDU.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EDU.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMembership> ProjectMemberships => Set<ProjectMembership>();
    public DbSet<Release> Releases => Set<Release>();
    public DbSet<Bug> Bugs => Set<Bug>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<Fix> Fixes => Set<Fix>();
    public DbSet<FixReview> FixReviews => Set<FixReview>();
    public DbSet<HistoryEntry> HistoryEntries => Set<HistoryEntry>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<BugAttachment> BugAttachments => Set<BugAttachment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<BugAttachment>(b =>
        {
            b.HasKey(a => a.Id);
            b.Property(a => a.FileName).HasMaxLength(255).IsRequired();
            b.Property(a => a.ContentType).HasMaxLength(50).IsRequired();
            b.Property(a => a.Content).HasColumnType("bytea").IsRequired();
            b.HasIndex(a => a.BugId);
            b.HasOne<Bug>().WithMany().HasForeignKey(a => a.BugId).OnDelete(DeleteBehavior.Cascade);
            b.HasOne<User>().WithMany().HasForeignKey(a => a.UploadedById).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<User>(b =>
        {
            b.ToTable("users");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(200);
            b.Property(x => x.Email).IsRequired().HasMaxLength(320);
            b.Property(x => x.PasswordHash).IsRequired().HasMaxLength(500);
            b.Property(x => x.RegisteredAt).IsRequired();
            b.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Project>(b =>
        {
            b.ToTable("projects");
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).IsRequired().HasMaxLength(200);
            b.Property(x => x.Description).IsRequired().HasMaxLength(4000);
            b.Property(x => x.RepositoryUrl).HasMaxLength(2000);
            b.Property(x => x.Archived).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.LastBugNumber).IsRequired().IsConcurrencyToken();
            b.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<ProjectMembership>(b =>
        {
            b.ToTable("project_memberships");
            b.HasKey(x => x.Id);
            b.Property(x => x.JoinedAt).IsRequired();
            b.PrimitiveCollection(x => x.Roles)
                .IsRequired()
                .ElementType(e => e.HasConversion<string>());
            b.HasIndex(x => new { x.ProjectId, x.UserId }).IsUnique();
            b.HasOne(x => x.Project)
                .WithMany(p => p.Members)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.User)
                .WithMany(u => u.Memberships)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Release>(b =>
        {
            b.ToTable("releases");
            b.HasKey(x => x.Id);
            b.Property(x => x.Version).IsRequired().HasMaxLength(50);
            b.Property(x => x.Description).IsRequired().HasMaxLength(4000);
            b.HasIndex(x => new { x.ProjectId, x.Version }).IsUnique();
            b.HasOne(x => x.Project)
                .WithMany(p => p.Releases)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Bug>(b =>
        {
            b.ToTable("bugs");
            b.HasKey(x => x.Id);
            b.Property(x => x.Number).IsRequired();
            b.Property(x => x.Title).IsRequired().HasMaxLength(300);
            b.Property(x => x.Description).IsRequired();
            b.Property(x => x.StepsToReproduce).IsRequired();
            b.Property(x => x.ExpectedResult).IsRequired();
            b.Property(x => x.ActualResult).IsRequired();
            b.Property(x => x.Environment).IsRequired().HasMaxLength(1000);
            b.Property(x => x.Severity).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.Priority).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.Justification).HasMaxLength(4000);
            b.Property(x => x.CreatedAt).IsRequired();
            b.Property(x => x.UpdatedAt).IsRequired();
            b.HasIndex(x => new { x.ProjectId, x.Number }).IsUnique();
            b.HasIndex(x => x.Status);
            b.HasOne(x => x.Project)
                .WithMany(p => p.Bugs)
                .HasForeignKey(x => x.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Author)
                .WithMany(u => u.AuthoredBugs)
                .HasForeignKey(x => x.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Assignee)
                .WithMany(u => u.AssignedBugs)
                .HasForeignKey(x => x.AssigneeId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
            b.HasOne(x => x.FoundInRelease)
                .WithMany(r => r.FoundBugs)
                .HasForeignKey(x => x.FoundInReleaseId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.TargetRelease)
                .WithMany(r => r.TargetedBugs)
                .HasForeignKey(x => x.TargetReleaseId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Attachment>(b =>
        {
            b.ToTable("attachments");
            b.HasKey(x => x.Id);
            b.Property(x => x.Type).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.FileName).IsRequired().HasMaxLength(500);
            b.Property(x => x.ContentType).IsRequired().HasMaxLength(200);
            b.Property(x => x.SizeBytes).IsRequired();
            b.Property(x => x.StorageKey).IsRequired().HasMaxLength(500);
            b.Property(x => x.UploadedAt).IsRequired();
            b.HasOne(x => x.Bug)
                .WithMany(bug => bug.Attachments)
                .HasForeignKey(x => x.BugId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Comment>(b =>
        {
            b.ToTable("comments");
            b.HasKey(x => x.Id);
            b.Property(x => x.Text).IsRequired().HasMaxLength(10000);
            b.Property(x => x.CreatedAt).IsRequired();
            b.HasOne(x => x.Bug)
                .WithMany(bug => bug.Comments)
                .HasForeignKey(x => x.BugId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Author)
                .WithMany(u => u.Comments)
                .HasForeignKey(x => x.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Fix>(b =>
        {
            b.ToTable("fixes");
            b.HasKey(x => x.Id);
            b.Property(x => x.SubmittedAt).IsRequired();
            b.Property(x => x.Comment).HasMaxLength(4000);
            b.HasIndex(x => new { x.BugId, x.SubmittedAt });
            b.HasOne(x => x.Bug)
                .WithMany(bug => bug.Fixes)
                .HasForeignKey(x => x.BugId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Developer)
                .WithMany(u => u.Fixes)
                .HasForeignKey(x => x.DeveloperId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Release)
                .WithMany(r => r.Fixes)
                .HasForeignKey(x => x.ReleaseId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.Review)
                .WithOne(r => r.Fix)
                .HasForeignKey<FixReview>(r => r.FixId)
                .OnDelete(DeleteBehavior.Cascade);
            b.OwnsMany(x => x.Links, link =>
            {
                link.ToTable("fix_change_links");
                link.WithOwner().HasForeignKey("FixId");
                link.Property<int>("Id");
                link.HasKey("Id");
                link.Property(l => l.Type).IsRequired().HasConversion<string>().HasMaxLength(32);
                link.Property(l => l.Url).IsRequired().HasMaxLength(2000);
            });
        });

        modelBuilder.Entity<FixReview>(b =>
        {
            b.ToTable("fix_reviews");
            b.HasKey(x => x.Id);
            b.Property(x => x.Verdict).IsRequired().HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.Comment).HasMaxLength(4000);
            b.Property(x => x.ReviewedAt).IsRequired();
            b.HasIndex(x => x.FixId).IsUnique();
            b.HasOne(x => x.Reviewer)
                .WithMany(u => u.Reviews)
                .HasForeignKey(x => x.ReviewerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<HistoryEntry>(b =>
        {
            b.ToTable("history_entries");
            b.HasKey(x => x.Id);
            b.Property(x => x.Field).IsRequired().HasMaxLength(100);
            b.Property(x => x.OldValue).HasMaxLength(4000);
            b.Property(x => x.NewValue).HasMaxLength(4000);
            b.Property(x => x.CreatedAt).IsRequired();
            b.HasIndex(x => new { x.BugId, x.CreatedAt });
            b.HasOne(x => x.Bug)
                .WithMany(bug => bug.History)
                .HasForeignKey(x => x.BugId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Initiator)
                .WithMany(u => u.HistoryEntries)
                .HasForeignKey(x => x.InitiatorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Notification>(b =>
        {
            b.ToTable("notifications");
            b.HasKey(x => x.Id);
            b.Property(x => x.Message).IsRequired().HasMaxLength(2000);
            b.Property(x => x.Read).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.HasIndex(x => new { x.RecipientId, x.Read });
            b.HasOne(x => x.Recipient)
                .WithMany(u => u.Notifications)
                .HasForeignKey(x => x.RecipientId)
                .OnDelete(DeleteBehavior.Cascade);
            b.HasOne(x => x.Bug)
                .WithMany(bug => bug.Notifications)
                .HasForeignKey(x => x.BugId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Cascade);
        });
        
        modelBuilder.Entity<RefreshToken>(b =>
        {
            b.ToTable("refresh_tokens");
            b.HasKey(x => x.Token);
            b.Property(x => x.Token).IsRequired().HasMaxLength(500);
            b.Property(x => x.UserId).IsRequired();
            b.Property(x => x.ExpiresAt).IsRequired();
            b.Property(x => x.CreatedAt).IsRequired();
            b.HasIndex(x => x.UserId);
            b.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}