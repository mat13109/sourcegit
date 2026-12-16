using Avalonia;
using Avalonia.Controls;

namespace SourceGit.Views
{
    public partial class LauncherVerticalTabBar : LauncherTabBarBase
    {
        protected override string CloseFollowingTabsTextKey => "PageTabBar.Tab.CloseBelow";

        public static readonly DirectProperty<LauncherVerticalTabBar, PlacementMode> TabToolTipPlacementProperty =
            AvaloniaProperty.RegisterDirect<LauncherVerticalTabBar, PlacementMode>(
                nameof(TabToolTipPlacement),
                static o => o.TabToolTipPlacement);

        public PlacementMode TabToolTipPlacement
        {
            get => _tabToolTipPlacement;
            set => SetAndRaise(TabToolTipPlacementProperty, ref _tabToolTipPlacement, value);
        }

        public LauncherVerticalTabBar()
        {
            InitializeComponent();
        }

        private void OnTabsSelectionChanged(object _1, SelectionChangedEventArgs _2)
        {
            if (LauncherTabsList?.SelectedItem is { } selected)
                LauncherTabsList.ScrollIntoView(selected);
        }

        private PlacementMode _tabToolTipPlacement = PlacementMode.Right;
    }
}
