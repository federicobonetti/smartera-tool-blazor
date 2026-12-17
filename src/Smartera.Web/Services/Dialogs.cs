namespace Smartera.Web.Services;

public enum MessageKind { Error, Warning, Info }

// Opens a yes/no question or a message from any page; MainLayout shows them, newest on top.
public class Dialogs
{
    public sealed class Request
    {
        internal Request(string? title, string text, MessageKind? message)
        {
            Title = title;
            Text = text;
            Message = message;
        }

        public string? Title { get; }
        public string Text { get; }
        public MessageKind? Message { get; } // null for a yes/no question
        internal TaskCompletionSource<bool> Answer { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private readonly List<Request> open = [];

    public event Action? Changed;
    public IReadOnlyList<Request> Open => open;

    // True for yes; Escape counts as no.
    public Task<bool> ConfirmAsync(string text, string? title = null) => Show(new Request(title, text, null));

    // Titled with the existing keys error, warning and info.
    public Task MessageAsync(MessageKind kind, string text) =>
        Show(new Request(Localization.CapGet(kind.ToString().ToLowerInvariant()), text, kind));

    public void Close(Request request, bool answer)
    {
        if (!open.Remove(request)) return;
        Changed?.Invoke();
        request.Answer.TrySetResult(answer);
    }

    private Task<bool> Show(Request request)
    {
        open.Add(request);
        Changed?.Invoke();
        return request.Answer.Task;
    }
}
