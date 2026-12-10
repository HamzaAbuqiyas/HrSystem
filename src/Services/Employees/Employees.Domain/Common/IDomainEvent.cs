using MediatR;

namespace Employees.Domain.Common;

// The "announcement" contract: every domain event says "something happened" (past tense).
// INotification (from the tiny MediatR.Contracts package) lets MediatR deliver it to every handler.
public interface IDomainEvent : INotification;
