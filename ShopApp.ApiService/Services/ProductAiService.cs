using System.Text.Json;
using OpenAI;

public class ProductAiService
{
    private readonly ChatService _chat;
    private readonly IProductRepository _products;
    private readonly IReviewRepository _reviews;

    public ProductAiService(ChatService chat, IProductRepository products, IReviewRepository reviews)
    {
        _chat = chat;
        _products = products;
        _reviews = reviews;
    }

    public async Task<string> AskAsync(string question)
    {
        // 1. Recupera i dati dal DB
        var products = await _products.GetAllAsync();
        var reviews = await _reviews.GetAllAsync();

        // 2. Serializza i dati in JSON
        var productsJson = JsonSerializer.Serialize(products);
        var reviewsJson = JsonSerializer.Serialize(reviews);

        // 3. Costruisci il prompt
        var prompt = $@"
        Sei un assistente per un e-commerce.
        Usa SOLO i dati forniti qui sotto per rispondere.

        PRODOTTI:
        {productsJson}

        RECENSIONI:
        {reviewsJson}

        DOMANDA UTENTE:
        {question}

        Rispondi in modo chiaro e utile.
        ";

        // 4. Chiamata all’AI
        return await _chat.GetChatResponseAsync(prompt);
    }
}
