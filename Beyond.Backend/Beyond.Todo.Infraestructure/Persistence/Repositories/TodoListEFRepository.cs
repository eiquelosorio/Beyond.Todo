using Beyond.Todo.Application.Abstractions;
using Medallion.Threading;
using Microsoft.EntityFrameworkCore;

namespace Beyond.Todo.Infraestructure.Persistence.Repositories;

public class TodoListEFRepository : ITodoListRepository
{
    private readonly TodoEFDbContext _context;
    private readonly IDistributedLockProvider _lockProvider;

    public TodoListEFRepository(TodoEFDbContext context, IDistributedLockProvider lockProvider)
    {
        _context = context;
        _lockProvider = lockProvider;
    }
    public async Task<List<string>> GetAllCategories()
    {
        return await _context.TodoItemCategories.AsNoTracking()
            .Select(c => c.Category).ToListAsync();
    }

    public async Task<int> GetNextId()
    {
        // Acquire a distributed lock to ensure that Id generation is thread-safe across multiple instances
        IDistributedSynchronizationHandle? distributedLock = await _lockProvider.TryAcquireLockAsync("LockGetNextTodoItemId", TimeSpan.FromSeconds(3));

        if (distributedLock is null)
        {
            throw new Exception("Could not acquire TodoItem Id.");
        }

        using (distributedLock)
        {
            var max = await _context.TodoItems.AsNoTracking().MaxAsync(t => (int?)t.Id) ?? 0;
            return max + 1;
        }
    }
}
