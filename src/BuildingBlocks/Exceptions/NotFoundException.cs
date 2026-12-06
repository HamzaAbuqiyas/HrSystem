namespace BuildingBlocks.Exceptions;

// Throw it when something doesn't exist. The global handler turns it into 404.
public class NotFoundException(string message) : Exception(message);
