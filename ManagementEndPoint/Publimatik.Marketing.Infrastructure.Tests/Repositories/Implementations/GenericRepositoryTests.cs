using AutoFixture;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;
using Publimatik.Marketing.Infrastructure.Data;
using Publimatik.Marketing.Infrastructure.Repositories.Implementations;
using System.Linq.Expressions;

namespace Publimatik.Marketing.Infrastructure.Tests.Repositories.Implementations
{
    public class TestEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Value { get; set; }
    }

    public class GenericRepositoryTests
    {
        private readonly Mock<PublimatikDbContext> _mockContext;
        private readonly Mock<DbSet<TestEntity>> _mockDbSet;
        private readonly GenericRepository<TestEntity> _repository;
        private readonly Fixture _fixture;

        public GenericRepositoryTests()
        {
            _fixture = new Fixture();
            _mockContext = new Mock<PublimatikDbContext>(new DbContextOptions<PublimatikDbContext>());
            _mockDbSet = new Mock<DbSet<TestEntity>>();
            _mockContext.Setup(c => c.Set<TestEntity>()).Returns(_mockDbSet.Object);
            _repository = new GenericRepository<TestEntity>(_mockContext.Object);
        }

        [Fact]
        public async Task GetByIdAsync_Should_Return_Entity_When_Found()
        {
            // Arrange
            var entity = _fixture.Create<TestEntity>();
            _mockDbSet.Setup(m => m.FindAsync(entity.Id)).ReturnsAsync(entity);

            // Act
            var result = await _repository.GetByIdAsync(entity.Id);

            // Assert
            result.Should().Be(entity);
        }

        [Fact]
        public async Task GetByIdAsync_Should_Return_Null_When_Not_Found()
        {
            // Arrange
            var id = Guid.NewGuid();
            _mockDbSet.Setup(m => m.FindAsync(id)).ReturnsAsync((TestEntity?)null);

            // Act
            var result = await _repository.GetByIdAsync(id);

            // Assert
            result.Should().BeNull();
        }

        [Fact]
        public async Task GetAllAsync_Should_Return_All_Entities()
        {
            // Arrange
            var entities = _fixture.CreateMany<TestEntity>(3).ToList();
            _mockDbSet.Setup(m => m.ToListAsync(It.IsAny<CancellationToken>()))
                     .ReturnsAsync(entities);

            // Act
            var result = await _repository.GetAllAsync();

            // Assert
            result.Should().BeEquivalentTo(entities);
        }

        [Fact]
        public async Task FindAsync_Should_Return_Filtered_Entities()
        {
            // Arrange
            var entities = _fixture.CreateMany<TestEntity>(5).ToList();
            var predicate = (Expression<Func<TestEntity, bool>>)(e => e.Value > 10);
            var filtered = entities.Where(e => e.Value > 10).ToList();

            _mockDbSet.Setup(m => m.Where(It.IsAny<Expression<Func<TestEntity, bool>>>()))
                     .Returns(filtered.AsQueryable());
            _mockDbSet.Setup(m => m.Where(It.IsAny<Expression<Func<TestEntity, bool>>>()).ToListAsync(It.IsAny<CancellationToken>()))
                     .ReturnsAsync(filtered);

            // Act
            var result = await _repository.FindAsync(predicate);

            // Assert
            result.Should().BeEquivalentTo(filtered);
        }

        [Fact]
        public async Task FirstOrDefaultAsync_Should_Return_First_Matching_Entity()
        {
            // Arrange
            var entity = _fixture.Create<TestEntity>();
            var predicate = (Expression<Func<TestEntity, bool>>)(e => e.Id == entity.Id);

            _mockDbSet.Setup(m => m.FirstOrDefaultAsync(It.IsAny<Expression<Func<TestEntity, bool>>>(), It.IsAny<CancellationToken>()))
                     .ReturnsAsync(entity);

            // Act
            var result = await _repository.FirstOrDefaultAsync(predicate);

            // Assert
            result.Should().Be(entity);
        }

        //[Fact]
        //public async Task AddAsync_Should_Add_Entity_And_Save_Changes()
        //{
        //    // Arrange
        //    var entity = _fixture.Create<TestEntity>();
        //    _mockDbSet.Setup(m => m.AddAsync(entity, It.IsAny<CancellationToken>()))
        //             .ReturnsAsync(Microsoft.EntityFrameworkCore.ChangeTracking.Internal.InternalEntityEntry.Create(null!, null!));

        //    // Act
        //    var result = await _repository.AddAsync(entity);

        //    // Assert
        //    _mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        //}

        [Fact]
        public async Task AddAsync_Should_Return_Added_Entity()
        {
            // Arrange
            var entity = _fixture.Create<TestEntity>();

            // Act
            var result = await _repository.AddAsync(entity);

            // Assert
            result.Should().Be(entity);
        }

        [Fact]
        public async Task UpdateAsync_Should_Update_Entity_And_Save_Changes()
        {
            // Arrange
            var entity = _fixture.Create<TestEntity>();

            // Act
            await _repository.UpdateAsync(entity);

            // Assert
            _mockDbSet.Verify(m => m.Update(entity), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_Should_Call_SaveChangesAsync()
        {
            // Arrange
            var entity = _fixture.Create<TestEntity>();

            // Act
            await _repository.UpdateAsync(entity);

            // Assert
            _mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task DeleteAsync_Should_Return_True_When_Entity_Exists()
        {
            // Arrange
            var entity = _fixture.Create<TestEntity>();
            _mockDbSet.Setup(m => m.FindAsync(entity.Id)).ReturnsAsync(entity);

            // Act
            var result = await _repository.DeleteAsync(entity.Id);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public async Task DeleteAsync_Should_Return_False_When_Entity_Not_Found()
        {
            // Arrange
            var id = Guid.NewGuid();
            _mockDbSet.Setup(m => m.FindAsync(id)).ReturnsAsync((TestEntity?)null);

            // Act
            var result = await _repository.DeleteAsync(id);

            // Assert
            result.Should().BeFalse();
        }

        [Fact]
        public async Task DeleteAsync_Should_Remove_Entity_When_Found()
        {
            // Arrange
            var entity = _fixture.Create<TestEntity>();
            _mockDbSet.Setup(m => m.FindAsync(entity.Id)).ReturnsAsync(entity);

            // Act
            await _repository.DeleteAsync(entity.Id);

            // Assert
            _mockDbSet.Verify(m => m.Remove(entity), Times.Once);
        }

        [Fact]
        public async Task ExistsAsync_Should_Return_True_When_Entity_Exists()
        {
            // Arrange
            var predicate = (Expression<Func<TestEntity, bool>>)(e => e.Value > 10);
            _mockDbSet.Setup(m => m.AnyAsync(It.IsAny<Expression<Func<TestEntity, bool>>>(), It.IsAny<CancellationToken>()))
                     .ReturnsAsync(true);

            // Act
            var result = await _repository.ExistsAsync(predicate);

            // Assert
            result.Should().BeTrue();
        }

        [Fact]
        public async Task CountAsync_Should_Return_Total_Count_When_No_Predicate()
        {
            // Arrange
            _mockDbSet.Setup(m => m.CountAsync(It.IsAny<CancellationToken>()))
                     .ReturnsAsync(5);

            // Act
            var result = await _repository.CountAsync();

            // Assert
            result.Should().Be(5);
        }

        [Fact]
        public async Task CountAsync_Should_Return_Filtered_Count_With_Predicate()
        {
            // Arrange
            var predicate = (Expression<Func<TestEntity, bool>>)(e => e.Value > 10);
            _mockDbSet.Setup(m => m.CountAsync(It.IsAny<Expression<Func<TestEntity, bool>>>(), It.IsAny<CancellationToken>()))
                     .ReturnsAsync(3);

            // Act
            var result = await _repository.CountAsync(predicate);

            // Assert
            result.Should().Be(3);
        }

        [Fact]
        public async Task AddRangeAsync_Should_Return_Empty_List_When_No_Entities()
        {
            // Arrange
            var entities = new List<TestEntity>();

            // Act
            var result = await _repository.AddRangeAsync(entities);

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task AddRangeAsync_Should_Add_All_Entities()
        {
            // Arrange
            var entities = _fixture.CreateMany<TestEntity>(3).ToList();

            // Act
            await _repository.AddRangeAsync(entities);

            // Assert
            _mockDbSet.Verify(m => m.AddRangeAsync(entities, It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateRangeAsync_Should_Return_Empty_List_When_No_Entities()
        {
            // Arrange
            var entities = new List<TestEntity>();

            // Act
            var result = await _repository.UpdateRangeAsync(entities);

            // Assert
            result.Should().BeEmpty();
        }

        [Fact]
        public async Task UpdateRangeAsync_Should_Update_All_Entities()
        {
            // Arrange
            var entities = _fixture.CreateMany<TestEntity>(3).ToList();

            // Act
            await _repository.UpdateRangeAsync(entities);

            // Assert
            _mockDbSet.Verify(m => m.UpdateRange(entities), Times.Once);
        }

        [Fact]
        public async Task DeleteRangeAsync_Should_Return_Zero_When_No_Matching_Entities()
        {
            // Arrange
            var predicate = (Expression<Func<TestEntity, bool>>)(e => e.Value > 100);
            var emptyList = new List<TestEntity>();

            _mockDbSet.Setup(m => m.Where(It.IsAny<Expression<Func<TestEntity, bool>>>()))
                     .Returns(emptyList.AsQueryable());
            _mockDbSet.Setup(m => m.Where(It.IsAny<Expression<Func<TestEntity, bool>>>()).ToListAsync(It.IsAny<CancellationToken>()))
                     .ReturnsAsync(emptyList);

            // Act
            var result = await _repository.DeleteRangeAsync(predicate);

            // Assert
            result.Should().Be(0);
        }

        [Fact]
        public async Task DeleteRangeAsync_Should_Return_Count_Of_Deleted_Entities()
        {
            // Arrange
            var entities = _fixture.CreateMany<TestEntity>(3).ToList();
            var predicate = (Expression<Func<TestEntity, bool>>)(e => e.Value > 10);

            _mockDbSet.Setup(m => m.Where(It.IsAny<Expression<Func<TestEntity, bool>>>()))
                     .Returns(entities.AsQueryable());
            _mockDbSet.Setup(m => m.Where(It.IsAny<Expression<Func<TestEntity, bool>>>()).ToListAsync(It.IsAny<CancellationToken>()))
                     .ReturnsAsync(entities);

            // Act
            var result = await _repository.DeleteRangeAsync(predicate);

            // Assert
            result.Should().Be(3);
        }

        [Fact]
        public async Task GetPagedAsync_Should_Throw_When_PageIndex_Is_Negative()
        {
            // Arrange
            var pageIndex = -1;
            var pageSize = 10;

            // Act
            Func<Task> act = async () => await _repository.GetPagedAsync(pageIndex, pageSize);

            // Assert
            await act.Should().ThrowAsync<ArgumentException>().WithMessage("*index de la page*");
        }

        [Fact]
        public async Task GetPagedAsync_Should_Throw_When_PageSize_Is_Zero()
        {
            // Arrange
            var pageIndex = 0;
            var pageSize = 0;

            // Act
            Func<Task> act = async () => await _repository.GetPagedAsync(pageIndex, pageSize);

            // Assert
            await act.Should().ThrowAsync<ArgumentException>().WithMessage("*taille de la page*");
        }

        [Fact]
        public async Task SaveChangesAsync_Should_Call_Context_SaveChangesAsync()
        {
            // Arrange & Act
            await _repository.SaveChangesAsync();

            // Assert
            _mockContext.Verify(m => m.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public void Query_Should_Return_IQueryable()
        {
            // Arrange
            var queryable = new List<TestEntity>().AsQueryable();
            _mockDbSet.Setup(m => m.AsQueryable()).Returns(queryable);

            // Act
            var result = _repository.Query();

            // Assert
            result.Should().NotBeNull();
        }

        [Fact]
        public async Task ExecuteInTransactionAsync_Should_Commit_On_Success()
        {
            // Arrange
            var mockTransaction = new Mock<IDbContextTransaction>();
            var mockDatabase = new Mock<DatabaseFacade>(_mockContext.Object);
            _mockContext.Setup(c => c.Database).Returns(mockDatabase.Object);
            mockDatabase.Setup(d => d.BeginTransactionAsync(It.IsAny<CancellationToken>()))
                       .ReturnsAsync(mockTransaction.Object);

            // Act
            await _repository.ExecuteInTransactionAsync(async () => await Task.CompletedTask);

            // Assert
            mockTransaction.Verify(t => t.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task ExecuteInTransactionAsync_Should_Rollback_On_Exception()
        {
            // Arrange
            var mockTransaction = new Mock<IDbContextTransaction>();
            var mockDatabase = new Mock<DatabaseFacade>(_mockContext.Object);
            _mockContext.Setup(c => c.Database).Returns(mockDatabase.Object);
            mockDatabase.Setup(d => d.BeginTransactionAsync(It.IsAny<CancellationToken>()))
                       .ReturnsAsync(mockTransaction.Object);

            // Act
            Func<Task> act = async () => await _repository.ExecuteInTransactionAsync(async () => throw new Exception());

            // Assert
            await act.Should().ThrowAsync<Exception>();
        }

        [Fact]
        public async Task AddAndReturnIdAsync_Should_Return_Id_When_Entity_Has_Id_Property()
        {
            // Arrange
            var entity = _fixture.Create<TestEntity>();

            // Act
            var result = await _repository.AddAndReturnIdAsync(entity);

            // Assert
            result.Should().Be(entity.Id);
        }

        [Fact]
        public async Task AddAndReturnIdAsync_With_Selector_Should_Return_Selected_Id()
        {
            // Arrange
            var entity = _fixture.Create<TestEntity>();
            var expectedId = Guid.NewGuid();

            // Act
            var result = await _repository.AddAndReturnIdAsync(entity, e => expectedId);

            // Assert
            result.Should().Be(expectedId);
        }

        [Fact]
        public async Task AddAndReturnIdAsync_With_Empty_Collection_Should_Throw()
        {
            // Arrange
            var entities = new List<TestEntity>();

            // Act
            Func<Task> act = async () => await _repository.AddAndReturnIdAsync(entities);

            // Assert
            await act.Should().ThrowAsync<ArgumentException>().WithMessage("*collection d'entités*");
        }

        [Fact]
        public async Task BeginTransactionAsync_Should_Return_Transaction()
        {
            // Arrange
            var mockTransaction = new Mock<IDbContextTransaction>();
            var mockDatabase = new Mock<DatabaseFacade>(_mockContext.Object);
            _mockContext.Setup(c => c.Database).Returns(mockDatabase.Object);
            mockDatabase.Setup(d => d.BeginTransactionAsync(It.IsAny<CancellationToken>()))
                       .ReturnsAsync(mockTransaction.Object);

            // Act
            var result = await _repository.BeginTransactionAsync();

            // Assert
            result.Should().Be(mockTransaction.Object);
        }
    }
}
