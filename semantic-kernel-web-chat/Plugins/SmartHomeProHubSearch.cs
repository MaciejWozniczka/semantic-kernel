using System.Text.Json.Serialization;
using Azure;
using Azure.Search.Documents;
using Azure.Search.Documents.Indexes;
using Azure.Search.Documents.Models;
using Microsoft.Extensions.AI;

namespace Chat.Plugins;

/// <summary>
/// Udostepnia wyszukiwanie informacji o produkcie SmartHome Pro Hub w Azure AI Search.
/// </summary>
public class SmartHomeProHubSearch
{
    private readonly IEmbeddingGenerator<string, Embedding<float>> _embeddingGenerator;
    private readonly SearchIndexClient _indexClient;
    private readonly string _indexName;
    public SmartHomeProHubSearch(IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator, SearchIndexClient indexClient, IConfiguration configuration)
    {
        _embeddingGenerator = embeddingGenerator;
        _indexClient = indexClient;
        _indexName = configuration.GetValue<string>("AzureAISearch:ProductIndexName");
    }

    [KernelFunction("search_smarthome_pro_hub")]
    [Description("Use this to search the SmartHome Pro Hub knowledge base in Azure AI Search. Always use this before answering product questions about SmartHome Pro Hub features, pricing, setup, manuals, compatibility, or troubleshooting.")]
    [return: Description("Returns knowledge base matches for SmartHome Pro Hub with snippet content, citation, and confidence score.")]
    public async Task<IList<SmartHomeProHubSearchResult>> SearchAsync(
        [Description("The original user question about SmartHome Pro Hub, kept close to natural language.")] string query)
    {
        SearchClient searchClient = _indexClient.GetSearchClient(_indexName);
        SearchOptions textSearchOptions = new()
        {
            Size = 5,
        };
        textSearchOptions.SearchFields.Add("snippet");

        // Najpierw probujemy klasycznego wyszukiwania po tresci, bo jest tansze i daje
        // najbardziej przewidywalne wyniki, gdy pytanie uzytkownika zawiera konkretne frazy z bazy wiedzy.
        var textResults = await ExecuteSearchAsync(searchClient, query, textSearchOptions);
        if (textResults.Count > 0)
        {
            return textResults;
        }

        // Gdy proste dopasowanie tekstowe nic nie zwroci, przechodzimy do wyszukiwania
        // semantycznego po embeddingu tego samego pytania.
        var embedding = await _embeddingGenerator.GenerateAsync(query);
        VectorizedQuery vectorQuery = new(embedding.Vector);
        vectorQuery.Fields.Add("snippet_vector");

        SearchOptions hybridSearchOptions = new()
        {
            Size = 5,
            VectorSearch = new()
            {
                Queries = { vectorQuery }
            }
        };

        return await ExecuteSearchAsync(searchClient, query, hybridSearchOptions);
    }

    private static async Task<List<SmartHomeProHubSearchResult>> ExecuteSearchAsync(
        SearchClient searchClient,string query,SearchOptions searchOptions)
    {
        Response<SearchResults<SmartHomeProHubIndexSchema>> response =
            await searchClient.SearchAsync<SmartHomeProHubIndexSchema>(query, searchOptions);

        List<SmartHomeProHubSearchResult> scoredResults = [];
        List<SmartHomeProHubSearchResult> fallbackResults = [];

        await foreach (SearchResult<SmartHomeProHubIndexSchema> result in response.Value.GetResultsAsync())
        {
            SmartHomeProHubSearchResult mappedResult = new()
            {
                Content = result.Document.Snippet,
                Citation = GetCitation(result.Document),
                Score = result.Score
            };

            // Zachowujemy kilka pierwszych wynikow jako fallback na wypadek, gdyby zadne
            // nie przekroczyly progu zaufania ustawionego nizej.
            if (fallbackResults.Count < 3)
            {
                fallbackResults.Add(mappedResult);
            }

            // Preferujemy wyniki z sensownym score, ale nie zwracamy pustej listy tylko dlatego,
            // ze indeks nie ocenil dokumentow wystarczajaco wysoko.
            if (result.Score is not null && result.Score >= 0.7)
            {
                scoredResults.Add(mappedResult);
            }
        }

        return scoredResults.Count > 0 ? scoredResults : fallbackResults;
    }

    private static string? GetCitation(SmartHomeProHubIndexSchema document)
    {
        // Kolejnosc odzwierciedla preferowane zrodlo cytowania: najpierw pelna sciezka do pliku,
        // potem identyfikator fragmentu nadrzednego, a na koncu ogolny identyfikator dokumentu.
        return document.MetadataStoragePath ?? document.SnippetParentId ?? document.ParentId;
    }

    private sealed class SmartHomeProHubIndexSchema
    {
        [JsonPropertyName("uid")]
        public string? Uid { get; set; }

        [JsonPropertyName("parent_id")]
        public string? ParentId { get; set; }

        [JsonPropertyName("snippet_parent_id")]
        public string? SnippetParentId { get; set; }

        [JsonPropertyName("snippet")]
        public string? Snippet { get; set; }

        [JsonPropertyName("metadata_storage_path")]
        public string? MetadataStoragePath { get; set; }
    }
}

public class SmartHomeProHubSearchResult
{
    public string? Content { get; set; }
    public string? Citation { get; set; }
    public double? Score { get; set; }
}
