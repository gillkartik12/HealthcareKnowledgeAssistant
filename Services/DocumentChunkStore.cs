using HealthcareKnowledgeAssistant.Models;

namespace HealthcareKnowledgeAssistant.Services;

public class DocumentChunkStore
{
    private readonly List<DocumentChunk> _chunks;
    private readonly string _filePath;
    private readonly object _lock = new();

    public DocumentChunkStore(IHostEnvironment env)
    {
        _filePath = JsonFileStore.GetDataPath(env, "chunks.json");
        _chunks = JsonFileStore.Load<DocumentChunk>(_filePath);
    }

    public void AddChunks(List<DocumentChunk> chunks)
    {
        lock (_lock)
        {
            // Re-uploading a document replaces its chunks instead of duplicating them.
            var sources = chunks
                .Select(x => x.Source)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            _chunks.RemoveAll(x => sources.Contains(x.Source));
            _chunks.AddRange(chunks);
            JsonFileStore.Save(_filePath, _chunks);
        }
    }

    public List<DocumentChunk> GetChunks()
    {
        lock (_lock)
        {
            return _chunks.ToList();
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _chunks.Clear();
            JsonFileStore.Save(_filePath, _chunks);
        }
    }
}
