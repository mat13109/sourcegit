using System;
using System.IO;

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    public abstract class LauncherTabBarBase : UserControl
    {
        protected abstract string CloseFollowingTabsTextKey { get; }

        protected void OnPointerPressedTab(object sender, PointerPressedEventArgs e)
        {
            if (sender is not Border { DataContext: ViewModels.LauncherPage page } border)
                return;

            var point = e.GetCurrentPoint(border);
            _pressedTabEvent = point.Properties.IsLeftButtonPressed ? e : null;
            if (point.Properties.IsMiddleButtonPressed)
            {
                (DataContext as ViewModels.Launcher)?.CloseTab(page);
                e.Handled = true;
            }
        }

        protected void OnPointerReleasedTab(object _1, PointerReleasedEventArgs _2)
        {
            _pressedTabEvent = null;
        }

        protected async void OnPointerMovedOverTab(object sender, PointerEventArgs e)
        {
            if (_pressedTabEvent == null || sender is not Border { DataContext: ViewModels.LauncherPage page } border)
                return;

            var point = e.GetCurrentPoint(border);
            var delta = point.Position - _pressedTabEvent.GetPosition(border);
            if (!point.Properties.IsLeftButtonPressed || delta.X * delta.X + delta.Y * delta.Y < 64)
                return;

            // Consume the press before the drag starts, even if it is later cancelled.
            var press = _pressedTabEvent;
            _pressedTabEvent = null;
            e.Handled = true;

            var data = new DataTransfer();
            data.Add(DataTransferItem.Create(_dndMainTabFormat, page.Node.Id));
            await DragDrop.DoDragDropAsync(press, data, DragDropEffects.Move);
        }

        protected void DropTab(object sender, DragEventArgs e)
        {
            if (sender is not Border { DataContext: ViewModels.LauncherPage to } ||
                DataContext is not ViewModels.Launcher launcher ||
                e.DataTransfer.TryGetValue(_dndMainTabFormat) is not { Length: > 0 } id)
                return;

            foreach (var from in launcher.Pages)
            {
                if (from != to && from.Node.Id.Equals(id, StringComparison.Ordinal))
                {
                    launcher.MoveTab(from, to);
                    e.Handled = true;
                    break;
                }
            }
        }

        protected void OnTabContextRequested(object sender, ContextRequestedEventArgs e)
        {
            if (sender is Border { DataContext: ViewModels.LauncherPage page } border &&
                DataContext is ViewModels.Launcher vm)
            {
                var menu = new ContextMenu();

                if (page.Data is ViewModels.Repository repo)
                {
                    var explore = new MenuItem();
                    explore.Header = App.Text("Repository.Explore");
                    explore.Icon = this.CreateMenuIcon("Icons.Explore");
                    explore.Tag = OperatingSystem.IsMacOS() ? "⌘+E" : "Ctrl+E";
                    explore.Click += (_, ev) =>
                    {
                        Native.OS.OpenInFileManager(repo.FullPath);
                        ev.Handled = true;
                    };
                    menu.Items.Add(explore);

                    var refresh = new MenuItem();
                    refresh.Header = App.Text("PageTabBar.Tab.Refresh");
                    refresh.Icon = this.CreateMenuIcon("Icons.Loading");
                    refresh.Tag = "F5";
                    refresh.Click += (_, ev) =>
                    {
                        repo.RefreshAll();
                        ev.Handled = true;
                    };
                    menu.Items.Add(refresh);

                    var copyPath = new MenuItem();
                    copyPath.Header = App.Text("PageTabBar.Tab.CopyPath");
                    copyPath.Icon = this.CreateMenuIcon("Icons.Copy");
                    copyPath.Click += async (_, ev) =>
                    {
                        var dir = new DirectoryInfo(repo.FullPath);
                        await this.CopyTextAsync(dir.FullName);
                        ev.Handled = true;
                    };
                    menu.Items.Add(copyPath);
                    menu.Items.Add(new MenuItem() { Header = "-" });

                    var edit = new MenuItem();
                    edit.Header = App.Text("PageTabBar.Tab.Edit");
                    edit.Icon = this.CreateMenuIcon("Icons.Edit");
                    edit.Click += (_, ev) =>
                    {
                        page.Node.Edit();
                        ev.Handled = true;
                    };
                    menu.Items.Add(edit);

                    var workspaces = ViewModels.Preferences.Instance.Workspaces;
                    if (workspaces.Count > 1)
                    {
                        var moveTo = new MenuItem();
                        moveTo.Header = App.Text("PageTabBar.Tab.MoveToWorkspace");
                        moveTo.Icon = this.CreateMenuIcon("Icons.MoveTo");

                        foreach (var ws in workspaces)
                        {
                            var isCurrent = ws == vm.ActiveWorkspace;
                            var icon = this.CreateMenuIcon(isCurrent ? "Icons.Check" : "Icons.Workspace");
                            icon.Fill = ws.Brush;

                            var target = new MenuItem();
                            target.Header = ws.Name;
                            target.Icon = icon;
                            target.Click += (_, ev) =>
                            {
                                if (!isCurrent)
                                {
                                    vm.CloseTab(page);
                                    ws.Repositories.Add(repo.FullPath);
                                }

                                ev.Handled = true;
                            };
                            moveTo.Items.Add(target);
                        }

                        menu.Items.Add(moveTo);
                    }

                    menu.Items.Add(new MenuItem() { Header = "-" });
                }

                var close = new MenuItem();
                close.Header = App.Text("PageTabBar.Tab.Close");
                close.Tag = OperatingSystem.IsMacOS() ? "⌘+W" : "Ctrl+W";
                close.Click += (_, ev) =>
                {
                    vm.CloseTab(page);
                    ev.Handled = true;
                };
                menu.Items.Add(close);

                var pageIdx = vm.Pages.IndexOf(page);

                var closeOthers = new MenuItem();
                closeOthers.Header = App.Text("PageTabBar.Tab.CloseOther");
                closeOthers.IsEnabled = vm.Pages.Count > 1;
                closeOthers.Click += (_, ev) =>
                {
                    vm.CloseOtherTabs(page);
                    ev.Handled = true;
                };
                menu.Items.Add(closeOthers);

                var closeFollowing = new MenuItem();
                closeFollowing.Header = App.Text(CloseFollowingTabsTextKey);
                closeFollowing.IsEnabled = pageIdx >= 0 && pageIdx < vm.Pages.Count - 1;
                closeFollowing.Click += (_, ev) =>
                {
                    vm.CloseFollowingTabs(page);
                    ev.Handled = true;
                };
                menu.Items.Add(closeFollowing);
                menu.Open(border);
            }

            e.Handled = true;
        }

        protected void OnCloseTab(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && DataContext is ViewModels.Launcher vm)
                vm.CloseTab(btn.DataContext as ViewModels.LauncherPage);

            e.Handled = true;
        }

        private PointerPressedEventArgs _pressedTabEvent = null;
        private readonly DataFormat<string> _dndMainTabFormat = DataFormat.CreateStringApplicationFormat("sourcegit-dnd-main-tab");
    }
}
