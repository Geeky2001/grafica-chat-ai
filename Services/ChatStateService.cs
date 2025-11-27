using Microsoft.Extensions.AI;

namespace GraficaChat.Services;

/// <summary>
/// Servizio per salvare e ripristinare lo stato della Chat AI
/// </summary>
public class ChatStateService
{
    private List<ChatMessage> _messages = new();
    private string? _conversationId;
    private int _statefulMessageCount;

    public List<ChatMessage> Messages
    {
        get => _messages;
        set => _messages = value ?? new();
    }

    public string? ConversationId
    {
        get => _conversationId;
        set => _conversationId = value;
    }

    public int StatefulMessageCount
    {
        get => _statefulMessageCount;
        set => _statefulMessageCount = value;
    }

    public void SaveState(List<ChatMessage> messages, string? conversationId, int statefulMessageCount)
    {
        _messages = new List<ChatMessage>(messages);
        _conversationId = conversationId;
        _statefulMessageCount = statefulMessageCount;
    }

    public void ClearState()
    {
        _messages.Clear();
        _conversationId = null;
        _statefulMessageCount = 0;
    }

    public bool HasSavedState()
    {
        return _messages.Count > 0;
    }
}
