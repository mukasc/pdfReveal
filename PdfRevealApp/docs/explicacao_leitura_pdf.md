# Leitura de PDFs Protegidos com PdfSharp

## O Problema
Ao tentar abrir um arquivo PDF com o **PdfSharp** usando o comando padrão `PdfReader.Open(stream)`, a biblioteca pode lançar uma exceção de leitura (`PdfReaderException`), mesmo que o PDF possa ser aberto normalmente e sem senha em navegadores como Chrome ou Edge.

Isso acontece porque a especificação do formato PDF permite dois tipos diferentes de senhas:
1. **User Password (Senha de Usuário):** Necessária apenas para abrir e visualizar o arquivo.
2. **Owner Password (Senha de Proprietário):** Necessária para alterar as permissões do documento (como copiar texto, imprimir ou modificar o arquivo).

O que acontece é que muitos PDFs possuem **apenas a Senha de Proprietário (Owner Password)** e não possuem a Senha de Usuário.

Quando você abre o arquivo no navegador, ele tenta automaticamente usar uma "senha vazia" (`""`). Como não há Senha de Usuário, a senha vazia funciona e o documento abre no modo "somente leitura".

O **PdfSharp**, por padrão, tenta abrir todos os documentos no modo **Modificação** (`PdfDocumentOpenMode.Modify`). Como o documento está bloqueado para modificações pela Senha de Proprietário, a biblioteca bloqueia o acesso e lança uma `PdfReaderException` logo de cara.

---

## A Solução (O "Truque" da Senha Vazia)

Para contornar o problema e ler as informações do PDF (como o número de páginas, por exemplo) sem causar exceções no PdfSharp e sem precisar ter a Senha do Proprietário, precisamos imitar o comportamento dos navegadores. 

Nós forçamos a leitura em modo de importação (read-only) e, se o arquivo barrar, testamos a senha vazia:

```csharp
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using System.IO;
using System;

// ... (código que transforma IFormFile em stream de memória)

PdfDocument document = null;

try 
{
    // Primeira tentativa: abrir no modo Import (para leitura normal)
    document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
}
catch (PdfReaderException ex) when (IsPasswordProtectedPdf(ex))
{
    // Se falhou por proteção, resetamos a posição do stream para o início
    stream.Position = 0;

    // Segunda tentativa: Simulamos o comportamento do navegador fornecendo
    // uma string vazia ("") como "Senha de Usuário".
    // Se o PDF tiver apenas a "Senha de Proprietário", ele vai abrir sem exceção!
    document = PdfReader.Open(stream, "", PdfDocumentOpenMode.Import);
}

// Usando o documento com sucesso
if (document != null) 
{
    int paginas = document.PageCount;
    // Faça sua lógica aqui...
    
    document.Dispose();
}

// Função auxiliar para verificar mensagens do PdfSharp
private bool IsPasswordProtectedPdf(PdfReaderException ex)
{
    // Verifica se a exceção indica que o PDF tem senha ou é criptografado.
    return ex.Message.Contains("password", StringComparison.OrdinalIgnoreCase) || 
           ex.Message.Contains("protected", StringComparison.OrdinalIgnoreCase) ||
           ex.Message.Contains("encryption", StringComparison.OrdinalIgnoreCase);
}
```

### O Último Nível de Validação
Se, após passar a string vazia (`""`), o PdfSharp ainda estourar a exceção, isso significa que o PDF **possui** uma Senha de Usuário obrigatória. Nesse caso, a abertura do arquivo está realmente bloqueada, até mesmo para leitura básica no navegador, e você precisaria notificar o usuário para desproteger o arquivo.
