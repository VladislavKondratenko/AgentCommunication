using AgentCommunication.Desktop.Features.Shared.Hosting;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Protocol.Window;

namespace AgentCommunication.Desktop.Features.Projects.Groups;

/// <summary>Список груп із пошуком. Звичайну групу видно з поясненням, але вибрати її для проєкту не можна.</summary>
internal sealed class GroupPickerViewModel : HostScreenViewModel
{
    private readonly IWindowHost _host;
    private readonly IGroupRowBuilder _rowBuilder;

    private IReadOnlyList<GroupRow> _allRows = [];
    private IReadOnlyList<GroupRow> _rows = [];
    private GroupRow? _selectedRow;
    private string _repositoryTitle = string.Empty;
    private string _query = string.Empty;
    private bool _isLoading;

    public GroupPickerViewModel(IWindowHost host, IHostActionRunner runner, IGroupRowBuilder rowBuilder)
        : base(runner)
    {
        _host = host;
        _rowBuilder = rowBuilder;
        LoadCommand = new(LoadAsync);
        RefreshCommand = new(UpdateListAsync);
    }

    public event EventHandler? SelectionChanged;

    public AsyncCommand LoadCommand { get; }

    /// <summary>Група, створена в Telegram уже після відкриття екрана, з'являється лише після оновлення.</summary>
    public AsyncCommand RefreshCommand { get; }
    public GroupSummary? SelectedSupergroup => _selectedRow is { IsSupergroup: true } row ? row.Group : null;
    public bool IsUpgradeNoteVisible => _selectedRow is { IsSupergroup: false };
    public bool IsEmpty => IsLoading is false && ErrorText is null && Rows.Count == 0;

    public IReadOnlyList<GroupRow> Rows
    {
        get => _rows;
        private set
        {
            SetProperty(ref _rows, value);
            OnPropertyChanged(nameof(IsEmpty));
        }
    }

    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            SetProperty(ref _isLoading, value);
            OnPropertyChanged(nameof(IsEmpty));
        }
    }

    public GroupRow? SelectedRow
    {
        get => _selectedRow;
        set
        {
            // Список сам скидає вибір, коли пошук змінює рядки; вибрана група при цьому лишається вибраною.
            if (value is not null)
            {
                UpdateSelection(value);
            }
        }
    }

    public string Query
    {
        get => _query;
        set
        {
            if (SetProperty(ref _query, value))
            {
                Rows = FilterRows();
                OnPropertyChanged(nameof(SelectedRow));
            }
        }
    }

    public async ValueTask LoadForAsync(string repositoryTitle, CancellationToken cancellationToken)
    {
        _repositoryTitle = repositoryTitle;
        await LoadCommand.ExecuteAsync(cancellationToken);
    }

    private async ValueTask LoadAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<GroupSummary> groups = [];

        IsLoading = true;
        await RunAsync(async token => groups = await _host.GetGroupsAsync(token), cancellationToken);
        _allRows = _rowBuilder.Build(groups, _repositoryTitle);
        Rows = FilterRows();
        GroupRow? suggested = _allRows.FirstOrDefault(row => row.IsSuggested);
        UpdateSelection(suggested);
        IsLoading = false;
    }

    private async ValueTask UpdateListAsync(CancellationToken cancellationToken)
    {
        // Перше завантаження ще триває: його результат і так свіжий.
        if (IsLoading)
        {
            return;
        }

        IReadOnlyList<GroupSummary> groups = [];

        IsLoading = true;
        bool isLoaded = await RunAsync(async token => groups = await _host.GetGroupsAsync(token), cancellationToken);
        if (isLoaded)
        {
            _allRows = _rowBuilder.Build(groups, _repositoryTitle);
            Rows = FilterRows();
            GroupRow? kept = _allRows.FirstOrDefault(IsSelectedGroup) ?? _allRows.FirstOrDefault(row => row.IsSuggested);
            UpdateSelection(kept);
            // Рядки нові, тож список сам не позначить того, що було вибрано раніше.
            OnPropertyChanged(nameof(SelectedRow));
        }

        IsLoading = false;
    }

    // Звичайна група й супергрупа нумеруються в Telegram окремо, тож самого id замало.
    private bool IsSelectedGroup(GroupRow row)
    {
        return row.Group.Id == _selectedRow?.Group.Id && row.IsSupergroup == _selectedRow.IsSupergroup;
    }

    private void UpdateSelection(GroupRow? row)
    {
        if (SetProperty(ref _selectedRow, row, nameof(SelectedRow)))
        {
            OnPropertyChanged(nameof(IsUpgradeNoteVisible));
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private IReadOnlyList<GroupRow> FilterRows()
    {
        string wanted = Query.Trim();
        return [.. _allRows.Where(row => row.Title.Contains(wanted, StringComparison.CurrentCultureIgnoreCase))];
    }
}
