using CommunityToolkit.Mvvm.ComponentModel;

namespace NavajaSuiza.Core.Models;

public partial class TaskItem : ObservableObject
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool IsCompleted { get; set; }

    public TaskImportance Importance { get; set; }
}
