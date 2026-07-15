using HealthcareKnowledgeAssistant.Services;
using Microsoft.AspNetCore.Mvc;

namespace HealthcareKnowledgeAssistant.Controllers
{
    [ApiController]
    [Route("api/documents")]
    public class DocumentsController : ControllerBase
    {
        private readonly PdfTextExtractor _pdfTextExtractor;
        private readonly ChunkingService _chunkingService;
        private readonly GeminiEmbeddingService _embeddingService;
        private readonly QdrantService _qdrantService;
        private readonly DocumentChunkStore _chunkStore;

        public DocumentsController(
         PdfTextExtractor pdfTextExtractor,
         ChunkingService chunkingService,
         GeminiEmbeddingService embeddingService,
         QdrantService qdrantService,
         DocumentChunkStore chunkStore)
        {
            _pdfTextExtractor = pdfTextExtractor;
            _chunkingService = chunkingService;
            _embeddingService = embeddingService;
            _qdrantService = qdrantService;
            _qdrantService = qdrantService;
            _chunkStore = chunkStore;
        }
        [HttpDelete("reset")]
        public async Task<IActionResult> Reset()
        {
            await _qdrantService.ResetCollectionAsync();
            _chunkStore.Clear();
            return Ok(new
            {
                message = "Qdrant collection reset successfully."
            });
        }
        [HttpGet]
        public async Task<IActionResult> GetDocuments()
        {
            var sources = await _qdrantService.GetSourcesAsync();

            return Ok(new
            {
                documents = sources
            });
        }
        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
        {
            var stats = await _qdrantService.GetStatsAsync();

            return Ok(stats);
        }
        [HttpPost("upload")]
        public async Task<IActionResult> UploadPdf(IFormFile file, 
                        [FromForm] string department = "General",
                        [FromForm] string documentType = "KnowledgeBase")
        {
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            if (!file.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                return BadRequest("Only PDF files are supported.");

            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "Uploads");
            Directory.CreateDirectory(uploadsFolder);

            var filePath = Path.Combine(uploadsFolder, file.FileName);

            await using (var stream = System.IO.File.Create(filePath))
            {
                await file.CopyToAsync(stream);
            }

            var pages = _pdfTextExtractor.ExtractPages(filePath, file.FileName);
            var chunks = _chunkingService.ChunkPages(pages,
                            department,
                            documentType);
            _chunkStore.AddChunks(chunks);
            var embeddings = new List<float[]>();

            foreach (var chunk in chunks)
            {
                var embedding = await _embeddingService.GenerateEmbeddingAsync(chunk.Text);
                embeddings.Add(embedding);
            }
            //save to vector database(Qdrant)
            await _qdrantService.UpsertChunksAsync(chunks, embeddings);

            return Ok(new
            {
                message = "PDF uploaded, chunked, embedded, and stored in Qdrant.",
                file = file.FileName,
                department,
                documentType,
                pagesExtracted = pages.Count,
                chunksCreated = chunks.Count,
                firstChunkPreview = chunks.FirstOrDefault()?.Text[..Math.Min(300, chunks.FirstOrDefault()?.Text.Length ?? 0)]
            });
        }
    }
}
