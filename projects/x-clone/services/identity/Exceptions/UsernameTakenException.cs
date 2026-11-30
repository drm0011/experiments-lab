namespace Identity.Service.Exceptions;

public class UsernameTakenException(string username) : Exception($"Username '{username}' is already taken.");
