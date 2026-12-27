using System.Linq.Expressions;

namespace AppointMe.Shared.Jobs;

public interface IRecurringJobScheduler
{
    void AddOrUpdate<TJob>(
        string jobId,
        Expression<Func<TJob, Task>> methodCall,
        string cronExpression);

    /// <summary>Removes a job that an earlier run scheduled. A job stays scheduled across restarts until it's removed.</summary>
    void RemoveIfExists(string jobId);
}
