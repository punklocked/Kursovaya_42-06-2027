using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace Kursach.Models;

public partial class KnowledgeBaseDbContext : DbContext
{
    public KnowledgeBaseDbContext()
    {
    }

    public KnowledgeBaseDbContext(DbContextOptions<KnowledgeBaseDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Article> Articles { get; set; }

    public virtual DbSet<ArticleAttachment> ArticleAttachments { get; set; }

    public virtual DbSet<ArticleVersion> ArticleVersions { get; set; }

    public virtual DbSet<FavoriteArticle> FavoriteArticles { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Room> Rooms { get; set; }

    public virtual DbSet<RoomMember> RoomMembers { get; set; }

    public virtual DbSet<Section> Sections { get; set; }

    public virtual DbSet<User> Users { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=KnowledgeBaseDB;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Article>(entity =>
        {
            entity.HasKey(e => e.ArticleId).HasName("PK__Articles__9C6270E8D9FD49C0");

            entity.HasIndex(e => e.AuthorId, "IX_Articles_AuthorId");

            entity.HasIndex(e => e.SectionId, "IX_Articles_SectionId");

            entity.HasIndex(e => e.Status, "IX_Articles_Status");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())", "DF__Articles__Create__6477ECF3");
            entity.Property(e => e.CurrentVersion).HasDefaultValue(1, "DF__Articles__Curren__6383C8BA");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Draft", "DF__Articles__Status__628FA481");
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("(sysdatetime())", "DF__Articles__Update__656C112C");

            entity.HasOne(d => d.Author).WithMany(p => p.Articles)
                .HasForeignKey(d => d.AuthorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Articles_Users");

            entity.HasOne(d => d.Section).WithMany(p => p.Articles)
                .HasForeignKey(d => d.SectionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Articles_Sections");
        });

        modelBuilder.Entity<ArticleAttachment>(entity =>
        {
            entity.HasKey(e => e.AttachmentId).HasName("PK__ArticleA__442C64BE4EFF3756");

            entity.HasIndex(e => e.ArticleId, "IX_ArticleAttachments_ArticleId");

            entity.Property(e => e.FileName).HasMaxLength(255);
            entity.Property(e => e.FilePath).HasMaxLength(500);
            entity.Property(e => e.FileType).HasMaxLength(100);
            entity.Property(e => e.UploadedAt).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.Article).WithMany(p => p.ArticleAttachments)
                .HasForeignKey(d => d.ArticleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ArticleAttachments_Articles");
        });

        modelBuilder.Entity<ArticleVersion>(entity =>
        {
            entity.HasKey(e => e.VersionId).HasName("PK__ArticleV__16C6400F04C25185");

            entity.HasIndex(e => e.ArticleId, "IX_ArticleVersions_ArticleId");

            entity.HasIndex(e => new { e.ArticleId, e.VersionNumber }, "UQ_ArticleVersions_Article_Version").IsUnique();

            entity.Property(e => e.ChangeDescription).HasMaxLength(500);
            entity.Property(e => e.ChangedAt).HasDefaultValueSql("(sysdatetime())", "DF__ArticleVe__Chang__6D0D32F4");
            entity.Property(e => e.Title).HasMaxLength(200);

            entity.HasOne(d => d.Article).WithMany(p => p.ArticleVersions)
                .HasForeignKey(d => d.ArticleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ArticleVersions_Articles");
        });

        modelBuilder.Entity<FavoriteArticle>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.ArticleId }).HasName("PK_FavoriteArticles_User_Article");

            entity.HasOne(d => d.Article).WithMany()
                .HasForeignKey(d => d.ArticleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_FavoriteArticles_Articles");

            entity.HasOne(d => d.User).WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_FavoriteArticles_Users");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.RoleId).HasName("PK__Roles__8AFACE1A5E0E6EBD");

            entity.HasIndex(e => e.RoleName, "UQ__Roles__8A2B616073AF082A").IsUnique();

            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.RoleName).HasMaxLength(50);
        });

        modelBuilder.Entity<Room>(entity =>
        {
            entity.HasKey(e => e.RoomId).HasName("PK__Rooms__32863939FE77448F");

            entity.HasIndex(e => e.InviteCode, "UQ__Rooms__B8659E3948E98B97").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.InviteCode).HasMaxLength(32);
            entity.Property(e => e.RoomName).HasMaxLength(100);

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.Rooms)
                .HasForeignKey(d => d.CreatedByUserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Rooms_Users");
        });

        modelBuilder.Entity<RoomMember>(entity =>
        {
            entity.HasKey(e => new { e.RoomId, e.UserId }).HasName("PK_RoomMembers_Room_User");

            entity.HasIndex(e => e.UserId, "IX_RoomMembers_UserId");

            entity.Property(e => e.JoinedAt).HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.Role).WithMany()
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RoomMembers_Roles");

            entity.HasOne(d => d.Room).WithMany()
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RoomMembers_Rooms");

            entity.HasOne(d => d.User).WithMany()
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RoomMembers_Users");
        });

        modelBuilder.Entity<Section>(entity =>
        {
            entity.HasKey(e => e.SectionId).HasName("PK__Sections__80EF087232F87900");

            entity.HasIndex(e => e.RoomId, "IX_Sections_RoomId");

            entity.HasIndex(e => new { e.SectionId, e.RoomId }, "UQ_Sections_SectionId_RoomId").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysdatetime())");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.SectionName).HasMaxLength(100);

            entity.HasOne(d => d.Room).WithMany(p => p.Sections)
                .HasForeignKey(d => d.RoomId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Sections_Rooms");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("PK__Users__1788CC4C5065E460");

            entity.HasIndex(e => e.Login, "UQ__Users__5E55825BB015E240").IsUnique();

            entity.HasIndex(e => e.Email, "UQ__Users__A9D10534FD3D72F6").IsUnique();

            entity.Property(e => e.Bio).HasMaxLength(500);
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.Login).HasMaxLength(50);
            entity.Property(e => e.PasswordHash).HasMaxLength(500);
            entity.Property(e => e.RegistrationDate).HasDefaultValueSql("(sysdatetime())");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
