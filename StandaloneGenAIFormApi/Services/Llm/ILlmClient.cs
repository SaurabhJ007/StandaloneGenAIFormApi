namespace FormsSplitter.Api.Services.Llm;

public interface ILlmClient
{
    Task<string> SendAsync(string prompt);
}