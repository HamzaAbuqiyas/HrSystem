namespace Employees.Domain.Common;

// The "boss" of a group of objects. Changes go through it, and it keeps a list of its announcements.
public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = [];

    // Everyone can READ the announcements. Only the boss itself can ADD one.
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    // Called when the announcements are sent (DispatchDomainEventsInterceptor), so they aren't sent twice.
    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
