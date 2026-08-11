using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using System.IO;
using System.Threading.Tasks;
using System;

namespace PdfRevealApp.Pages;

public class RuleBusinessException : Exception
{
    public RuleBusinessException(string message, Exception innerException) : base(message, innerException) { }
}

public class IndexModel : PageModel
{
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(ILogger<IndexModel> logger)
    {
        _logger = logger;
    }

    [BindProperty]
    public IFormFile? PdfFile { get; set; }

    public string? Message { get; set; }
    public int? TotalPaginas { get; set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (PdfFile == null || PdfFile.Length == 0)
        {
            Message = "Por favor, selecione um arquivo PDF.";
            return Page();
        }

        try
        {
            using var memoryStream = new MemoryStream();
            await PdfFile.CopyToAsync(memoryStream);
            var fileBytes = memoryStream.ToArray();

            using var stream = new MemoryStream(fileBytes);
            PdfDocument document = null;

            try 
            {
                // Primeira tentativa: abrir no modo Import (para leitura)
                document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
            }
            catch (PdfReaderException ex) when (IsPasswordProtectedPdf(ex))
            {
                // Se falhou pedindo senha, resetamos o stream
                stream.Position = 0;

                // Segunda tentativa: Simulamos o comportamento do navegador 
                // fornecendo uma string vazia ("") como "Senha de Usuário".
                // Em PDFs que têm apenas "Senha do Proprietário", isso permite a leitura sem exceção.
                document = PdfReader.Open(stream, "", PdfDocumentOpenMode.Import);
            }

            if (document != null) 
            {
                TotalPaginas = document.PageCount;
                Message = "Arquivo lido com sucesso (sem ocasionar exceção final)!";
                document.Dispose();
            }
        }
        catch (PdfReaderException ex) when (IsPasswordProtectedPdf(ex))
        {
            // Se cair aqui, é porque nem a senha vazia funcionou (o PDF possui "Senha de Usuário" obrigatória)
            throw new RuleBusinessException("O arquivo PDF está protegido por senha de leitura (User Password). Remova a proteção e envie novamente.", ex);
        }
        catch (Exception ex)
        {
            Message = $"Erro ao ler PDF: {ex.Message}";
        }

        return Page();
    }

    private bool IsPasswordProtectedPdf(PdfReaderException ex)
    {
        // Verifica se a exceção indica que o PDF tem senha ou é criptografado.
        return ex.Message.Contains("password", StringComparison.OrdinalIgnoreCase) || 
               ex.Message.Contains("protected", StringComparison.OrdinalIgnoreCase) ||
               ex.Message.Contains("encryption", StringComparison.OrdinalIgnoreCase);
    }
}
