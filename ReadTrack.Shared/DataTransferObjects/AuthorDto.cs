namespace ReadTrack.Shared.DataTransferObjects;

public record AuthorDto(Guid Id, string Name, string MainGenre, string? WritingStyle);
