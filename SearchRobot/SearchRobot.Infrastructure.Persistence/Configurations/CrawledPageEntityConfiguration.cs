using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SearchRobot.Infrastructure.Persistence.Entities;

namespace SearchRobot.Infrastructure.Persistence.Configurations;

public class CrawledPageEntityConfiguration : IEntityTypeConfiguration<CrawledPageEntity>
{
    public void Configure(EntityTypeBuilder<CrawledPageEntity> builder)
    {
        builder.ToTable("crawled_pages");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id)
            .HasColumnName("id")
            .HasDefaultValueSql("gen_random_uuid()");

        builder.Property(e => e.SourceUrl)
            .HasColumnName("source_url")
            .IsRequired();

        builder.Property(e => e.ReferrerUrl)
            .HasColumnName("referrer_url");

        builder.Property(e => e.Domain)
            .HasColumnName("domain")
            .IsRequired();

        builder.Property(e => e.RootDomain)
            .HasColumnName("root_domain")
            .IsRequired();

        builder.Property(e => e.ContentHash)
            .HasColumnName("content_hash")
            .HasMaxLength(64);

        // Метаданные страницы
        builder.Property(e => e.Title).HasColumnName("title");
        builder.Property(e => e.Description).HasColumnName("description");
        builder.Property(e => e.Keywords).HasColumnName("keywords");
        builder.Property(e => e.Language).HasColumnName("language").HasMaxLength(10);
        builder.Property(e => e.CanonicalUrl).HasColumnName("canonical_url");
        builder.Property(e => e.Author).HasColumnName("author");
        builder.Property(e => e.PublishedDate).HasColumnName("published_date");

        // Open Graph
        builder.Property(e => e.OgTitle).HasColumnName("og_title");
        builder.Property(e => e.OgDescription).HasColumnName("og_description");
        builder.Property(e => e.OgImage).HasColumnName("og_image");

        // Контент
        builder.Property(e => e.TextContent).HasColumnName("text_content");
        builder.Property(e => e.WordCount).HasColumnName("word_count");
        builder.Property(e => e.ContentSize).HasColumnName("content_size");

        // Ссылки и изображения — jsonb
        builder.Property(e => e.Links)
            .HasColumnName("links")
            .HasColumnType("jsonb");

        builder.Property(e => e.ExternalLinks)
            .HasColumnName("external_links")
            .HasColumnType("jsonb");

        builder.Property(e => e.InternalLinks)
            .HasColumnName("internal_links")
            .HasColumnType("jsonb");

        builder.Property(e => e.Images)
            .HasColumnName("images")
            .HasColumnType("jsonb");

        // Служебное
        builder.Property(e => e.CrawledAt).HasColumnName("crawled_at");
        builder.Property(e => e.HasError).HasColumnName("has_error");
        builder.Property(e => e.ErrorMessage).HasColumnName("error_message");

        // Индексы
        builder.HasIndex(e => e.SourceUrl)
            .IsUnique()
            .HasDatabaseName("ix_crawled_pages_source_url");

        builder.HasIndex(e => e.ContentHash)
            .HasDatabaseName("ix_crawled_pages_content_hash");

        builder.HasIndex(e => e.Domain)
            .HasDatabaseName("ix_crawled_pages_domain");

        builder.HasIndex(e => e.RootDomain)
            .HasDatabaseName("ix_crawled_pages_root_domain");

        builder.HasIndex(e => e.CrawledAt)
            .HasDatabaseName("ix_crawled_pages_crawled_at");
    }
}
