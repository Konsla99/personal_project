using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PcLauncher.App.Models;
using PcLauncher.App.Services;
using PcLauncher.App.ViewModels;
using PcLauncher.App.Views;

namespace PcLauncher.App;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel(new CatalogStore(), new WindowsShellService());
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        DataContext = _viewModel;
        Loaded += MainWindow_Loaded;
        Closed += (_, _) => _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
        Topmost = _viewModel.IsAlwaysOnTop;
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.IsAlwaysOnTop))
        {
            Topmost = _viewModel.IsAlwaysOnTop;
        }
    }

    private async void AddGroup_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new TextPromptWindow("그룹 추가", "새 그룹 이름") { Owner = this };
        if (dialog.ShowDialog() != true)
        {
            return;
        }

        await RunGroupActionAsync(() => _viewModel.AddGroupAsync(dialog.ResponseText));
    }

    private async void RenameGroup_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedGroup is null)
        {
            return;
        }

        var dialog = new TextPromptWindow("그룹 이름 변경", "그룹 이름", _viewModel.SelectedGroup.Name) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            await RunGroupActionAsync(() => _viewModel.RenameSelectedGroupAsync(dialog.ResponseText));
        }
    }

    private async void MoveGroupUp_Click(object sender, RoutedEventArgs e) =>
        await _viewModel.MoveSelectedGroupAsync(-1);

    private async void MoveGroupDown_Click(object sender, RoutedEventArgs e) =>
        await _viewModel.MoveSelectedGroupAsync(1);

    private async void AddFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "즐겨찾기에 추가할 파일 선택",
            Filter = "모든 파일 (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) == true)
        {
            await _viewModel.AddItemAsync(LauncherItemKind.File, dialog.FileName);
        }
    }

    private async void AddFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "즐겨찾기에 추가할 폴더 선택"
        };

        if (dialog.ShowDialog(this) == true)
        {
            await _viewModel.AddItemAsync(LauncherItemKind.Folder, dialog.FolderName);
        }
    }

    private async void AddProgram_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "즐겨찾기에 추가할 프로그램 선택",
            Filter = "프로그램 및 바로가기 (*.exe;*.lnk)|*.exe;*.lnk",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) == true)
        {
            await _viewModel.AddItemAsync(LauncherItemKind.Program, dialog.FileName);
        }
    }

    private void Favorites_DragOver(object sender, DragEventArgs e)
    {
        var canAcceptFiles = _viewModel.SelectedGroup is not null &&
            (e.AllowedEffects & DragDropEffects.Copy) != 0 &&
            e.Data.GetDataPresent(DataFormats.FileDrop);
        e.Effects = canAcceptFiles ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void Favorites_Drop(object sender, DragEventArgs e)
    {
        if (_viewModel.SelectedGroup is null ||
            (e.AllowedEffects & DragDropEffects.Copy) == 0 ||
            !e.Data.GetDataPresent(DataFormats.FileDrop) ||
            e.Data.GetData(DataFormats.FileDrop) is not string[] paths)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }

        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
        await _viewModel.AddDroppedItemsAsync(paths);
    }

    private async void EditAlias_Click(object sender, RoutedEventArgs e)
    {
        var item = GetItem(sender);
        if (item is null)
        {
            return;
        }

        var dialog = new TextPromptWindow("별칭 편집", "앱에서 표시할 이름 (비우면 원래 이름을 표시)", item.Alias ?? "") { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            await _viewModel.EditAliasAsync(item, dialog.ResponseText);
        }
    }

    private async void RemoveItem_Click(object sender, RoutedEventArgs e) =>
        await _viewModel.RemoveItemAsync(GetItem(sender));

    private void OpenItem_Click(object sender, RoutedEventArgs e) =>
        _viewModel.OpenItem(GetItem(sender));

    private void ShowLocation_Click(object sender, RoutedEventArgs e) =>
        _viewModel.ShowItemLocation(GetItem(sender));

    private static LauncherItemViewModel? GetItem(object sender) =>
        (sender as FrameworkElement)?.Tag as LauncherItemViewModel;

    private async Task RunGroupActionAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (ArgumentException ex)
        {
            MessageBox.Show(this, ex.Message, "그룹 이름 확인", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
