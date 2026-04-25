using ProvaThesis.API.Models.Enums;

namespace ProvaThesis.API.Services.Abstractions;

public interface ICodeChunkingService
{
    IReadOnlyList<string> Chunk(string source, ChunkingStrategy strategy, int lengthMin, int lengthMax);
}
