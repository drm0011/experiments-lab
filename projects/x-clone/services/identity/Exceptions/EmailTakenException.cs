namespace Identity.Service.Exceptions;

public class EmailTakenException(string email) : Exception($"Email '{email}' is already registered.");
