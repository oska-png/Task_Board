using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WhiteboardApp.Models;

namespace WhiteboardApp.Controls
{
    public partial class UserListControl : UserControl
    {
        private readonly StackPanel panel = new StackPanel();

        public UserListControl()
        {
            InitializeComponent();
            UserItems.Content = panel;
        }

        public void SetUsers(IEnumerable<UserInfo> users)
        {
            panel.Children.Clear();
            foreach (var user in users)
            {
                var grid = new Grid { Margin = new Thickness(0, 2, 0, 0) };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var dot = new System.Windows.Shapes.Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = new SolidColorBrush(Colors.LimeGreen),
                    Margin = new Thickness(0, 0, 6, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(dot, 0);
                grid.Children.Add(dot);

                var nameText = new TextBlock
                {
                    Text = user.Name,
                    VerticalAlignment = VerticalAlignment.Center,
                    FontSize = 12
                };
                Grid.SetColumn(nameText, 1);
                grid.Children.Add(nameText);

                if (user.IsAdmin)
                {
                    var badge = new Border
                    {
                        Background = new SolidColorBrush(Color.FromRgb(44, 62, 80)),
                        CornerRadius = new CornerRadius(3),
                        Padding = new Thickness(4, 1, 4, 1),
                        Margin = new Thickness(4, 0, 0, 0),
                        Child = new TextBlock
                        {
                            Text = "admin",
                            Foreground = new SolidColorBrush(Colors.White),
                            FontSize = 10,
                            FontWeight = FontWeights.Bold
                        }
                    };
                    Grid.SetColumn(badge, 2);
                    grid.Children.Add(badge);
                }

                panel.Children.Add(grid);
            }
        }
    }
}
