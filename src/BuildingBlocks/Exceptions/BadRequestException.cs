namespace BuildingBlocks.Exceptions;

// Throw it when the client sent something wrong. The global handler turns it into 400.
public class BadRequestException(string message) : Exception(message);
