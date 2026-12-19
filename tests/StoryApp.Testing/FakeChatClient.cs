using System.Collections.Concurrent;
using Microsoft.Extensions.AI;

namespace StoryApp.Testing;

/// <summary>
/// The model behind the AI writer in tests: answers every request with <paramref name="answer"/>, and remembers what it
/// was asked. Without an answer it fails every request, so the AI writer never takes its turn.
/// </summary>
public sealed class FakeChatClient(string? answer) : IChatClient
{
    private readonly ConcurrentQueue<IReadOnlyList<ChatMessage>> _requests = new();

    /// <summary>The messages of every request, in the order they came in.</summary>
    public IReadOnlyCollection<IReadOnlyList<ChatMessage>> Requests => _requests;

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        _requests.Enqueue([.. messages]);
        return answer is null
            ? throw new InvalidOperationException("This test host has no AI writer: its model gives no answer.")
            : Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, answer)));
    }

    public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
        throw new NotSupportedException("The AI writer does not stream.");

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

    public void Dispose()
    {
    }
}
