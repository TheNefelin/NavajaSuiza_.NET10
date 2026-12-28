using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using NavajaSuiza.Core.Interfaces;
using NavajaSuiza.Core.Models;

namespace NavajaSuiza.Core.ViewModels;

public partial class TaskEditorViewModel : BaseViewModel
{
    private readonly ITaskGroupsRepository _taskGroupsRepository;
    private readonly INavigationService _navigationService;
    private readonly ILanguageService _languageService;
    private readonly IReminderScheduler _reminderScheduler;
    private readonly ILogger<TaskEditorViewModel> _logger;

    private int _editingId;
    private DateTime _editingCreatedAt;
    private bool _hadReminder;

    [ObservableProperty]
    public partial string TitleText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string NewTaskTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial TaskImportance SelectedImportance { get; set; } = TaskImportance.Low;

    [ObservableProperty]
    public partial ObservableCollection<TaskItem> TaskItems { get; set; } = new();

    [ObservableProperty]
    public partial bool IsEditing { get; set; }

    [ObservableProperty]
    public partial string PageTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasReminder { get; set; }

    [ObservableProperty]
    public partial DateTime ReminderDate { get; set; } = DateTime.Today;

    [ObservableProperty]
    public partial TimeSpan ReminderTime { get; set; }

    partial void OnHasReminderChanged(bool value)
    {
        if (!value)
            return;

        // Si el recordatorio quedaría en el pasado (hora 00:00 por defecto), se propone una hora útil.
        if (ReminderDate.Date.Add(ReminderTime) > DateTime.Now)
            return;

        var suggested = DateTime.Now.AddMinutes(5);
        ReminderDate = suggested.Date;
        ReminderTime = suggested.TimeOfDay;
    }

    public TaskEditorViewModel(
        ITaskGroupsRepository taskGroupsRepository,
        INavigationService navigationService,
        ILanguageService languageService,
        IReminderScheduler reminderScheduler,
        ILogger<TaskEditorViewModel> logger)
    {
        _taskGroupsRepository = taskGroupsRepository;
        _navigationService = navigationService;
        _languageService = languageService;
        _reminderScheduler = reminderScheduler;
        _logger = logger;
    }

    public void Initialize()
    {
        var item = _navigationService.TakeNavigationParameter() as TaskGroupListItem;

        IsEditing = item is not null;
        _editingId = item?.Id ?? 0;
        _editingCreatedAt = item?.CreatedAt ?? default;
        _hadReminder = item?.ReminderAt is not null;
        TitleText = item?.Title ?? string.Empty;
        PageTitle = _languageService.GetString(IsEditing ? "NotesEditTaskTitleText" : "NotesCreateTaskText");

        NewTaskTitle = string.Empty;
        SelectedImportance = TaskImportance.Low;
        HasReminder = _hadReminder;
        ReminderDate = item?.ReminderAt is DateTime reminder ? reminder.Date : DateTime.Today;
        ReminderTime = item?.ReminderAt is DateTime reminderTime ? reminderTime.TimeOfDay : default;
        TaskItems.Clear();

        if (item is not null)
        {
            foreach (var task in item.Items)
                TaskItems.Add(new TaskItem
                {
                    Id = task.Id,
                    Title = task.Title,
                    IsCompleted = task.IsCompleted,
                    Importance = task.Importance
                });
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(TitleText))
        {
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("NotesValidationTitleText"),
                _languageService.GetString("NotesValidationTaskText"),
                _languageService.GetString("CommonOkText"));
            return;
        }

        var reminderAt = HasReminder ? ReminderDate.Date.Add(ReminderTime) : (DateTime?)null;
        if (reminderAt is DateTime fireTime && fireTime <= DateTime.Now)
        {
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("NotesValidationTitleText"),
                _languageService.GetString("NotesReminderPastText"),
                _languageService.GetString("CommonOkText"));
            return;
        }

        if (HasReminder)
        {
            var granted = await _reminderScheduler.RequestPermissionAsync();
            if (!granted)
            {
                await _navigationService.DisplayAlertAsync(
                    _languageService.GetString("NotesValidationTitleText"),
                    _languageService.GetString("NotesReminderPermissionText"),
                    _languageService.GetString("CommonOkText"));
                return;
            }
        }

        try
        {
            IsBusy = true;

            var group = new TaskGroup
            {
                Id = _editingId,
                Title = TitleText.Trim(),
                CreatedAt = IsEditing ? _editingCreatedAt : DateTime.UtcNow,
                ReminderAt = reminderAt,
                Items = TaskItems.ToList()
            };

            var savedId = await _taskGroupsRepository.SaveAsync(group);

            await UpsertReminderAsync(savedId, group);

            await _navigationService.PopAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar el grupo de tareas");
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("NotesErrorTitleText"),
                _languageService.GetString("NotesErrorSaveText"),
                _languageService.GetString("CommonOkText"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task UpsertReminderAsync(int groupId, TaskGroup group)
    {
        try
        {
            if (group.ReminderAt is DateTime scheduledAt)
            {
                var notificationTitle = string.IsNullOrWhiteSpace(group.Title)
                    ? _languageService.GetString("TasksReminderNotificationTitleText")
                    : group.Title;

                await _reminderScheduler.ScheduleAsync(ReminderKind.TaskGroup, groupId, notificationTitle,
                    _languageService.GetString("TasksReminderNotificationBodyText"), scheduledAt);
            }
            else if (_hadReminder)
            {
                await _reminderScheduler.CancelAsync(ReminderKind.TaskGroup, groupId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar el recordatorio del grupo de tareas {GroupId}", groupId);
            await _navigationService.DisplayAlertAsync(
                _languageService.GetString("NotesErrorTitleText"),
                _languageService.GetString("ReminderUpdateFailedText"),
                _languageService.GetString("CommonOkText"));
        }
    }

    partial void OnNewTaskTitleChanged(string value)
    {
        if (string.IsNullOrEmpty(value) || (value.IndexOf('\n') < 0 && value.IndexOf('\r') < 0))
            return;

        // Pegado de listas (Excel/bloc de notas): una tarea por línea.
        var lines = value.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var title = line.Trim();

            var tab = title.IndexOf('\t');
            if (tab >= 0)
                title = title[..tab].Trim();

            if (title.Length == 0)
                continue;

            TaskItems.Add(new TaskItem { Title = title, Importance = SelectedImportance });
        }

        NewTaskTitle = string.Empty;
    }

    [RelayCommand]
    private void AddTask()
    {
        var title = NewTaskTitle.Trim();

        if (string.IsNullOrWhiteSpace(title))
            return;

        TaskItems.Add(new TaskItem
        {
            Title = title,
            Importance = SelectedImportance
        });

        NewTaskTitle = string.Empty;
    }

    [RelayCommand]
    private async Task DeleteTaskAsync(TaskItem? taskItem)
    {
        if (taskItem is null)
            return;

        var confirmed = await _navigationService.DisplayAlertConfirmAsync(
            _languageService.GetString("NotesDeleteTitleText"),
            _languageService.GetString("NotesDeleteConfirmationText"),
            _languageService.GetString("CommonYesText"),
            _languageService.GetString("CommonNoText"));

        if (confirmed)
            TaskItems.Remove(taskItem);
    }
}
