using Ardalis.Specification.EntityFrameworkCore;
using ConfHub.Application.Common.Exceptions;
using ConfHub.Application.Common.Persistence;
using ConfHub.Domain.Common;
using ConfHub.Domain.Registrations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ConfHub.Infrastructure.Persistence;

// Repository chung cho mọi aggregate root. RepositoryBase (Ardalis) đã có sẵn Add/Update/Delete,
// GetById, List/FirstOrDefault theo Specification; các hàm ghi đều gọi SaveChangesAsync bên dưới.
public sealed class EfRepository<T> : RepositoryBase<T>, IRepository<T>, IReadRepository<T>
    where T : class, IAggregateRoot
{
    // SQL Server: 2601 = trùng unique index, 2627 = trùng unique constraint.
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    private readonly ConfHubDbContext _dbContext;
    private readonly DomainEventPublisher _domainEventPublisher;

    public EfRepository(ConfHubDbContext dbContext, DomainEventPublisher domainEventPublisher)
        : base(dbContext)
    {
        _dbContext = dbContext;
        _domainEventPublisher = domainEventPublisher;
    }

    // Publish domain event vào outbox trước, rồi mới lưu → dữ liệu và message cùng 1 transaction.
    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _domainEventPublisher.PublishAsync(_dbContext, cancellationToken);

        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Concurrency token (vd TicketType.HeldCount) đã bị request khác đổi sau khi mình đọc → BR52.
            throw new ConflictException(RegistrationErrorCodes.ConcurrencyConflict, "The data was changed by someone else. Please try again.");
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            // Hai request cùng lúc vượt qua bước kiểm tra trùng (vd cùng email) → CSDL chặn lại.
            throw new ConflictException("Duplicate", "The record already exists.");
        }
    }

    public async Task ReplaceRangeAsync(IEnumerable<T> removed, IEnumerable<T> added, CancellationToken cancellationToken = default)
    {
        _dbContext.Set<T>().RemoveRange(removed);
        _dbContext.Set<T>().AddRange(added);
        await SaveChangesAsync(cancellationToken);
    }

    // Không commit (work ném lỗi) thì transaction bị dispose → SQL Server hủy mọi thay đổi đã lưu bên trong.
    public async Task RunInTransactionAsync(Func<Task> work, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        await work();
        await transaction.CommitAsync(cancellationToken);
    }

    private static bool IsUniqueViolation(DbUpdateException exception)
    {
        return exception.InnerException is SqlException sqlException
            && (sqlException.Number == UniqueIndexViolation || sqlException.Number == UniqueConstraintViolation);
    }
}
