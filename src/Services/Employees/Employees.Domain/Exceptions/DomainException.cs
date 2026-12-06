namespace Employees.Domain.Exceptions;

// Thrown when a business rule inside the domain is broken.
public class DomainException(string message) : Exception(message);
