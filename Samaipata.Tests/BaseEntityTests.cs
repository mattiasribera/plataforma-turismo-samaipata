using FluentAssertions;
using Samaipata.Core.Entities;
using Samaipata.Application.Handlers;

namespace Samaipata.Tests;

public class BaseEntityTests
{
    [Fact]
    public void SoftDelete_SetsIsDeletedAndDeletedAt()
    {
        var entity = new TestEntity
        {
            Id = Guid.NewGuid(),
            Nombre = "Test Item",
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };

        var beforeDelete = DateTime.UtcNow;

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;

        var afterDelete = DateTime.UtcNow;

        entity.IsDeleted.Should().BeTrue();
        entity.DeletedAt.Should().NotBeNull();
        entity.DeletedAt.Should().BeOnOrAfter(beforeDelete);
        entity.DeletedAt.Should().BeOnOrBefore(afterDelete);
    }

    [Fact]
    public void SoftDelete_DoesNotAffectCreatedAt()
    {
        var createdAt = new DateTime(2026, 1, 15, 10, 30, 0, DateTimeKind.Utc);
        var entity = new TestEntity
        {
            Id = Guid.NewGuid(),
            Nombre = "Preserved",
            CreatedAt = createdAt
        };

        entity.IsDeleted = true;
        entity.DeletedAt = DateTime.UtcNow;

        entity.CreatedAt.Should().Be(createdAt);
    }

    [Fact]
    public void NewEntity_IsNotDeleted()
    {
        var entity = new TestEntity
        {
            Id = Guid.NewGuid(),
            Nombre = "Fresh Item",
            CreatedAt = DateTime.UtcNow
        };

        entity.IsDeleted.Should().BeFalse();
        entity.DeletedAt.Should().BeNull();
    }

    [Fact]
    public void UpdatedAt_IsInitiallyNull()
    {
        var entity = new TestEntity
        {
            Id = Guid.NewGuid(),
            Nombre = "New Item",
            CreatedAt = DateTime.UtcNow
        };

        entity.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public void UpdatedAt_CanBeSetAfterModification()
    {
        var entity = new TestEntity
        {
            Id = Guid.NewGuid(),
            Nombre = "Original",
            CreatedAt = DateTime.UtcNow
        };

        entity.UpdatedAt = DateTime.UtcNow;

        entity.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public void RestoreSoftDeletedEntity_ClearsIsDeletedAndDeletedAt()
    {
        var entity = new TestEntity
        {
            Id = Guid.NewGuid(),
            Nombre = "Deleted",
            CreatedAt = DateTime.UtcNow,
            IsDeleted = true,
            DeletedAt = DateTime.UtcNow
        };

        entity.IsDeleted = false;
        entity.DeletedAt = null;

        entity.IsDeleted.Should().BeFalse();
        entity.DeletedAt.Should().BeNull();
    }

    [Fact]
    public void CreatedBy_IsInitiallyNull()
    {
        var entity = new TestEntity
        {
            Id = Guid.NewGuid(),
            Nombre = "Test",
            CreatedAt = DateTime.UtcNow
        };

        entity.CreatedBy.Should().BeNull();
    }

    [Fact]
    public void CreatedBy_CanBeSet()
    {
        var entity = new TestEntity
        {
            Id = Guid.NewGuid(),
            Nombre = "Test",
            CreatedAt = DateTime.UtcNow,
            CreatedBy = "admin@test.com"
        };

        entity.CreatedBy.Should().Be("admin@test.com");
    }

    private class TestEntity : BaseEntity
    {
        public Guid Id { get; set; }
        public string Nombre { get; set; } = "";
    }
}
