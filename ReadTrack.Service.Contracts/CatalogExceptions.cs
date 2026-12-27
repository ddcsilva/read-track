namespace ReadTrack.Service.Contracts;

public sealed class NotFoundException(string message) : Exception(message);
public sealed class AuthorHasBooksException() : Exception("Remova ou transfira os livros antes de excluir o autor.");
